"""Local facial retopology study; ORIGINAL supplied character is preserved.
Reference plugin04 §§1–2,5,8: art-only study, no Unity/routing/roles changes.
Run Blender with original standing-life-v02 source then this script.
"""
import bpy,bmesh,math,json
import numpy as np
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'art/blender/face-retopology-v04';OUT.mkdir(parents=True,exist_ok=True)
NAME='Villageois_Proxy_Animation'
Z=1.550; WIDTH=.033

def sat(x):return max(0,min(1,x))
def smooth(x):
 x=sat(x);return x*x*(3-2*x)
def seam(x):
 t=abs(x)/WIDTH
 return Z+.0022*t*t+.0006*math.exp(-((abs(x)-.011)/.005)**2)-.0003*math.exp(-(x/.006)**2)
def mat(name,c,r=.55):
 m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(*c,1)
 p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=r
 return m
obj=bpy.data.objects[NAME];mesh=obj.data
if mesh.shape_keys:obj.shape_key_clear()
sourceverts=[v.co.copy() for v in mesh.vertices]
sourcefaces=[list(p.vertices) for p in mesh.polygons]
sourceuv=[[mesh.uv_layers.active.data[i].uv.copy() for i in p.loop_indices] for p in mesh.polygons]
bvh=BVHTree.FromPolygons(sourceverts,sourcefaces,all_triangles=True)
image=next(n.image for n in mesh.materials[0].node_tree.nodes if n.type=='TEX_IMAGE' and n.image and n.image.name=='texture_pbr_20250901')
pixels=np.empty(len(image.pixels),dtype=np.float32);image.pixels.foreach_get(pixels);pixels=pixels.reshape((image.size[1],image.size[0],4))

def surface(x,z):
 p,n,idx,d=bvh.ray_cast(Vector((x,-.45,z)),Vector((0,1,0)),.5)
 return p,idx

def sample(x,z):
 p,i=surface(x,z)
 if i is None:return np.array([.45,.3,.23,1],dtype=np.float32)
 a,b,c=[sourceverts[k] for k in sourcefaces[i]]
 v0=b-a;v1=c-a;v2=p-a
 d00=v0.dot(v0);d01=v0.dot(v1);d11=v1.dot(v1);d20=v2.dot(v0);d21=v2.dot(v1)
 den=d00*d11-d01*d01
 v=(d11*d20-d01*d21)/den;w=(d00*d21-d01*d20)/den
 u=sourceuv[i][0]*(1-v-w)+sourceuv[i][1]*v+sourceuv[i][2]*w
 xx=float(u.x%1)*(image.size[0]-1);yy=float(u.y%1)*(image.size[1]-1)
 ix=int(xx);iy=int(yy);fx=xx-ix;fy=yy-iy
 return ((pixels[iy,ix]*(1-fx)+pixels[iy,min(ix+1,image.size[0]-1)]*fx)*(1-fy)+(pixels[min(iy+1,image.size[1]-1),ix]*(1-fx)+pixels[min(iy+1,image.size[1]-1),min(ix+1,image.size[0]-1)]*fx)*fy)

# Dedicated UV atlas, sampled on the SOURCE surface triangle by triangle.
# Never interpolate coordinates across unrelated original UV islands.
S=512; xmin=-.06;xmax=.06;zmin=1.515;zmax=1.568
atlas=np.zeros((S,S,4),np.float32)
for j in range(S):
 z=zmin+(zmax-zmin)*j/(S-1)
 for i in range(S):
  x=xmin+(xmax-xmin)*i/(S-1);col=sample(x,z)
  t=abs(x)/WIDTH; dz=z-seam(x)
  lip=smooth((1-t)/.18)*math.exp(-(dz/.0038)**4)
  if lip>.001:
   skin=sample(x,seam(x)+(.008 if dz>=0 else -.011))
   tint=skin.copy();tint[:3]*=np.array([1.01,.88,.89]);col=col*(1-lip*.72)+tint*(lip*.72)
  atlas[j,i]=col
tex=bpy.data.images.new('FaceV04_ReprojectedColor',S,S,alpha=True);tex.colorspace_settings.name=image.colorspace_settings.name
tex.pixels.foreach_set(atlas.ravel());tex.filepath_raw=str(OUT/'face-color.png');tex.file_format='PNG';tex.save();tex.pack()
face=mat('FaceV04_ReprojectedSkin',(.45,.3,.23),.68)
nt=face.node_tree;t=nt.nodes.new('ShaderNodeTexImage');t.image=tex;nt.links.new(t.outputs['Color'],nt.nodes.get('Principled BSDF').inputs['Base Color'])
mesh.materials.append(face)
mesh.materials.append(mat('OralCavity',(.055,.009,.015),.82))
mesh.materials.append(mat('Teeth',(.64,.59,.49),.35))
mesh.materials.append(mat('Tongue',(.30,.055,.065),.5))
mesh.materials.append(mat('Gums',(.20,.035,.040),.60))

bm=bmesh.new();bm.from_mesh(mesh);bm.verts.ensure_lookup_table();bm.faces.ensure_lookup_table()
tag=bm.verts.layers.int.new('FacePart'); angle_layer=bm.verts.layers.float.new('FaceAngle'); ring_layer=bm.verts.layers.float.new('FaceRing')
df=bm.verts.layers.deform.verify();uv=bm.loops.layers.uv.active;head=obj.vertex_groups['Head'].index
# Broader lower-face patch, stopping before the underside of the nose.
# Cut a precise convex perimeter through the original triangles. Selecting whole
# triangles by their centers leaves a sawtooth boundary and inverted bridges.
perimeter=[Vector((.048*math.cos(t),0,Z+(.0095 if math.sin(t)>=0 else .024)*math.sin(t))) for t in [i*2*math.pi/32 for i in range(32)]]
planes=[]
for a,b in zip(perimeter,perimeter[1:]+perimeter[:1]):
 d=b-a;n=Vector((-d.z,0,d.x)).normalized();planes.append((a,n))
 relevant=[f for f in bm.faces if abs(f.calc_center_median().x)<.07 and 1.50<f.calc_center_median().z<1.58 and f.calc_center_median().y<-.095]
 geom=set(relevant)
 for f in relevant:geom.update(f.edges);geom.update(f.verts)
 bmesh.ops.bisect_plane(bm,geom=list(geom),dist=1e-7,plane_co=a,plane_no=n,clear_inner=False,clear_outer=False)
selected=[f for f in bm.faces if f.calc_center_median().y<-.095 and all((f.calc_center_median()-p).dot(n)>-1e-7 for p,n in planes)]
ss=set(selected);edges={e for f in selected for e in f.edges if any(g not in ss for g in e.link_faces)}
adj={}
for e in edges:
 a,b=e.verts;adj.setdefault(a,[]).append(b);adj.setdefault(b,[]).append(a)
assert all(len(v)==2 for v in adj.values()),'Patch boundary must be simple'
start=max(adj,key=lambda v:v.co.x);boundary=[start];last=None;cur=start
while True:
 nxt=next(v for v in adj[cur] if v!=last)
 if nxt==start:break
 assert nxt not in boundary
 boundary.append(nxt);last,cur=cur,nxt
assert len(boundary)==len(adj)
# Ordered CCW in the face projection. Keep the original boundary itself unmoved.
area=sum(boundary[i].co.x*boundary[(i+1)%len(boundary)].co.z-boundary[(i+1)%len(boundary)].co.x*boundary[i].co.z for i in range(len(boundary)))
if area<0:boundary=[boundary[0]]+list(reversed(boundary[1:]))
# Nonuniform original boundary maps by monotonic normalized arc length to clean rings.
angles=[]
for v in boundary:
 p=v.co;rz=.0095 if p.z>Z else .024
 th=math.atan2((p.z-Z)/rz,p.x/.048)
 if th<-.5:th+=2*math.pi
 if angles:th=max(th,angles[-1]+.004)
 angles.append(th)
bmesh.ops.delete(bm,geom=selected,context='FACES')
N=len(boundary)

def newv(co,part=1,theta=0,ring=0):
 v=bm.verts.new(co);v[tag]=part;v[angle_layer]=theta;v[ring_layer]=ring;v[df][head]=1;return v

def bridge(a,b,material):
 for i in range(N):
  j=(i+1)%N;f=bm.faces.new((a[i],a[j],b[j],b[i]));f.material_index=material;f.smooth=True
  if material==1:
   for l in f.loops:l[uv].uv=((l.vert.co.x-xmin)/(xmax-xmin),(l.vert.co.z-zmin)/(zmax-zmin))

# Surface loops: upper/lower lip ridge and two supporting loops out to cheek/chin.
# Inner edge is separate for upper and lower halves, with physical lip thickness.
loops=[]
for k in range(7):
 ring=[]
 for i,th in enumerate(angles):
  c=math.cos(th);s=math.sin(th);x=WIDTH*c;sz=seam(x);u=abs(s)
  # seam, inner bevel, vermilion ridge, outer lip, surrounding skin, broad transition
  widths=[1,1.018,1.045,1.08,1.19,1.33,1.45]
  heights=[.00012,.00065,.0027,.0047,.0070,.0090,.011]
  x*=widths[k]
  h=heights[k]*(1 if s>=0 else 1.35)
  z=sz+(h*u if s>=0 else -h*u)
  # Cupid's bow is carried by the upper lip instead of a straight horizontal cut.
  p,_=surface(x,z);assert p is not None
  y=p.y
  if k<=3:y-=([.0001,.0010,.0017,.0004][k])*u
  if k in (4,5):
   # Interpolate toward the REAL surviving boundary, never through/outside it.
   t=(k-3)/3
   xx=WIDTH*1.08*c;zz=sz+(.0047 if s>=0 else -.0047*1.35)*u
   x=xx*(1-t)+boundary[i].co.x*t;z=zz*(1-t)+boundary[i].co.z*t
   pp,_=surface(x,z);y=pp.y if pp else boundary[i].co.y
  if k==6:
   p=boundary[i].co.copy();x,y,z=p.x,p.y,p.z
  ring.append(newv((x,y,z),1,th,k))
 loops.append(ring)
# Replace last synthetic perimeter by surviving original border to weld geometry.
for v in loops.pop():bm.verts.remove(v)
loops.append(boundary)
for k in range(6):bridge(loops[k],loops[k+1],1)
# Lower and upper inner lip turn inward before entering a properly volumetric mouthbag.
prev=loops[0]
for dep in [.002,.007,.017,.034,.050]:
 ring=[]
 for i,th in enumerate(angles):
  s=math.sin(th);c=math.cos(th);src=loops[0][i].co
  fullness=smooth((dep-.002)/.023)
  z=seam(src.x)+s*(.00015+(.014 if s>=0 else .016)*fullness)
  x=src.x*(1-.23*fullness);y=src.y+dep
  ring.append(newv((x,y,z),2,th,dep))
 bridge(prev,ring,2);prev=ring
f=bm.faces.new(tuple(reversed(prev)));f.material_index=2;f.smooth=True

# Modest rounded rectangular crowns on dental arches, with gums behind.
def ellipsoid(center,radius,material,part):
 r=bmesh.ops.create_uvsphere(bm,u_segments=20,v_segments=12,radius=1)
 for v in r['verts']:
  v.co=Vector((center[0]+v.co.x*radius[0],center[1]+v.co.y*radius[1],center[2]+v.co.z*radius[2]));v[tag]=part;v[df][head]=1
 for f in {f for v in r['verts'] for f in v.link_faces}:f.material_index=material;f.smooth=True

def crown(x,zz,lower=False):
 # Rounded box surface: superellipsoid avoids a bead/dot silhouette.
 r=bmesh.ops.create_uvsphere(bm,u_segments=16,v_segments=10,radius=1)
 def box(n):return math.copysign(abs(n)**.34,n)
 for v in r['verts']:
  q=v.co.copy();v.co=Vector((x+box(q.x)*.00325,-.124+.7*x*x/.03+box(q.y)*.0028,zz+box(q.z)*.0032));v[tag]=4 if lower else 3;v[df][head]=1
 for f in {f for v in r['verts'] for f in v.link_faces}:f.material_index=3;f.smooth=True
for lower in [False,True]:
 for i in range(8):
  x=(i-3.5)*.0064;crown(x,Z+(-.0005 if not lower else -.006),lower)
 # gums recessed; not an exposed full-width bar
 ellipsoid((0,-.112,Z+(.008 if not lower else -.012)),(.027,.008,.005),5,4 if lower else 3)
ellipsoid((0,-.109,Z-.005),(.018,.010,.0045),4,5)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free();mesh.update()

# Author corrective poses on the finished topology, not on the closed old triangles.
basis=obj.shape_key_add(name='Basis')
parts=mesh.attributes['FacePart'].data
rings=mesh.attributes['FaceRing'].data
ths=mesh.attributes['FaceAngle'].data
for name,op,pucker,press in [('JawOpen',1,0,0),('Viseme_A',.78,0,0),('Viseme_O',1,1,0),('Viseme_M',0,0,1)]:
 key=obj.shape_key_add(name=name)
 for i,b in enumerate(basis.data):
  p=b.co.copy();part=parts[i].value
  if part in (3,):continue
  # jaw rotation: broad continuous influence over chin, lips and cheeks.
  lower=1-smooth((p.z-(Z-.004))/.008)
  fall=(1-smooth((abs(p.x)-.036)/.045))*(1-smooth((p.y+.06)/.10))*smooth((p.z-1.425)/.05)
  jaw=lower*fall
  if part in (4,5):jaw=1
  if part in (1,2):
   s=math.sin(ths[i].value)
   jaw=(.18+.82*abs(s)) if s<0 else .18*(1-abs(s))**2
   if part==1 and rings[i].value>=4:jaw=lower*fall
  a=.063*op*jaw;dy=p.y-.035;dz=p.z-1.565
  q=Vector((p.x,.035+dy*math.cos(a)-dz*math.sin(a),1.565+dy*math.sin(a)+dz*math.cos(a)))
  # Upper lip lifts fractionally; commissures soften and follow lower face slightly.
  if part==1:
   r=rings[i].value;local=max(0,1-r/5);s=math.sin(ths[i].value)
   if s>=0:q.z+=.0015*op*local*s
   if pucker:
    # Spatial falloff remains monotonic across tightly spaced support loops;
    # ring-index falloff can fold adjacent edges through one another.
    q.z+=max(0,s)*.0030*(1-smooth((p.z-Z)/.0095))
   if press:
    q.z-=math.copysign(.00010*abs(s)*local,s);q.y-=.00055*local*abs(s)
  # Continuous pucker field includes the mouthbag and surrounding skin.
  # Teeth remain rigid; no disconnected lip-only contraction.
  if pucker and part in (0,1,2):
   vertical=(1-smooth((p.z-Z-.003)/.010)) if p.z>=Z else (1-smooth((Z-p.z-.009)/.027))
   f=(1-smooth((abs(p.x)-.030)/.032))*vertical*(1-smooth((p.y+.085)/.05))
   q.x*=1-.55*f
   # Transport the compressed skin along the original facial surface, rather
   # than dragging recessed lateral cheek coordinates into the central lip.
   if part in (0,1):
    old_surface,_=surface(p.x,p.z);new_surface,_=surface(q.x,p.z)
    if old_surface is not None and new_surface is not None:
     q.y+=new_surface.y-old_surface.y
     # The source carries a sculpted smile crease. A rounded vowel must not
     # inherit that crease at a second, now empty pair of mouth corners.
     # Reconstruct its lateral foundation from intact skin above and below.
     upper,_=surface(q.x,Z+.010);lower_surface,_=surface(q.x,Z-.014)
     if upper is not None and lower_surface is not None:
      tz=sat((p.z-(Z-.014))/.024)
      foundation=lower_surface.y*(1-tz)+upper.y*tz
      lateral=smooth((abs(q.x)-.010)/.014)
      band=1-smooth((abs(p.z-Z)-.003)/.011)
      q.y+=(foundation-new_surface.y)*lateral*band*f
   q.y-=.004*f
  key.data[i].co=q
 key.value=0
# leave original body animation intact; review script handles isolated poses.
for o in bpy.context.scene.objects:
 if o.type=='MESH':o.hide_render=o!=obj
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'character-face-v04.blend'))
report={'source':'art/blender/standing-life-v02/character-standing-life-v02.blend','deletedSourceFaces':len(selected),'boundaryVertices':N,'newLipLoops':7,'vertices':len(mesh.vertices),'shapeKeys':list(obj.data.shape_keys.key_blocks.keys()),'reference':'docs/reference-plugin/04-visibilite-chats-et-interactions.md §§1–2,5,8','unityChanged':False,'status':'Art study awaiting rendered review'}
(OUT/'retopology-report.json').write_text(json.dumps(report,indent=2)+'\n');print('FACE_V04',report)

import struct,json,glob,numpy as np
for f in glob.glob('export/*.glb'):
 with open(f,'rb') as r:
  r.read(12); n=struct.unpack('<I',r.read(4))[0];r.read(4); d=json.loads(r.read(n));r.read(8); binary=r.read()
 print(f,len(d['skins'][0]['joints']),len(d['animations']),d['animations'][0]['name'],len(d['animations'][0]['channels']))
 for a in d.get('animations',[])[:1]:
  incomplete=[];differences={}
  for c in a['channels']:
   tm=d['accessors'][a['samplers'][c['sampler']]['input']]['count']
   aid=a['samplers'][c['sampler']]['output'];acc=d['accessors'][aid];n=acc['count'];size={'VEC3':3,'VEC4':4,'SCALAR':1}[acc['type']];m=d['bufferViews'][acc['bufferView']];v=np.frombuffer(binary,np.float32,n*size,offset=m.get('byteOffset',0)+acc.get('byteOffset',0)).reshape(tm,-1)
   assert np.isfinite(v).all()
   if np.abs(v[0]-v[-1]).max()>.00001:incomplete.append((d['nodes'][c['target']['node']]['name'],c['target']['path'],float(np.abs(v[0]-v[-1]).max())))
   if np.ptp(v,axis=0).max()>.0001:differences.setdefault(c['target']['path'],[]).append(d['nodes'][c['target']['node']]['name'])
  print('non loop',len(incomplete),incomplete[:5],differences)
  assert not incomplete and 'weights' in differences and 'rotation' in differences

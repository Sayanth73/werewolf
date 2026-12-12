using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Werewolf.Phase01.Tests
{
    // Reference04 §§1–2,5,8: geometric correction only; existing permission gates stay unchanged.
    public class ArticulatedMouthTests
    {
        [Test]
        public void ReviewedFaceKeepsAtlasAndAuthoredExpressionShapes()
        {
            var skin=Resources.Load<GameObject>("StandingVillager").GetComponentInChildren<SkinnedMeshRenderer>(true);
            var face=skin.sharedMaterials.Single(m=>m.name=="Mouth-FaceSkin");
            Assert.IsNotNull(face.GetTexture("_BaseMap"),"The retopologized lips require their dedicated UV atlas");
            foreach(var name in new[]{"MouthOpen","Viseme_A","Viseme_O","Viseme_M"})
                Assert.IsTrue(Enumerable.Range(0,skin.sharedMesh.blendShapeCount).Any(i=>skin.sharedMesh.GetBlendShapeName(i).EndsWith(name)),name);
        }
        [Test]
        public void FirstPersonBodyHasNoFloatingOralGeometry()
        {
            var prefab=Resources.Load<GameObject>("StandingBody");
            Assert.IsNotNull(prefab);
            var skin=prefab.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Assert.IsNotNull(skin);
            for(int i=0;i<skin.sharedMaterials.Length;i++)
                if(skin.sharedMaterials[i].name.StartsWith("Mouth-"))
                    Assert.IsEmpty(skin.sharedMesh.GetTriangles(i),"Local body must not render teeth, cavity or tongue inside the camera");
        }

        [UnityTest]
        public IEnumerator OpenMouthExposesRealInteriorAndClosesAgain()
        {
            var avatar = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("StandingVillager"));
            var baked = new Mesh();
            GameObject colliderObject = null;
            try
            {
                var animator = avatar.GetComponentInChildren<Animator>();
                animator.speed=0; animator.Play("IdleStanding",0,0); animator.Update(0);
                var skin = avatar.GetComponentInChildren<SkinnedMeshRenderer>();
                var materials = skin.sharedMaterials;
                Assert.That(materials.Select(m=>m.name), Does.Contain("Mouth-OralCavity"));
                Assert.That(materials.Select(m=>m.name), Does.Contain("Mouth-Teeth"));
                Assert.That(materials.Select(m=>m.name), Does.Contain("Mouth-Tongue"));
                int shape = Enumerable.Range(0,skin.sharedMesh.blendShapeCount).Single(i=>skin.sharedMesh.GetBlendShapeName(i).EndsWith("MouthOpen"));
                colliderObject=new GameObject("Mouth geometric ray probe");
                colliderObject.transform.SetParent(skin.transform,false);
                var collider=colliderObject.AddComponent<MeshCollider>();
                skin.SetBlendShapeWeight(shape,100); skin.BakeMesh(baked,true);
                var toothSlot=Array.FindIndex(materials,m=>m.name=="Mouth-Teeth");
                var bakedVertices=baked.vertices;
                var toothVertices=baked.GetTriangles(toothSlot).Distinct().Select(i=>skin.transform.TransformPoint(bakedVertices[i])).ToArray();
                Assert.Greater(toothVertices.Length,24,"Teeth must be modeled geometry");
                var mouthCenter=toothVertices.Aggregate(Vector3.zero,(a,b)=>a+b)/toothVertices.Length;
                Assert.That(mouthCenter.y,Is.InRange(1.40f,1.65f),"Probe must be at the actual mouth height, with FBX scale compensated");
                var open=Probe(collider,baked,avatar.transform,mouthCenter,materials);
                Debug.Log("MOUTH_PROBE center="+mouthCenter+" bounds="+baked.bounds+" hits="+string.Join(",",open.Select(p=>p.Key+":"+p.Value)));
                Assert.Greater(open.GetValueOrDefault("Mouth-OralCavity"),2,"Opening must expose a genuine cavity, not skin stretched over it");
                Assert.Greater(open.GetValueOrDefault("Mouth-Teeth"),0,"At least one view ray must reach teeth through the lips");
                var above=Probe(collider,baked,avatar.transform,mouthCenter,materials,30f);
                Assert.Greater(open.GetValueOrDefault("Mouth-Tongue")+above.GetValueOrDefault("Mouth-Tongue"),0,"Tongue must be reachable through the opening from the front or above");
                skin.SetBlendShapeWeight(shape,0); skin.BakeMesh(baked,true);
                var closed=Probe(collider,baked,avatar.transform,mouthCenter,materials);
                var closedVertices=baked.vertices;
                float jawTravel=0;
                for(int i=0;i<closedVertices.Length;i++)
                {
                    var closedWorld=skin.transform.TransformPoint(closedVertices[i]);
                    var delta=Vector3.Distance(closedWorld,skin.transform.TransformPoint(bakedVertices[i]));
                    jawTravel=Mathf.Max(jawTravel,delta);
                    if(closedWorld.y<1.35f || closedWorld.y>1.65f)
                        Assert.Less(delta,.001f,"Opening the mouth must not deform body or upper skull");
                }
                Assert.Greater(jawTravel,.006f,"The lower jaw must open visibly, not only twitch by a few millimetres");
                // The new UV patch is exterior skin, not an exposed oral surface.
                int exposedOpen=open.Where(p=>p.Key.StartsWith("Mouth-") && p.Key!="Mouth-FaceSkin").Sum(p=>p.Value);
                int exposedClosed=closed.Where(p=>p.Key.StartsWith("Mouth-") && p.Key!="Mouth-FaceSkin").Sum(p=>p.Value);
                Assert.Less(exposedClosed,exposedOpen/3,"At rest lips must conceal the interior again");
                Debug.Log("MOUTH_GEOMETRY_OPEN="+string.Join(",",open.Select(p=>p.Key+":"+p.Value))+" CLOSED="+string.Join(",",closed.Select(p=>p.Key+":"+p.Value)));
                yield return null;
            }
            finally
            {
                if(colliderObject!=null) UnityEngine.Object.DestroyImmediate(colliderObject);
                UnityEngine.Object.DestroyImmediate(baked); UnityEngine.Object.DestroyImmediate(avatar);
            }
        }
        static Dictionary<string,int> Probe(MeshCollider collider,Mesh mesh,Transform frame,Vector3 center,Material[] materials,float elevation=0)
        {
            collider.sharedMesh=null;collider.sharedMesh=mesh;
            Physics.SyncTransforms();
            var limits=new int[mesh.subMeshCount];int total=0;
            for(int i=0;i<limits.Length;i++){total+=mesh.GetTriangles(i).Length/3;limits[i]=total;}
            var result=new Dictionary<string,int>();
            for(int x=-24;x<=24;x++) for(int y=-15;y<=15;y++)
            {
                var target=center+frame.right*(x*.002f)+frame.up*(y*.002f);
                var outward=(frame.forward*Mathf.Cos(elevation*Mathf.Deg2Rad)+frame.up*Mathf.Sin(elevation*Mathf.Deg2Rad)).normalized;
                var ray=new Ray(target+outward*.3f,-outward);
                if(!collider.Raycast(ray,out var hit,.5f))continue;
                int slot=Array.FindIndex(limits,n=>hit.triangleIndex<n);
                var key=materials[slot].name;
                result[key]=result.GetValueOrDefault(key)+1;
            }
            return result;
        }
    }
}

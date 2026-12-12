using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Werewolf.Phase01.Editor
{
    // Reference plugin03 §2: asset only; recipient visibility remains RoleAppearance's responsibility.
    public static class WolfLifeImport
    {
        [Serializable] sealed class Spec { public string @object, material, texture, normal; public float[] color; public float smoothness; }
        [Serializable] sealed class Contract { public Spec[] materials; }
        const string Folder="Assets/Art/Exports/StandingWolf/";
        public static void Integrate()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var spec=JsonUtility.FromJson<Contract>(File.ReadAllText(Folder+"materials.json"));
            var path=Folder+"wolf-standing.fbx";
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType=ModelImporterAnimationType.Generic;
            importer.importAnimation=false; importer.importBlendShapes=true;
            importer.weldVertices=false; importer.isReadable=true;
            importer.meshCompression=ModelImporterMeshCompression.Off;
            importer.importNormals=ModelImporterNormals.Import;
            importer.importBlendShapeNormals=ModelImporterNormals.Import;
            importer.materialImportMode=ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();
            Directory.CreateDirectory("Assets/Art/Materials/Wolf");
            var materials=spec.materials.ToDictionary(x=>x.@object,x=>MaterialFor(x));
            var root=new GameObject("StandingWolf");
            try
            {
                var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path),root.transform);
                model.name="WolfModel";
                foreach(var animator in model.GetComponentsInChildren<Animator>())UnityEngine.Object.DestroyImmediate(animator);
                var skins=model.GetComponentsInChildren<SkinnedMeshRenderer>();
                foreach(var skin in skins)
                {
                    if(!materials.TryGetValue(skin.name,out var mat))throw new InvalidOperationException("Unknown wolf mesh: "+skin.name);
                    skin.sharedMaterials=Enumerable.Repeat(mat,skin.sharedMesh.subMeshCount).ToArray();
                    skin.updateWhenOffscreen=true;
                    skin.localBounds=new Bounds(Vector3.up,Vector3.one*5);
                }
                if(skins.Length!=5)throw new InvalidOperationException("Expected five skinned wolf meshes, found "+skins.Length);
                if(skins.Count(x=>Enumerable.Range(0,x.sharedMesh.blendShapeCount).Any(i=>x.sharedMesh.GetBlendShapeName(i).EndsWith("MouthOpen")))!=3)
                    throw new InvalidOperationException("Wolf body, lining and tongue require MouthOpen");
                PrefabUtility.SaveAsPrefabAsset(root,"Assets/Resources/StandingWolf.prefab");
                AssetDatabase.SaveAssets();
                Debug.Log("WOLF_LIFE_IMPORTED meshes="+skins.Length+" triangles="+skins.Sum(x=>x.sharedMesh.triangles.Length/3));
            }
            finally {UnityEngine.Object.DestroyImmediate(root);}
        }
        static Material MaterialFor(Spec s)
        {
            var path="Assets/Art/Materials/Wolf/"+s.material+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
            m.SetColor("_BaseColor",new Color(s.color[0],s.color[1],s.color[2],s.color[3]));
            m.SetFloat("_Smoothness",s.smoothness);m.SetFloat("_Metallic",0);
            if(!string.IsNullOrEmpty(s.texture))m.SetTexture("_BaseMap",Texture(s.texture,false));
            if(!string.IsNullOrEmpty(s.normal)){m.SetTexture("_BumpMap",Texture(s.normal,true));m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",1);}
            EditorUtility.SetDirty(m);return m;
        }
        static Texture2D Texture(string name,bool normal)
        {
            var path=Folder+name;AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var i=(TextureImporter)AssetImporter.GetAtPath(path);
            i.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            i.sRGBTexture=!normal;i.maxTextureSize=4096;i.textureCompression=TextureImporterCompression.Uncompressed;
            i.mipmapEnabled=true;i.filterMode=FilterMode.Trilinear;i.anisoLevel=4;i.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}

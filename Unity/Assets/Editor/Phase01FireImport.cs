using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
namespace Werewolf.Phase01.Editor
{
 public static class Phase01FireImport
 {
  public static void Integrate()
  {
   const string texturePath="Assets/Art/Textures/Fire/fire-flipbook.png";
   AssetDatabase.Refresh();
   var importer=(TextureImporter)AssetImporter.GetAtPath(texturePath);
   if(importer==null) throw new System.Exception("Original flame atlas missing");
   importer.textureType=TextureImporterType.Default; importer.sRGBTexture=true;
   importer.alphaSource=TextureImporterAlphaSource.FromInput; importer.alphaIsTransparency=true;
   importer.mipmapEnabled=true; importer.wrapMode=TextureWrapMode.Clamp;
   importer.maxTextureSize=2048; importer.textureCompression=TextureImporterCompression.Uncompressed;
   importer.SaveAndReimport();
   Directory.CreateDirectory("Assets/Art/Materials/Fire"); AssetDatabase.Refresh();
   var shader=Shader.Find("Werewolf/CampfireParticle");
   if(shader==null) throw new System.Exception("Campfire shader missing");
   var mats=new Material[3]; var names=new[]{"AnimatedFlame","ThinSmoke","Ember"};
   for(int i=0;i<3;i++) {
    var path="Assets/Art/Materials/Fire/"+names[i]+".mat";
    mats[i]=AssetDatabase.LoadAssetAtPath<Material>(path);
    if(mats[i]==null) { mats[i]=new Material(shader); AssetDatabase.CreateAsset(mats[i],path); }
    mats[i].SetFloat("_Mode",i);
    if(i==0) mats[i].SetTexture("_MainTex",AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
    EditorUtility.SetDirty(mats[i]);
   }
   const string modelPath="Assets/Art/Exports/Circle/hearth-v20.fbx";
   var modelImporter=(ModelImporter)AssetImporter.GetAtPath(modelPath);
   modelImporter.materialImportMode=ModelImporterMaterialImportMode.None;
   modelImporter.importCameras=false;modelImporter.importLights=false;modelImporter.SaveAndReimport();
   var woodShader=Shader.Find("Werewolf/CharredWood");
   var wood=new Material(woodShader);var coal=new Material(woodShader);coal.SetFloat("_Coal",1);
   var stone=new Material(Shader.Find("Universal Render Pipeline/Lit"));
   stone.SetColor("_BaseColor",new Color(.23f,.20f,.17f));stone.SetFloat("_Smoothness",.05f);
   var hearthMaterials=new[]{wood,coal,stone};var hearthNames=new[]{"CharredWood","CoalBed","HearthStone"};
   for(int i=0;i<3;i++) {
    string path="Assets/Art/Materials/Fire/"+hearthNames[i]+".mat";
    var existing=AssetDatabase.LoadAssetAtPath<Material>(path);
    if(existing!=null){EditorUtility.CopySerialized(hearthMaterials[i],existing);Object.DestroyImmediate(hearthMaterials[i]);hearthMaterials[i]=existing;}
    else AssetDatabase.CreateAsset(hearthMaterials[i],path);
   }
   var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));
   foreach(var r in model.GetComponentsInChildren<MeshRenderer>())
    r.sharedMaterial=r.name.StartsWith("Coal_")?hearthMaterials[1]:r.name.StartsWith("Rounded")?hearthMaterials[2]:hearthMaterials[0];
   var hearthPrefab=PrefabUtility.SaveAsPrefabAsset(model,"Assets/Prefabs/HearthV20.prefab");Object.DestroyImmediate(model);
   const string prefab="Assets/Prefabs/Fire.prefab";
   var root=PrefabUtility.LoadPrefabContents(prefab);
   try {
    var vfx=root.GetComponent<CampfireVfx>() ?? root.AddComponent<CampfireVfx>();
    vfx.hearthModel=hearthPrefab;
    vfx.flameMaterial=mats[0];vfx.smokeMaterial=mats[1];vfx.emberMaterial=mats[2];
    PrefabUtility.SaveAsPrefabAsset(root,prefab);
   } finally { PrefabUtility.UnloadPrefabContents(root); }
   AssetDatabase.SaveAssets();
   Debug.Log("FIRE_V19_INTEGRATED");
  }
 }
}

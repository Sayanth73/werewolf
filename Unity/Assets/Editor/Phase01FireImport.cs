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
   const string prefab="Assets/Prefabs/Fire.prefab";
   var root=PrefabUtility.LoadPrefabContents(prefab);
   try {
    var vfx=root.GetComponent<CampfireVfx>() ?? root.AddComponent<CampfireVfx>();
    vfx.flameMaterial=mats[0];vfx.smokeMaterial=mats[1];vfx.emberMaterial=mats[2];
    PrefabUtility.SaveAsPrefabAsset(root,prefab);
   } finally { PrefabUtility.UnloadPrefabContents(root); }
   AssetDatabase.SaveAssets();
   Debug.Log("FIRE_V19_INTEGRATED");
  }
 }
}

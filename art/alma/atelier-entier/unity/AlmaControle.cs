#if UNITY_EDITOR
// Unity 6000.3.17f1. Only the dedicated Alma preview copies are imported.
// docs/reference-plugin/04-visibilite-chats-et-interactions.md §§2,4,5:
// no network, no secret role, no player targeting or vote command.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace AlmaAtelier
{
    public static class AlmaControle
    {
        const string Folder = "Assets/Editor/AlmaEssai/";
        const int Width = 1280, Height = 720;
        static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        static readonly string[] GestureBones = {
            "Head", "Neck", "UpperArm.R", "LowerArm.R", "Hand.R",
            "Index.01.R", "Index.03.R", "Middle.01.R", "Middle.02.R", "Middle.03.R",
            "Ring.01.R", "Ring.02.R", "Ring.03.R", "Pinky.01.R", "Pinky.02.R", "Pinky.03.R"
        };

        [MenuItem("Tools/Alma/Contrôle hors partie")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Quitter le mode Play.");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new InvalidOperationException("Les captures nécessitent un périphérique graphique.");
            string[] paths = { Folder + "Debout.fbx", Folder + "Assise.fbx" };
            var candidates = paths.Where(File.Exists).ToArray();
            if (candidates.Length == 0)
                throw new FileNotFoundException("Ajouter Debout.fbx ou Assise.fbx dans " + Folder);
            var root = Path.GetFullPath(Path.Combine("Library", "AlmaEssai",
                DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff", Invariant)));
            Directory.CreateDirectory(root);
            var failures = new List<string>();
            using (var log = new StreamWriter(Path.Combine(root, "rapport.txt")))
            {
                log.AutoFlush = true;
                log.WriteLine($"Unity {Application.unityVersion} / {SystemInfo.graphicsDeviceName} / {SystemInfo.graphicsDeviceType}");
                log.WriteLine($"Rendu {Width}×{Height} / {GraphicsSettings.currentRenderPipeline}");
                log.WriteLine("Scène de contrôle uniquement. Aucun essai de partie réseau ou de Player.");
                foreach (var path in candidates)
                {
                    try { Inspect(path, root, log); }
                    catch (Exception e) { failures.Add(path); log.WriteLine(e); }
                }
            }
            Debug.Log("ALMA_RAPPORT " + root);
            if (failures.Count != 0)
                throw new InvalidOperationException("Contrôle à reprendre pour " + string.Join(", ", failures));
        }

        static void Inspect(string path, string root, TextWriter log)
        {
            var label = Path.GetFileNameWithoutExtension(path);
            log.WriteLine($"\n{label}");
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) throw new InvalidDataException(path);
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.animationCompression = ModelImporterAnimationCompression.Off;
            imp.importAnimation = true;
            imp.importBlendShapes = true;
            imp.optimizeGameObjects = false;
            imp.importCameras = false;
            imp.importLights = false;
            imp.SaveAndReimport();
            log.WriteLine($"Empreinte après import {AssetDatabase.GetAssetDependencyHash(path)}");
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) throw new InvalidDataException("Modèle absent après import.");
            var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal) && c.length > .001f)
                .OrderBy(c => c.name, StringComparer.Ordinal).ToArray();
            var problems = new List<string>();
            var preview = new PreviewRenderUtility();
            try
            {
                var sample = preview.InstantiatePrefabInScene(asset);
                var anim = sample.GetComponentInChildren<Animator>(true);
                if (anim == null || anim.avatar == null || !anim.avatar.isValid || anim.avatar.isHuman)
                    problems.Add("Avatar Generic invalide ou absent.");
                if (anim != null) anim.enabled = false;
                if ((sample.transform.localScale - Vector3.one).sqrMagnitude > .000001f)
                    problems.Add("Échelle racine différente de un.");
                var skins = sample.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if (skins.Length == 0 || skins.Any(s => s.sharedMesh == null || s.bones.Any(t => t == null)))
                    throw new InvalidDataException("Maillage pondéré absent ou liaison manquante.");
                var bones = skins.SelectMany(s => s.bones).Distinct().Count();
                var names = new HashSet<string>(sample.GetComponentsInChildren<Transform>(true).Select(t => t.name));
                var missing = GestureBones.Where(b => !names.Contains(b)).ToArray();
                var shapes = skins.SelectMany(s => Enumerable.Range(0, s.sharedMesh.blendShapeCount)
                    .Select(i => s.sharedMesh.GetBlendShapeName(i))).Distinct().ToArray();
                log.WriteLine($"Peaux {skins.Length}, os liés {bones}, clips {clips.Length}, formes {string.Join(", ", shapes)}");
                if (bones == 0) problems.Add("Aucun os lié.");
                if (missing.Length > 0) log.WriteLine("À adapter pour AvatarExpression.cs — " + string.Join(", ", missing));
                if (!shapes.Any(n => n.EndsWith("MouthOpen", StringComparison.Ordinal)))
                    log.WriteLine("Pilote vocal du dépôt à adapter, aucune forme MouthOpen.");
                else
                {
                    float delta = CheckMouth(skins);
                    log.WriteLine($"MouthOpen de 0 à 100, déplacement maximal {delta:F3} mm.");
                    if (delta < .01f) problems.Add("MouthOpen sans effet mesurable.");
                }
                if (label == "Assise" && (clips.Length < 5 || bones <= 40 ||
                    new[] { "Idle", "Regard_Gauche", "Regard_Droite" }.Any(k => !clips.Any(c => c.name.Contains(k)))))
                    log.WriteLine("Contrat historique CharacterImportTests incomplet. Ne pas substituer au prefab.");
                var renderers = sample.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) throw new InvalidDataException("Aucun rendu actif.");
                if (renderers.Any(r => r.sharedMaterials.Any(m => m == null || m.shader == null || !m.shader.isSupported)))
                    problems.Add("Matériau absent ou shader non pris en charge.");
                var bounds = new Bounds();
                bool initialized = false;
                var rest = new Mesh();
                try
                {
                    foreach (var r in renderers)
                    {
                        if (r is SkinnedMeshRenderer skinned)
                        {
                            skinned.BakeMesh(rest, false);
                            foreach (var point in rest.vertices)
                            {
                                var v = r.transform.TransformPoint(point);
                                if (!float.IsFinite(v.sqrMagnitude))
                                    throw new InvalidDataException("Position au repos non finie.");
                                if (!initialized) bounds = new Bounds(v, Vector3.zero);
                                else bounds.Encapsulate(v);
                                initialized = true;
                            }
                        }
                        else
                        {
                            if (!initialized) bounds = r.bounds;
                            else bounds.Encapsulate(r.bounds);
                            initialized = true;
                        }
                    }
                }
                finally { Object.DestroyImmediate(rest); }
                if (!initialized) throw new InvalidDataException("Aucun sommet visible.");
                log.WriteLine($"Étendue du rendu au repos {bounds.size.ToString("F4")} m, ordonnée basse {bounds.min.y:F4} m.");
                if (label == "Debout" && Mathf.Abs(bounds.size.y - 1.735f) > .05f)
                    log.WriteLine("Hauteur à contrôler. La boîte des rendus peut inclure les accessoires.");
                foreach (var clip in clips)
                {
                    float mm = Displacement(sample, skins, clip);
                    log.WriteLine($"{clip.name} / {clip.length:F3} s / déplacement maximal observé {mm:F3} mm");
                    if (mm < .01f) log.WriteLine("Mouvement non détecté dans les neuf échantillons.");
                }
                if (clips.Length == 0) problems.Add("Aucun clip embarqué.");
                Object.DestroyImmediate(sample);
            }
            finally { preview.Cleanup(); }
            int n = 0;
            foreach (var count in new[] { 1, 6, 12 })
                Frames(asset, clips.FirstOrDefault(c => c.name.Contains("Vote")) ?? clips.FirstOrDefault(),
                    label, count, root, log, ref n);
            if (n != 6) problems.Add("Jeu de captures incomplet.");
            if (problems.Count > 0) throw new InvalidDataException(string.Join(" ", problems));
        }

        static float CheckMouth(SkinnedMeshRenderer[] skins)
        {
            var bake = new Mesh();
            float maxSq = 0;
            try
            {
                foreach (var s in skins)
                for (int i = 0; i < s.sharedMesh.blendShapeCount; i++)
                {
                    if (!s.sharedMesh.GetBlendShapeName(i).EndsWith("MouthOpen", StringComparison.Ordinal))
                        continue;
                    float original = s.GetBlendShapeWeight(i);
                    try
                    {
                        s.SetBlendShapeWeight(i, 0);
                        s.BakeMesh(bake, false);
                        var start = bake.vertices;
                        s.SetBlendShapeWeight(i, 100);
                        s.BakeMesh(bake, false);
                        var end = bake.vertices;
                        for (int k = 0; k < start.Length; k++)
                        {
                            var delta = s.transform.TransformVector(end[k] - start[k]);
                            if (!float.IsFinite(delta.sqrMagnitude)) throw new InvalidDataException("Sommet de bouche non fini.");
                            maxSq = Mathf.Max(maxSq, delta.sqrMagnitude);
                        }
                    }
                    finally { s.SetBlendShapeWeight(i, original); }
                }
            }
            finally { Object.DestroyImmediate(bake); }
            return Mathf.Sqrt(maxSq) * 1000;
        }

        static float Displacement(GameObject go, SkinnedMeshRenderer[] skins, AnimationClip clip)
        {
            float maxSq = 0;
            var original = new Vector3[skins.Length][];
            var bake = new Mesh();
            try
            {
                for (int step = 0; step <= 8; step++)
                {
                    clip.SampleAnimation(go, clip.length * step / 8f);
                    for (int i = 0; i < skins.Length; i++)
                    {
                        var s = skins[i];
                        s.BakeMesh(bake, false);
                        var points = bake.vertices;
                        if (points.Length == 0) throw new InvalidDataException("Maillage vide.");
                        if (step == 0) original[i] = new Vector3[points.Length];
                        for (int k = 0; k < points.Length; k++)
                        {
                            var p = s.transform.TransformPoint(points[k]);
                            if (float.IsNaN(p.sqrMagnitude) || p.sqrMagnitude > 100f)
                                throw new InvalidDataException("Sommet hors plage ou non fini dans " + clip.name);
                            if (step == 0) original[i][k] = p;
                            else maxSq = Mathf.Max(maxSq, (original[i][k] - p).sqrMagnitude);
                        }
                    }
                }
            }
            finally { Object.DestroyImmediate(bake); }
            return Mathf.Sqrt(maxSq) * 1000;
        }

        static void Frames(GameObject source, AnimationClip clip, string label, int count, string root, TextWriter log, ref int n)
        {
            var p = new PreviewRenderUtility();
            try
            {
                var models = new GameObject[count];
                float radius = count == 1 ? 0 : Mathf.Lerp(2.6f, 3.4f, (count-6)/6f);
                for (int id = 0; id < count; id++)
                {
                    float angle = id * Mathf.PI * 2f / count;
                    var anchor = EditorUtility.CreateGameObjectWithHideFlags("Emplacement " + id, HideFlags.HideAndDontSave, Type.EmptyTypes);
                    p.AddSingleGO(anchor);
                    anchor.transform.SetPositionAndRotation(new Vector3(Mathf.Sin(angle)*radius, 0, (1-Mathf.Cos(angle))*radius),
                        Quaternion.Euler(0, -angle * Mathf.Rad2Deg, 0));
                    models[id] = p.InstantiatePrefabInScene(source);
                    models[id].transform.SetParent(anchor.transform, false);
                    foreach (var anim in models[id].GetComponentsInChildren<Animator>()) anim.enabled = false;
                }
                p.ambientColor = new Color(.32f, .30f, .33f);
                var lights = p.lights;
                lights[0].transform.rotation = Quaternion.Euler(42, 146, 0);
                lights[0].intensity = 1.4f;
                lights[1].transform.rotation = Quaternion.Euler(10, -22, 0);
                lights[1].intensity = 1.1f;
                foreach (bool near in new[] { true, false })
                {
                    var eye = near ? new Vector3(1.2f,1.15f,2.4f) : new Vector3(.2f,1.3f,4f);
                    p.camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(Vector3.up * .78f - eye));
                    p.camera.fieldOfView = near ? 42 : 60;
                    p.camera.nearClipPlane = .03f;
                    p.camera.farClipPlane = 20;
                    p.camera.clearFlags = CameraClearFlags.SolidColor;
                    p.camera.backgroundColor = new Color(.055f, .049f, .089f);
                    string key = label + "-" + count + "-" + (near ? "proche" : "cercle");
                    var clock = new Stopwatch();
                    for (int step = -4; step < 24; step++)
                    {
                        if (step == 0) clock.Start();
                        if (clip != null)
                            for (int k = 0; k < count; k++)
                                clip.SampleAnimation(models[k], clip.length * Mathf.Repeat(step/24f + k*.13f, 1f));
                        Texture2D tex = null;
                        p.BeginStaticPreview(new Rect(0,0,Width,Height));
                        try { p.Render(true, false); }
                        finally { tex = p.EndStaticPreview(); }
                        try
                        {
                            if (step == 12)
                            {
                                clock.Stop();
                                var pixels = tex.GetPixels32();
                                var corner = pixels[0];
                                if (!pixels.Any(v => v.r != corner.r || v.g != corner.g || v.b != corner.b))
                                    throw new InvalidDataException("Capture uniforme dans " + key);
                                File.WriteAllBytes(Path.Combine(root,key+".png"),tex.EncodeToPNG());
                                clock.Start();
                                n++;
                            }
                        }
                        finally { Object.DestroyImmediate(tex); }
                    }
                    clock.Stop();
                    log.WriteLine(string.Format(Invariant, "{0} / {1:F2} ms par image / {2:F2} images par seconde en aperçu avec relecture GPU",
                        key, clock.Elapsed.TotalMilliseconds/24, 24/clock.Elapsed.TotalSeconds));
                }
            }
            finally { p.Cleanup(); }
        }
    }
}
#endif

using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace Werewolf.Editor
{
    // Deliberately accepts only the reviewed standing V17 export. Animation belongs to the
    // private replica driver; the two glTF animation clips are intentionally not imported.
    [ScriptedImporter(1, "almaglb")]
    public sealed class AlmaModelImporter : ScriptedImporter
    {
        const string SourceHash = "1bd91933c4b71c4b84a4fa40e279b20e00a53f40fc89446439d357bbe6f2fca2";
        const string ShaderPath = "Assets/Art/Shaders/AlmaLit.shader";
        const int ExpectedNodes = 108, ExpectedMeshes = 53, ExpectedJoints = 54;

        [Serializable] sealed class Document { public Node[] nodes; public GMesh[] meshes; public Skin[] skins; public Accessor[] accessors; public BufferView[] bufferViews; public GMaterial[] materials; }
        [Serializable] sealed class Node { public string name; public int[] children; public float[] translation, rotation, scale; public int mesh, skin; }
        [Serializable] sealed class GMesh { public string name; public Primitive[] primitives; public Extras extras; public float[] weights; }
        [Serializable] sealed class Extras { public string[] targetNames; }
        [Serializable] sealed class Primitive { public Attributes attributes; public int indices, material, mode; public Target[] targets; }
        [Serializable] sealed class Attributes { public int POSITION, NORMAL, COLOR_0, JOINTS_0, WEIGHTS_0; }
        [Serializable] sealed class Target { public int POSITION, NORMAL; }
        [Serializable] sealed class Skin { public int[] joints; public int inverseBindMatrices; }
        [Serializable] sealed class Accessor { public int bufferView, byteOffset, componentType, count; public string type; public bool normalized; public Sparse sparse; }
        [Serializable] sealed class Sparse { public int count; public SparsePart indices, values; }
        [Serializable] sealed class SparsePart { public int bufferView, byteOffset, componentType; }
        [Serializable] sealed class BufferView { public int byteOffset, byteLength, byteStride; }
        [Serializable] sealed class GMaterial { public string name; public Pbr pbrMetallicRoughness; public float[] emissiveFactor; public Extensions extensions; }
        [Serializable] sealed class Pbr { public float[] baseColorFactor; public float metallicFactor, roughnessFactor; }
        [Serializable] sealed class Extensions { public Emissive KHR_materials_emissive_strength; }
        [Serializable] sealed class Emissive { public float emissiveStrength; }

        byte[] bytes;
        int binStart, binLength;
        Document doc;

        public override void OnImportAsset(AssetImportContext context)
        {
            context.DependsOnSourceAsset(ShaderPath);
            bytes = File.ReadAllBytes(context.assetPath);
            using (var sha = SHA256.Create())
                if (BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant() != SourceHash)
                    throw new InvalidDataException("Alma importer accepts only the reviewed standing V17 GLB.");
            Check(U32(0) == 0x46546C67 && U32(4) == 2 && U32(8) == bytes.Length, "Invalid GLB header");
            int jsonLength = checked((int)U32(12));
            Check(U32(16) == 0x4E4F534A, "Missing JSON chunk");
            int binHeader = checked(20 + jsonLength);
            binLength = checked((int)U32(binHeader));
            Check(U32(binHeader + 4) == 0x004E4942, "Missing BIN chunk");
            binStart = binHeader + 8;
            Check((long)binStart + binLength <= bytes.Length, "Truncated BIN chunk");
            doc = JsonUtility.FromJson<Document>(Encoding.UTF8.GetString(bytes, 20, jsonLength));
            Check(doc.nodes.Length == ExpectedNodes && doc.meshes.Length == ExpectedMeshes && doc.skins.Length == 1 &&
                  doc.skins[0].joints.Length == ExpectedJoints && doc.skins[0].inverseBindMatrices == 0 &&
                  doc.accessors[0].type == "MAT4", "Unexpected standing V17 topology");
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            Check(shader != null && shader.name == "Werewolf/AlmaLit", "AlmaLit shader missing");

            var root = new GameObject("AlmaDebout");
            var transforms = new Transform[55];
            for (int i = 0; i < transforms.Length; i++)
            {
                var node = doc.nodes[i];
                var go = new GameObject("Alma:" + node.name);
                transforms[i] = go.transform;
                transforms[i].SetParent(root.transform, false);
                SetTrs(transforms[i], node);
            }
            for (int i = 0; i < transforms.Length; i++)
                if (doc.nodes[i].children != null)
                    foreach (int child in doc.nodes[i].children)
                    {
                        Check(child >= 0 && child < transforms.Length, "Unexpected skeleton child");
                        transforms[child].SetParent(transforms[i], false);
                    }
            var skin = doc.skins[0];
            var bones = new Transform[skin.joints.Length];
            for (int i = 0; i < bones.Length; i++) bones[i] = transforms[skin.joints[i]];
            var binds = ReadMatrices(skin.inverseBindMatrices, bones.Length);

            // Indigo is the torso and must be the first enabled renderer for existing evidence/click code.
            int[] meshOrder = new int[ExpectedMeshes];
            int indigo = -1;
            for (int i = 0; i < ExpectedMeshes; i++) if (doc.meshes[i].name == "Alma · Indigo") indigo = i;
            Check(indigo >= 0, "Torso mesh missing");
            meshOrder[0] = indigo;
            for (int i = 0, at = 1; i < ExpectedMeshes; i++) if (i != indigo) meshOrder[at++] = i;

            foreach (int meshIndex in meshOrder)
            {
                int nodeIndex = 55 + meshIndex;
                var node = doc.nodes[nodeIndex];
                Check(node.mesh == meshIndex && node.skin == 0, "Unexpected mesh node order");
                var go = new GameObject(node.name);
                go.transform.SetParent(root.transform, false);
                SetTrs(go.transform, node);
                var renderer = go.AddComponent<SkinnedMeshRenderer>();
                var mesh = BuildMesh(doc.meshes[meshIndex], binds, meshIndex);
                renderer.sharedMesh = mesh;
                renderer.bones = bones;
                renderer.rootBone = transforms[53];
                renderer.localBounds = mesh.bounds;
                // Animated hands and head can leave the mesh's authored rest bounds.
                renderer.updateWhenOffscreen = true;
                context.AddObjectToAsset("mesh_" + meshIndex.ToString("D2"), mesh);
                var primitives = doc.meshes[meshIndex].primitives;
                var materials = new Material[primitives.Length];
                for (int p = 0; p < primitives.Length; p++)
                {
                    var primitive = primitives[p];
                    var material = BuildMaterial(shader, primitive, meshIndex, p);
                    context.AddObjectToAsset("mat_" + meshIndex.ToString("D2") + "_" + p.ToString("D2"), material);
                    materials[p] = material;
                }
                renderer.sharedMaterials = materials;
            }
            context.AddObjectToAsset("AlmaDebout", root);
            context.SetMainObject(root);
        }

        static void Check(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
        uint U32(int offset) { Check(offset >= 0 && offset + 4 <= bytes.Length, "GLB read out of range"); return BitConverter.ToUInt32(bytes, offset); }
        static float Component(float[] a, int i, float fallback) { return a != null && a.Length > i ? a[i] : fallback; }
        static Vector3 Mirror(Vector3 v) { return new Vector3(-v.x, v.y, v.z); }
        static void SetTrs(Transform t, Node n)
        {
            t.localPosition = Mirror(new Vector3(Component(n.translation, 0, 0), Component(n.translation, 1, 0), Component(n.translation, 2, 0)));
            t.localRotation = new Quaternion(Component(n.rotation, 0, 0), -Component(n.rotation, 1, 0), -Component(n.rotation, 2, 0), Component(n.rotation, 3, 1));
            t.localScale = new Vector3(Component(n.scale, 0, 1), Component(n.scale, 1, 1), Component(n.scale, 2, 1));
        }
        Matrix4x4[] ReadMatrices(int accessor, int count)
        {
            var values = Read(accessor, 16);
            Check(values.Length == count * 16, "Bind matrix count mismatch");
            var result = new Matrix4x4[count];
            var reflection = Matrix4x4.Scale(new Vector3(-1, 1, 1));
            for (int i = 0; i < count; i++)
            {
                var m = new Matrix4x4();
                for (int c = 0; c < 4; c++) for (int r = 0; r < 4; r++) m[r, c] = values[i * 16 + c * 4 + r];
                result[i] = reflection * m * reflection;
            }
            return result;
        }
        Mesh BuildMesh(GMesh source, Matrix4x4[] binds, int meshIndex)
        {
            Check(source.primitives != null && source.primitives.Length > 0, "Empty mesh");
            var vertices = new List<Vector3>(); var normals = new List<Vector3>();
            var colors = new List<Color32>(); var weights = new List<BoneWeight>();
            var shapes = new List<(string name, Vector3[] positions, Vector3[] normals)>();
            var triangles = new List<int[]>();
            int total = 0;
            foreach (var p in source.primitives) total += doc.accessors[p.attributes.POSITION].count;
            foreach (var p in source.primitives)
            {
                Check(p.mode == 0 || p.mode == 4, "Only triangles supported");
                int count = doc.accessors[p.attributes.POSITION].count, start = vertices.Count;
                var pos = Read(p.attributes.POSITION, 3); var norm = Read(p.attributes.NORMAL, 3);
                var joint = Read(p.attributes.JOINTS_0, 4); var influence = Read(p.attributes.WEIGHTS_0, 4);
                bool hasColor = HasColor(p);
                var color = hasColor ? Read(p.attributes.COLOR_0, 4) : null;
                for (int v = 0; v < count; v++)
                {
                    vertices.Add(Mirror(V3(pos, v)));
                    normals.Add(Mirror(V3(norm, v)).normalized);
                    colors.Add(hasColor ? new Color32(Byte(color[v*4]), Byte(color[v*4+1]), Byte(color[v*4+2]), Byte(color[v*4+3])) : new Color32(255,255,255,255));
                    int k = v * 4;
                    var bw = new BoneWeight { boneIndex0 = (int)joint[k], boneIndex1 = (int)joint[k+1], boneIndex2 = (int)joint[k+2], boneIndex3 = (int)joint[k+3], weight0 = influence[k], weight1 = influence[k+1], weight2 = influence[k+2], weight3 = influence[k+3] };
                    Check(bw.boneIndex0 < binds.Length && bw.boneIndex1 < binds.Length && bw.boneIndex2 < binds.Length && bw.boneIndex3 < binds.Length, "Joint outside skin");
                    float sum = bw.weight0 + bw.weight1 + bw.weight2 + bw.weight3;
                    if (sum > 0) { bw.weight0 /= sum; bw.weight1 /= sum; bw.weight2 /= sum; bw.weight3 /= sum; }
                    weights.Add(bw);
                }
                var ix = Read(p.indices, 1); var tris = new int[ix.Length];
                Check(ix.Length % 3 == 0, "Non-triangular index count");
                for (int i = 0; i < ix.Length; i += 3)
                { tris[i] = start + (int)ix[i]; tris[i+1] = start + (int)ix[i+2]; tris[i+2] = start + (int)ix[i+1]; }
                triangles.Add(tris);
                if (p.targets != null)
                {
                    for (int s = 0; s < p.targets.Length; s++)
                    {
                        while (shapes.Count <= s) shapes.Add((source.extras != null && source.extras.targetNames != null && s < source.extras.targetNames.Length ? source.extras.targetNames[s] : "Shape_" + s, new Vector3[total], new Vector3[total]));
                        var target = p.targets[s];
                        // A sparse POSITION without a bufferView is valid; accessor zero is a real MAT4.
                        if (target.POSITION != 0)
                        {
                            var delta = Read(target.POSITION, 3);
                            for (int v = 0; v < count; v++) shapes[s].positions[start + v] = Mirror(V3(delta, v));
                        }
                        if (target.NORMAL != 0)
                        {
                            var delta = Read(target.NORMAL, 3);
                            for (int v = 0; v < count; v++) shapes[s].normals[start + v] = Mirror(V3(delta, v));
                        }
                    }
                }
            }
            var mesh = new Mesh { name = source.name, indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetColors(colors); mesh.boneWeights = weights.ToArray(); mesh.bindposes = binds;
            // Bind-space metres stay fixed while the skin moves; only fabric needs UV4.
            bool hasFabric = false;
            foreach (var primitive in source.primitives)
                if (WeaveStrength(doc.materials[primitive.material].name) > 0) { hasFabric = true; break; }
            if (hasFabric) mesh.SetUVs(3, vertices);
            mesh.subMeshCount = triangles.Count;
            for (int i = 0; i < triangles.Count; i++) mesh.SetTriangles(triangles[i], i, false);
            foreach (var shape in shapes) mesh.AddBlendShapeFrame(shape.name, 100, shape.positions, shape.normals, new Vector3[total]);
            mesh.RecalculateBounds();
            // Bounds stay mesh-specific; the neck correction and morph displacement fit inside this margin.
            var bounds = mesh.bounds; bounds.Expand(0.08f); mesh.bounds = bounds;
            return mesh;
        }
        static Vector3 V3(float[] data, int i) { i *= 3; return new Vector3(data[i], data[i+1], data[i+2]); }
        static byte Byte(float linear) { return (byte)Mathf.RoundToInt(Mathf.Clamp01(linear) * 255); }
        bool HasColor(Primitive p) { return p.attributes.COLOR_0 != 0 && doc.accessors[p.attributes.COLOR_0].type == "VEC4"; }
        static float WeaveStrength(string name)
        {
            switch (name)
            {
                case "Nuit": case "Indigo": case "Jupe": return 0.03f;
                case "Lin": return 0.025f;
                case "Creme": return 0.015f;
                case "Bleuet": case "Brique": case "Liseron": return 0.02f;
                default: return 0;
            }
        }
        Material BuildMaterial(Shader shader, Primitive primitive, int meshIndex, int primitiveIndex)
        {
            var source = doc.materials[primitive.material];
            var pbr = source.pbrMetallicRoughness;
            var m = new Material(shader) { name = source.name + " [" + meshIndex + ":" + primitiveIndex + "]" };
            var c = pbr != null ? pbr.baseColorFactor : null;
            m.SetVector("_BaseColor", new Vector4(Component(c,0,1), Component(c,1,1), Component(c,2,1), Component(c,3,1)));
            m.SetFloat("_Metallic", pbr == null ? 1 : pbr.metallicFactor);
            m.SetFloat("_Smoothness", 1 - (pbr == null ? 1 : pbr.roughnessFactor));
            m.SetFloat("_UseVertexColor", HasColor(primitive) ? 1 : 0);
            m.SetFloat("_WeaveStrength", WeaveStrength(source.name));
            float[] e = source.emissiveFactor;
            float strength = source.extensions != null && source.extensions.KHR_materials_emissive_strength != null &&
                source.extensions.KHR_materials_emissive_strength.emissiveStrength > 0
                ? source.extensions.KHR_materials_emissive_strength.emissiveStrength : 1;
            m.SetVector("_EmissionColor", new Vector4(Component(e,0,0)*strength, Component(e,1,0)*strength, Component(e,2,0)*strength, 1));
            return m;
        }
        float[] Read(int accessorIndex, int expectedComponents)
        {
            Check(accessorIndex >= 0 && accessorIndex < doc.accessors.Length, "Accessor out of range");
            var a = doc.accessors[accessorIndex];
            int components = a.type == "SCALAR" ? 1 : a.type == "VEC3" ? 3 : a.type == "VEC4" ? 4 : a.type == "MAT4" ? 16 : -1;
            Check(components == expectedComponents, "Accessor type mismatch");
            int size = a.componentType == 5126 ? 4 : a.componentType == 5123 ? 2 : a.componentType == 5121 ? 1 : -1;
            Check(size > 0, "Unsupported component type");
            var values = new float[checked(a.count * components)];
            // JsonUtility's missing int is zero: view 0 belongs to the actual MAT4 accessor.
            // Sparse-only accessors have no base view and are initialized with zeros.
            bool hasBase = a.sparse == null || a.bufferView != 0 || accessorIndex == 0;
            if (hasBase)
            {
                var view = doc.bufferViews[a.bufferView]; int stride = view.byteStride > 0 ? view.byteStride : components * size;
                for (int i = 0; i < a.count; i++)
                    for (int c = 0; c < components; c++)
                        values[i*components+c] = Scalar(view.byteOffset + a.byteOffset + i*stride + c*size, a.componentType, a.normalized);
            }
            if (a.sparse != null && a.sparse.count > 0)
            {
                var sparse = a.sparse;
                var indices = doc.bufferViews[sparse.indices.bufferView];
                var data = doc.bufferViews[sparse.values.bufferView];
                int indexSize = sparse.indices.componentType == 5123 ? 2 : sparse.indices.componentType == 5121 ? 1 : 4;
                for (int i = 0; i < sparse.count; i++)
                {
                    int index = (int)Scalar(indices.byteOffset + sparse.indices.byteOffset + i*indexSize, sparse.indices.componentType, false);
                    Check(index >= 0 && index < a.count, "Sparse index outside accessor");
                    for (int c = 0; c < components; c++) values[index*components+c] = Scalar(data.byteOffset + sparse.values.byteOffset + (i*components+c)*size, a.componentType, a.normalized);
                }
            }
            return values;
        }
        float Scalar(int offset, int type, bool normalized)
        {
            int size = type == 5126 || type == 5125 ? 4 : type == 5123 ? 2 : 1;
            Check(offset >= 0 && (long)offset + size <= binLength, "Binary accessor outside BIN");
            int at = binStart + offset;
            if (type == 5126) return BitConverter.ToSingle(bytes, at);
            if (type == 5125) return BitConverter.ToUInt32(bytes, at);
            if (type == 5123) { ushort v = BitConverter.ToUInt16(bytes, at); return normalized ? v / 65535f : v; }
            if (type == 5121) return normalized ? bytes[at] / 255f : bytes[at];
            throw new InvalidDataException("Unsupported accessor component");
        }
    }
}

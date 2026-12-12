#!/usr/bin/env python3
"""Inspect Alma's source GLBs and emit per-primitive linear shader inputs.

Usage: python3 alma_glb_contract.py [--test]
No Unity import or graphics runtime is involved.
"""

import hashlib
import json
import math
from pathlib import Path
import struct
import sys
import unittest


ROOT = Path(__file__).resolve().parents[4]
SOURCES = {
    "Debout": ROOT / "Unity/Assets/Resources/AlmaDebout.almaglb",
    "Assise": ROOT / "art/alma/modeles/v17/Assise.glb",
}


def read_glb(path):
    with path.open("rb") as stream:
        header = stream.read(12)
        if len(header) != 12:
            raise ValueError(f"{path}: short GLB header")
        magic, version, total = struct.unpack("<4sII", header)
        if magic != b"glTF" or version != 2 or total != path.stat().st_size:
            raise ValueError(f"{path}: invalid GLB header")
        length, kind = struct.unpack("<I4s", stream.read(8))
        if kind != b"JSON" or length > total - 20:
            raise ValueError(f"{path}: missing JSON chunk")
        return json.loads(stream.read(length))


def inventory(gltf):
    materials = gltf.get("materials", [])
    result = []
    for mesh_index, mesh in enumerate(gltf["meshes"]):
        for primitive_index, primitive in enumerate(mesh["primitives"]):
            material_index = primitive.get("material")
            material = materials[material_index] if material_index is not None else {}
            pbr = material.get("pbrMetallicRoughness", {})
            emission = material.get("emissiveFactor", [0, 0, 0])
            strength = material.get("extensions", {}).get(
                "KHR_materials_emissive_strength", {}
            ).get("emissiveStrength", 1)
            color_accessor = primitive.get("attributes", {}).get("COLOR_0")
            result.append({
                "meshIndex": mesh_index,
                "meshName": mesh.get("name", ""),
                "primitiveIndex": primitive_index,
                "materialIndex": material_index,
                "materialName": material.get("name", ""),
                "hasColor0": color_accessor is not None,
                "color0Accessor": color_accessor,
                "_UseVertexColor": 1 if color_accessor is not None else 0,
                "_BaseColor": pbr.get("baseColorFactor", [1, 1, 1, 1]),
                "_Metallic": pbr.get("metallicFactor", 1),
                "_Smoothness": 1 - pbr.get("roughnessFactor", 1),
                "_EmissionColor": [component * strength for component in emission] + [1],
                "doubleSided": material.get("doubleSided", False),
                "alphaMode": material.get("alphaMode", "OPAQUE"),
            })
    return result


def source_inventory():
    return {name: inventory(read_glb(path)) for name, path in SOURCES.items()}


class ContractTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.glbs = {name: read_glb(path) for name, path in SOURCES.items()}
        cls.data = {name: inventory(glb) for name, glb in cls.glbs.items()}

    def test_standing_vertex_pigments(self):
        # Independent V17 reference, in GLB mesh order. Skip padding and missing channels.
        source = SOURCES["Debout"].read_bytes()
        glb = self.glbs["Debout"]
        binary = 20 + struct.unpack_from("<I", source, 12)[0]
        size, kind = struct.unpack_from("<I4s", source, binary)
        self.assertEqual(kind, b"BIN\0")
        self.assertEqual(binary + 8 + size, len(source))
        pigments = hashlib.sha256()
        vertices = 0
        for row in self.data["Debout"]:
            if not row["hasColor0"]:
                continue
            a = glb["accessors"][row["color0Accessor"]]
            view = glb["bufferViews"][a["bufferView"]]
            start = binary + 8 + view.get("byteOffset", 0) + a.get("byteOffset", 0)
            self.assertEqual(view.get("byteStride", 4), 4)
            vertices += a["count"]
            pigments.update(source[start:start + 4*a["count"]])
        self.assertEqual(vertices, 111040)
        self.assertEqual(pigments.hexdigest(),
                         "8644dbb32fff4c9453aa9c64c945b3f46bdc473ae074288cd0a9048459f62128")

    def test_primitive_index_and_color_contract(self):
        for name, glb in self.glbs.items():
            rows = self.data[name]
            self.assertEqual(len(rows), sum(len(mesh["primitives"]) for mesh in glb["meshes"]))
            self.assertEqual(len(rows), 53)
            self.assertEqual(sum(row["hasColor0"] for row in rows), 33)
            self.assertTrue(any(not row["hasColor0"] for row in rows))
            for row in rows:
                primitive = glb["meshes"][row["meshIndex"]]["primitives"][row["primitiveIndex"]]
                self.assertEqual(row["hasColor0"], "COLOR_0" in primitive["attributes"])
                self.assertEqual(row["_UseVertexColor"], int(row["hasColor0"]))
                if row["hasColor0"]:
                    accessor = glb["accessors"][row["color0Accessor"]]
                    self.assertEqual(accessor["type"], "VEC4")
                    self.assertEqual(accessor["componentType"], 5121)
                    self.assertTrue(accessor["normalized"])

    def test_linear_factors_and_hdr_emission(self):
        hdr_found = False
        for name, glb in self.glbs.items():
            for row in self.data[name]:
                material = glb["materials"][row["materialIndex"]]
                pbr = material.get("pbrMetallicRoughness", {})
                self.assertEqual(row["_BaseColor"], pbr.get("baseColorFactor", [1, 1, 1, 1]))
                self.assertAlmostEqual(row["_Smoothness"], 1 - pbr.get("roughnessFactor", 1))
                self.assertEqual(row["_Metallic"], pbr.get("metallicFactor", 1))
                strength = material.get("extensions", {}).get("KHR_materials_emissive_strength", {}).get("emissiveStrength", 1)
                expected = [v * strength for v in material.get("emissiveFactor", [0, 0, 0])]
                for actual, target in zip(row["_EmissionColor"][:3], expected):
                    self.assertTrue(math.isclose(actual, target, rel_tol=1e-7))
                hdr_found |= max(expected) > 1
                self.assertEqual(row["alphaMode"], "OPAQUE")
                self.assertTrue(row["doubleSided"])
        self.assertTrue(hdr_found)


if __name__ == "__main__":
    if sys.argv[1:] == ["--test"]:
        unittest.main(argv=[sys.argv[0]])
    elif sys.argv[1:]:
        raise SystemExit("usage: alma_glb_contract.py [--test]")
    else:
        print(json.dumps(source_inventory(), ensure_ascii=False, indent=2))

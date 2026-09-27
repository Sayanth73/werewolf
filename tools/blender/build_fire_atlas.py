"""Bake an original, looping campfire flipbook with Blender's Python runtime.

Run: /Applications/Blender.app/Contents/MacOS/blender -b --python tools/blender/build_fire_atlas.py

The visible source is an analytic, animated flame field, not a fluid simulation.
Frames 0..63 progress left to right, then downward from the TOP atlas row.
"""

from pathlib import Path
import math
import struct
import zlib

import bpy
import numpy as np


ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "art/blender/phase01/fire-v19"
ATLAS = ROOT / "Unity/Assets/Art/Textures/Fire/fire-flipbook.png"
BLEND = SOURCE / "fire-v19.blend"
SOURCE.mkdir(parents=True, exist_ok=True)
ATLAS.parent.mkdir(parents=True, exist_ok=True)

TILE = 256
COUNT = 64
TAU = 2 * math.pi
y, x = np.mgrid[0:TILE, 0:TILE].astype(np.float32)
x = (x + .5) / TILE * 2 - 1
y = 1 - (y + .5) / TILE


def smooth(a, b, value):
    t = np.clip((value - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def ribbon(cx, half_width, height, feather):
    """Soft sided, vertically torn flame ribbon in normalized coordinates."""
    horizontal = smooth(half_width + feather, half_width - feather, np.abs(x - cx))
    crown = 1 - smooth(height - .12, height + .015, y)
    foot = smooth(.012, .105, y)
    return horizontal * crown * foot


def flame_frame(index):
    t = index / COUNT * TAU
    # Advected sine fields wrap exactly after frame 63; no random frame jumps.
    drift = .075 * np.sin(5.6*y - t) + .038 * np.sin(12*y + 2*t + .6)
    drift += .018 * np.sin(26*y - 3*t)
    edge = .025*np.sin(31*y - 3*t) + .014*np.sin(67*y + 5*t)
    height = .91 + .046*np.sin(t+.4) + .026*np.sin(3*t+1.1)
    body_width = (.32*(1 - np.clip(y/height, 0, 1))**.65 + .025)
    body_width *= 1 + .09*np.sin(11*y+2*t) + .07*np.sin(23*y-3*t)
    body = ribbon(drift, body_width + edge, height, .075)

    # Two asymmetrical tongues periodically split and rejoin the broad base.
    left_x = -.19 - .18*smooth(.17,.8,y) + .09*np.sin(8*y-t+1.5)
    left_x += .035*np.sin(20*y-2*t)
    left_w = .16*np.clip(1-y/.82,0,1)**.7 + .008
    left_h = .68 + .10*np.sin(t+1.8)
    left = ribbon(left_x, np.maximum(left_w, .009), left_h, .048)
    left *= 1 - smooth(left_h-.08,left_h+.02,y)*.3

    right_x = .17 + .15*smooth(.15,.79,y) + .08*np.sin(7*y+t+.8)
    right_x += .026*np.sin(22*y+2*t)
    right_w = .135*np.clip(1-y/.85,0,1)**.7 + .008
    right_h = .72 + .10*np.sin(t+4.1)
    right = ribbon(right_x, np.maximum(right_w,.009), right_h, .05)

    # Curling streaks and escaping wisps keep the tip from reading as a cone.
    curl_x = drift + .13*np.sin(10*y-t+1.0) - .11*smooth(.53,.9,y)
    curl = ribbon(curl_x, .095*(1-y)**.7+.006, .86+.07*np.sin(t+2), .04)
    curl *= smooth(.30,.55,y)
    wisp_x = .36 + .095*np.sin(8*y+t+1.8) + .08*smooth(.6,.95,y)
    wisp = ribbon(wisp_x, .038, .89+.04*np.sin(t+2.5), .032)
    wisp *= smooth(.45,.68,y)*.55

    # Fine turbulent variation cuts channels through the broad silhouettes.
    turbulence = (np.sin(38*y + 14*x - 3*t) * .5 +
                  np.sin(67*y - 24*x + 5*t) * .28 +
                  np.sin(106*y + 37*x - 7*t) * .15)
    alpha = np.maximum.reduce((body*.86, left*.84, right*.82, curl*.76, wisp))
    alpha *= np.clip(.88 + .22*turbulence, .55, 1.0)
    alpha *= 1 - smooth(.90,1.0,y)*.8
    alpha = np.clip(alpha, 0, 1)

    core_center = drift*.55 + .035*np.sin(12*y-2*t)
    core_width = .12*(1 - np.clip(y/.82,0,1))**.8 + .012
    core = np.exp(-((x-core_center)/core_width)**2)
    core *= (1-smooth(.55,.83,y))*smooth(.02,.14,y)
    hot = np.clip(.58*core + .40*(1-y) + .18*left + .12*right, 0, 1)
    # Linear-looking authored sRGB palette, designed for alpha blending.
    red = np.clip(215 + 40*hot + 18*(1-y),0,255)
    green = np.clip(54 + 167*hot + 31*(1-y),0,255)
    blue = np.clip(13 + 122*core + 22*hot,0,255)
    rgba = np.stack((red,green,blue,alpha*255),axis=-1)
    rgba[alpha < .004,:3] = 0
    return np.asarray(np.rint(rgba),dtype=np.uint8)


def chunk(tag, payload):
    return (struct.pack(">I",len(payload)) + tag + payload +
            struct.pack(">I",zlib.crc32(tag+payload)&0xffffffff))


def save_png(path, image):
    h,w,_ = image.shape
    scan = b"".join(b"\x00" + image[row].tobytes() for row in range(h))
    data = b"\x89PNG\r\n\x1a\n"
    data += chunk(b"IHDR",struct.pack(">IIBBBBB",w,h,8,6,0,0,0))
    data += chunk(b"IDAT",zlib.compress(scan,6))
    data += chunk(b"IEND",b"")
    path.write_bytes(data)


atlas = np.zeros((TILE*8,TILE*8,4),dtype=np.uint8)
for frame in range(COUNT):
    col = frame % 8
    row_from_top = frame // 8
    top = row_from_top*TILE
    atlas[top:top+TILE,col*TILE:(col+1)*TILE] = flame_frame(frame)
save_png(ATLAS,atlas)

# Preserve the baked result and a node-based preview in an editable .blend.
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
scene = bpy.context.scene
scene.render.engine = "BLENDER_EEVEE"
scene.render.film_transparent = True
scene.render.resolution_x = TILE
scene.render.resolution_y = TILE
scene.render.resolution_percentage = 100
image = bpy.data.images.load(str(ATLAS),check_existing=False)
image.name = "Original procedural fire | 8x8 baked RGBA"
image.pack()
material = bpy.data.materials.new("Fire atlas preview - alpha emissive")
material.use_nodes = True
nodes = material.node_tree.nodes
nodes.clear()
tex = nodes.new("ShaderNodeTexImage")
tex.image = image
emit = nodes.new("ShaderNodeEmission")
transparent = nodes.new("ShaderNodeBsdfTransparent")
mix = nodes.new("ShaderNodeMixShader")
out = nodes.new("ShaderNodeOutputMaterial")
links = material.node_tree.links
links.new(tex.outputs["Color"],emit.inputs["Color"])
links.new(tex.outputs["Alpha"],mix.inputs[0])
links.new(transparent.outputs[0],mix.inputs[1])
links.new(emit.outputs[0],mix.inputs[2])
links.new(mix.outputs[0],out.inputs[0])
bpy.ops.mesh.primitive_plane_add(size=2)
plane = bpy.context.object
plane.name = "Fire flipbook preview (atlas visible in Material Preview)"
plane.data.materials.append(material)
script = bpy.data.texts.load(str(Path(__file__).resolve()),internal=True)
script.name = "build_fire_atlas.py - editable source"
bpy.ops.wm.save_as_mainfile(filepath=str(BLEND),compress=True)
print(f"FIRE ATLAS {ATLAS} ({ATLAS.stat().st_size} bytes); source {BLEND}")

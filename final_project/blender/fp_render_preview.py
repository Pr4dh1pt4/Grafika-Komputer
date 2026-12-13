"""Render preview FP_Props.blend dengan tekstur buatan kelompok (Cycles CPU).

    blender -b FP_Props.blend --python fp_render_preview.py -- <folder_tekstur> <output.png> [lod_row]
"""
import math
import os
import sys

import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
TEX = argv[0]
OUT = argv[1]
MODE = argv[2] if len(argv) > 2 else "hero"


def img(name, non_color=False):
    im = bpy.data.images.load(os.path.join(TEX, name), check_existing=True)
    if non_color:
        im.colorspace_settings.name = "Non-Color"
    return im


def setup_material(m, base=None, normal=None, ms=None, emission=None, emis_strength=0.0, emis_color=(1, 1, 1, 1),
                   metallic=0.0, rough=0.5, base_color=(0.5, 0.5, 0.5, 1)):
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(bsdf.outputs[0], out.inputs[0])
    bsdf.inputs["Base Color"].default_value = base_color
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = rough
    if base:
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = img(base)
        nt.links.new(t.outputs["Color"], bsdf.inputs["Base Color"])
    if ms:
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = img(ms, True)
        sep = nt.nodes.new("ShaderNodeSeparateColor")
        nt.links.new(t.outputs["Color"], sep.inputs[0])
        nt.links.new(sep.outputs[0], bsdf.inputs["Metallic"])
        inv = nt.nodes.new("ShaderNodeMath"); inv.operation = "SUBTRACT"; inv.inputs[0].default_value = 1.0
        nt.links.new(t.outputs["Alpha"], inv.inputs[1])
        nt.links.new(inv.outputs[0], bsdf.inputs["Roughness"])
    if normal:
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = img(normal, True)
        nm = nt.nodes.new("ShaderNodeNormalMap")
        nt.links.new(t.outputs["Color"], nm.inputs["Color"])
        nt.links.new(nm.outputs[0], bsdf.inputs["Normal"])
    key = "Emission Color" if "Emission Color" in bsdf.inputs else "Emission"
    if emission:
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = img(emission)
        mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = "RGBA"; mix.blend_type = "MULTIPLY"
        mix.inputs["Factor"].default_value = 1.0
        nt.links.new(t.outputs["Color"], mix.inputs[6])
        mix.inputs[7].default_value = emis_color
        nt.links.new(mix.outputs[2], bsdf.inputs[key])
    elif emis_strength > 0:
        bsdf.inputs[key].default_value = emis_color
    bsdf.inputs["Emission Strength"].default_value = emis_strength


mats = bpy.data.materials
setup_material(mats["FP_PanelMetal"], "T_FP_PanelMetal_BaseColor.png", "T_FP_PanelMetal_Normal.png", "T_FP_PanelMetal_MS.png")
setup_material(mats["FP_HazardPaint"], "T_FP_HazardPaint_BaseColor.png", "T_FP_HazardPaint_Normal.png", "T_FP_HazardPaint_MS.png")
setup_material(mats["FP_MetalDark"], metallic=0.9, rough=0.4, base_color=(0.05, 0.05, 0.06, 1))
setup_material(mats["FP_Energy"], base_color=(0.02, 0.05, 0.06, 1), emis_strength=6, emis_color=(0.15, 0.85, 1.0, 1))
setup_material(mats["FP_Screen"], base_color=(0.0, 0.0, 0.0, 1), emission="T_FP_ScreenAtlas.png", emis_strength=3, emis_color=(0.4, 0.85, 1.0, 1))
setup_material(mats["FP_Button"], base_color=(0.3, 0.02, 0.02, 1), emis_strength=4, emis_color=(1.0, 0.12, 0.08, 1))
setup_material(mats["FP_Rubber"], base_color=(0.015, 0.015, 0.015, 1), rough=0.8)

scene = bpy.context.scene
for o in scene.objects:
    if o.type == "MESH" and not o.name.endswith("LOD0") and o.name != "ActivateButton" and MODE == "hero":
        o.hide_render = True
# lantai
bpy.ops.mesh.primitive_plane_add(size=12, location=(0, 1, 0))
floor = bpy.context.active_object
fm = bpy.data.materials.new("Floor"); floor.data.materials.append(fm)
setup_material(fm, base_color=(0.18, 0.18, 0.19, 1), rough=0.7)
# cahaya
bpy.ops.object.light_add(type="AREA", location=(1.5, -3.0, 4.0))
key = bpy.context.active_object; key.data.energy = 900; key.data.size = 3
key.rotation_euler = (math.radians(40), 0, math.radians(20))
bpy.ops.object.light_add(type="AREA", location=(-3.0, 2.0, 3.0))
fill = bpy.context.active_object; fill.data.energy = 250; fill.data.size = 4
fill.rotation_euler = (math.radians(50), 0, math.radians(-120))
world = bpy.data.worlds.new("W"); scene.world = world
world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.03, 0.035, 0.045, 1)
# kamera
bpy.ops.object.camera_add()
cam = bpy.context.active_object
scene.camera = cam
target = Vector((-0.35, 0.6, 0.9)) if MODE == "hero" else Vector((-0.35, 1.2, 0.9))
cam.location = Vector((1.9, -3.6, 1.9)) if MODE == "hero" else Vector((4.0, -4.6, 3.2))
cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
cam.data.lens = 35
scene.render.engine = "CYCLES"
scene.cycles.device = "CPU"
scene.cycles.samples = 48
scene.cycles.use_denoising = False
scene.render.resolution_x, scene.render.resolution_y = 1280, 720
scene.render.filepath = OUT
scene.view_settings.view_transform = "AgX" if "AgX" in [v for v in ("AgX",)] else "Filmic"
bpy.ops.render.render(write_still=True)
print("rendered", OUT)

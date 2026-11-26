# -*- coding: utf-8 -*-
# SM_InstructionPlate_01 - stamped tin instruction plate, 0.30 x 0.01 x 0.22 m
# Origin at the centre of the base (0,0,0), front faces -Y.
import bpy, bmesh, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_InstructionPlate_01"

for obj in list(bpy.data.objects):
    bpy.data.objects.remove(obj, do_unlink=True)
for block in (bpy.data.meshes, bpy.data.materials, bpy.data.cameras, bpy.data.lights, bpy.data.images):
    for item in list(block):
        block.remove(item)

ctx = bpy.context


def mat_pbr(name, rgb, metallic, rough):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bs = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bs.inputs["Base Color"].default_value = (rgb[0], rgb[1], rgb[2], 1.0)
    bs.inputs["Metallic"].default_value = metallic
    bs.inputs["Roughness"].default_value = rough
    mat.diffuse_color = (rgb[0], rgb[1], rgb[2], 1.0)
    mat.roughness = rough
    return mat


M_TIN = mat_pbr("Mat_PaintedTin", (0.78, 0.75, 0.66), 0.60, 0.45)
M_PAPER = mat_pbr("Mat_Paper", (0.82, 0.78, 0.65), 0.0, 0.85)


def box(name, center, size, mat):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
    ob = ctx.object
    ob.name = name
    ob.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    ob.data.materials.append(mat)
    return ob


def join(name, objs):
    objs = [o for o in objs if o is not None]
    bpy.ops.object.select_all(action="DESELECT")
    for ob in objs:
        ob.select_set(True)
    ctx.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    ob = ctx.view_layer.objects.active
    ob.name = name
    ob.data.name = name + "_mesh"
    return ob


def finalize(ob):
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    ctx.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.01)
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.ops.object.shade_auto_smooth(angle=math.radians(35))


# Tin body.
plate = box("plate", (0.0, 0.0, 0.11), (0.30, 0.008, 0.22), M_TIN)
mod = plate.modifiers.new("edge", "BEVEL")
mod.width = 0.002
mod.segments = 2
bpy.ops.object.modifier_apply(modifier=mod.name)

parts = [plate]
# Paper face, slightly proud of the tin.
parts.append(box("paper_face", (0.0, -0.0045, 0.11), (0.270, 0.001, 0.190), M_PAPER))
# Four screw heads.
for sx in (-0.135, 0.135):
    for sz in (0.020, 0.200):
        parts.append(box(
            f"screw_{sx}_{sz}", (sx, -0.0050, sz), (0.008, 0.001, 0.008), M_TIN
        ))

plate = join(ASSET, parts)
bpy.context.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
plate.name = ASSET
plate.data.name = ASSET + "_mesh"

dedupe_preserving_materials(plate)
assert_material_slots(plate, {"Mat_PaintedTin", "Mat_Paper"})
finalize(plate)

xs = [v.co.x for v in plate.data.vertices]
ys = [v.co.y for v in plate.data.vertices]
zs = [v.co.z for v in plate.data.vertices]
print("BBOX", max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs), "minZ", min(zs))

try:
    bpy.ops.file.pack_all()
except Exception as e:
    print("pack_all failed:", e)

os.makedirs("blender", exist_ok=True)
os.makedirs("Models/fbx", exist_ok=True)
os.makedirs("Models/glb", exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(f"blender/{ASSET}.blend"))
bpy.ops.export_scene.fbx(
    filepath=os.path.abspath(f"Models/fbx/{ASSET}.fbx"),
    use_selection=False,
    apply_scale_options="FBX_SCALE_UNITS",
    axis_forward="-Z",
    axis_up="Y",
    path_mode="COPY",
    embed_textures=True,
)
bpy.ops.export_scene.gltf(
    filepath=os.path.abspath(f"Models/glb/{ASSET}.glb"),
    export_format="GLB",
    use_selection=False,
    export_apply=True,
)
print("MATERIALS", ", ".join(m.name for m in bpy.data.materials))
print("BUILD OK", ASSET)

# -*- coding: utf-8 -*-
# SM_FenceSegment_01 - rail fence segment, 2.50 x 0.12 x 1.20 m
# Origin at the centre of the base (0,0,0), the fence runs along X.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_FenceSegment_01"
HALF = 1.25
POST_R = 0.06
POST_H = 1.20
RAILS = (0.42, 0.76, 1.08)

for obj in list(bpy.data.objects):
    bpy.data.objects.remove(obj, do_unlink=True)
for block in (bpy.data.meshes, bpy.data.materials, bpy.data.cameras, bpy.data.lights, bpy.data.images):
    for item in list(block):
        block.remove(item)

ctx = bpy.context


def mat_pbr(name, rgb, metallic, rough):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    bs = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    bs.inputs["Base Color"].default_value = (rgb[0], rgb[1], rgb[2], 1.0)
    bs.inputs["Metallic"].default_value = metallic
    bs.inputs["Roughness"].default_value = rough
    mat.diffuse_color = (rgb[0], rgb[1], rgb[2], 1.0)
    mat.roughness = rough
    return mat


M_WOOD = mat_pbr("Mat_WeatheredWood", (0.42, 0.34, 0.24), 0.0, 0.85)
M_NAIL = mat_pbr("Mat_RustyNail", (0.32, 0.22, 0.15), 0.75, 0.75)
M_SNOW = mat_pbr("Mat_Snow", (0.93, 0.95, 0.97), 0.0, 0.65)


def select_only(ob):
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    ctx.view_layer.objects.active = ob


def cyl(name, center, radius, depth, mat, verts=12, axis="Z"):
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=verts, radius=radius, depth=depth, location=center)
    ob = ctx.object
    ob.name = name
    if axis == "Y":
        ob.rotation_euler = (math.radians(90), 0.0, 0.0)
    elif axis == "X":
        ob.rotation_euler = (0.0, math.radians(90), 0.0)
    select_only(ob)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.materials.append(mat)
    return ob


def sphere(name, center, scale, mat):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=8, radius=1.0, location=center)
    ob = ctx.object
    ob.name = name
    ob.scale = scale
    select_only(ob)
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


parts = []
for sx in (-1, 1):
    parts.append(cyl("post_%d" % sx, (sx * (HALF - POST_R), 0.0, POST_H * 0.5),
                     POST_R, POST_H, M_WOOD, 12))
    parts.append(sphere("cap_%d" % sx, (sx * (HALF - POST_R), 0.0, POST_H + 0.012),
                        (POST_R + 0.012, POST_R + 0.012, 0.030), M_SNOW))

for z in RAILS:
    parts.append(cyl("rail_%.2f" % z, (0.0, 0.0, z), 0.025, 2.34, M_WOOD, 10, axis="X"))

for sx in (-1, 1):
    for z in RAILS:
        parts.append(cyl("nail_%.2f_%d" % (z, sx),
                         (sx * (HALF - 2 * POST_R - 0.01), 0.0, z),
                         0.008, 0.03, M_NAIL, 8, axis="X"))

root = join(ASSET, parts)
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
root.name = ASSET
root.data.name = ASSET + "_mesh"

dedupe_preserving_materials(root)
assert_material_slots(root, {"Mat_WeatheredWood", "Mat_RustyNail", "Mat_Snow"})

select_only(root)
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.mesh.normals_make_consistent(inside=False)
bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.01)
bpy.ops.object.mode_set(mode="OBJECT")
bpy.ops.object.shade_auto_smooth(angle=math.radians(40))

xs = [v.co.x for v in root.data.vertices]
ys = [v.co.y for v in root.data.vertices]
zs = [v.co.z for v in root.data.vertices]
print("BBOX %.3f x %.3f x %.3f  minZ %.3f" % (
    max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs), min(zs)))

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
print("BUILD OK", ASSET)

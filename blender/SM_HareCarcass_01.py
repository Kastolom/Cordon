# -*- coding: utf-8 -*-
# SM_HareCarcass_01 - frozen hare carcass lying on the snow.
# 0.35 x 0.18 x 0.15 m, origin at the centre of the base (0,0,0). Head faces -Y.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_HareCarcass_01"

for obj in list(bpy.data.objects):
    bpy.data.objects.remove(obj, do_unlink=True)
for block in (
    bpy.data.meshes,
    bpy.data.materials,
    bpy.data.cameras,
    bpy.data.lights,
    bpy.data.images,
    bpy.data.curves,
):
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


M_FUR = mat_pbr("Mat_Fur", (0.34, 0.28, 0.20), 0.0, 0.90)
M_SKIN = mat_pbr("Mat_Skin", (0.42, 0.26, 0.20), 0.0, 0.80)
M_SNOW = mat_pbr("Mat_Snow", (0.90, 0.93, 0.96), 0.0, 0.55)

parts = []


def box(name, center, size, mat, bevel=0.0, rotation=(0.0, 0.0, 0.0)):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
    ob = ctx.object
    ob.name = name
    ob.dimensions = size
    if rotation != (0.0, 0.0, 0.0):
        ob.rotation_euler = rotation
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    if bevel > 0.0:
        bpy.ops.object.modifier_add(type="BEVEL")
        mod = ob.modifiers[-1]
        mod.width = bevel
        mod.segments = 1
        bpy.ops.object.modifier_apply(modifier=mod.name)
    ob.data.materials.append(mat)
    parts.append(ob)
    return ob


def ball(name, center, scale, mat, segments=12, rings=8):
    bpy.ops.mesh.primitive_uv_sphere_add(
        segments=segments, ring_count=rings, radius=1.0, location=center)
    ob = ctx.object
    ob.name = name
    ob.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    ob.data.materials.append(mat)
    parts.append(ob)
    return ob


# Body, neck, head, muzzle and tail.
ball("body", (0.0, 0.025, 0.075), (0.120, 0.160, 0.072), M_FUR)
ball("neck", (0.0, -0.095, 0.085), (0.080, 0.060, 0.058), M_FUR)
ball("head", (0.0, -0.160, 0.100), (0.052, 0.062, 0.050), M_FUR)
ball("muzzle", (0.0, -0.205, 0.085), (0.028, 0.035, 0.026), M_SKIN)
ball("tail", (0.0, 0.190, 0.080), (0.028, 0.026, 0.026), M_FUR)

# Ears laid back over the shoulders.
for side, sx in (("l", -1.0), ("r", 1.0)):
    box("ear_%s" % side,
        (sx * 0.022, -0.120, 0.148),
        (0.018, 0.100, 0.014), M_FUR,
        bevel=0.003, rotation=(math.radians(-32.0), 0.0, 0.0))

# Haunches and tucked front legs.
for side, sx in (("l", -1.0), ("r", 1.0)):
    ball("haunch_%s" % side, (sx * 0.080, 0.085, 0.055), (0.038, 0.075, 0.052), M_FUR)
    box("front_%s" % side,
        (sx * 0.045, -0.105, 0.028),
        (0.024, 0.060, 0.030), M_FUR, bevel=0.006)

# Snow dusting on the back.
ball("snow_back", (0.0, 0.020, 0.142), (0.070, 0.095, 0.012), M_SNOW, segments=10, rings=6)

bpy.ops.object.select_all(action="DESELECT")
for ob in parts:
    ob.select_set(True)
ctx.view_layer.objects.active = parts[0]
bpy.ops.object.join()
obj = ctx.view_layer.objects.active
obj.name = ASSET
obj.data.name = ASSET + "_mesh"

ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")

dedupe_preserving_materials(obj)
assert_material_slots(obj, {"Mat_Fur", "Mat_Skin", "Mat_Snow"})


def finalize(ob):
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    ctx.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.mesh.quads_convert_to_tris(quad_method="BEAUTY", ngon_method="BEAUTY")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.01)
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.ops.object.shade_auto_smooth(angle=math.radians(40))


def fit_bbox(ob, size_x, size_y, size_z):
    xs = [v.co.x for v in ob.data.vertices]
    ys = [v.co.y for v in ob.data.vertices]
    zs = [v.co.z for v in ob.data.vertices]
    cx = (min(xs) + max(xs)) * 0.5
    cy = (min(ys) + max(ys)) * 0.5
    scale = (
        size_x / max(max(xs) - min(xs), 1e-6),
        size_y / max(max(ys) - min(ys), 1e-6),
        size_z / max(max(zs) - min(zs), 1e-6),
    )
    z_min = min(zs)
    for v in ob.data.vertices:
        v.co.x = (v.co.x - cx) * scale[0]
        v.co.y = (v.co.y - cy) * scale[1]
        v.co.z = (v.co.z - z_min) * scale[2]


finalize(obj)
fit_bbox(obj, 0.35, 0.18, 0.15)
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
obj.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

xs = [v.co.x for v in obj.data.vertices]
ys = [v.co.y for v in obj.data.vertices]
zs = [v.co.z for v in obj.data.vertices]
print(
    "BBOX %.4f %.4f %.4f  minZ %.4f  tris %d"
    % (
        max(xs) - min(xs),
        max(ys) - min(ys),
        max(zs) - min(zs),
        min(zs),
        len(obj.data.polygons),
    )
)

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

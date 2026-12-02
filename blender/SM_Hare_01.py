# -*- coding: utf-8 -*-
# SM_Hare_01 - live hare, single static mesh (hierarchy from FBX breaks on
# axis conversion, so the whole animal is one mesh and hops as a body).
# 0.30 x 0.52 x 0.36 m, origin at the centre of the base (0,0,0). Head faces -Y.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_Hare_01"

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
M_COAL = mat_pbr("Mat_Coal", (0.02, 0.02, 0.02), 0.0, 0.55)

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
        mod.segments = 2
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


# --- body, head, face -------------------------------------------------------
ball("body", (0.0, 0.020, 0.140), (0.078, 0.145, 0.068), M_FUR)
ball("chest", (0.0, -0.095, 0.150), (0.062, 0.058, 0.056), M_FUR)
ball("neck", (0.0, -0.150, 0.192), (0.048, 0.048, 0.048), M_FUR)
ball("haunch_l", (-0.060, 0.090, 0.120), (0.036, 0.064, 0.052), M_FUR)
ball("haunch_r", (0.060, 0.090, 0.120), (0.036, 0.064, 0.052), M_FUR)
ball("head", (0.0, -0.200, 0.215), (0.048, 0.056, 0.044), M_FUR)
ball("muzzle", (0.0, -0.252, 0.198), (0.029, 0.030, 0.023), M_SKIN)
ball("nose", (0.0, -0.278, 0.205), (0.010, 0.008, 0.008), M_COAL)
ball("eye_l", (-0.035, -0.235, 0.233), (0.010, 0.010, 0.010), M_COAL)
ball("eye_r", (0.035, -0.235, 0.233), (0.010, 0.010, 0.010), M_COAL)

# Ears standing up and slightly back.
for side, sx in (("l", -1.0), ("r", 1.0)):
    box("ear_%s" % side, (sx * 0.028, -0.190, 0.300), (0.020, 0.034, 0.110),
        M_FUR, bevel=0.005, rotation=(math.radians(-10.0), 0.0, 0.0))

# Front legs with small paws.
for side, sx in (("l", -1.0), ("r", 1.0)):
    box("front_%s" % side, (sx * 0.045, -0.115, 0.065), (0.020, 0.026, 0.120),
        M_FUR, bevel=0.003)
    box("front_paw_%s" % side, (sx * 0.045, -0.130, 0.011), (0.024, 0.050, 0.018),
        M_FUR, bevel=0.004)

# Hind legs with longer feet.
for side, sx in (("l", -1.0), ("r", 1.0)):
    box("hind_%s" % side, (sx * 0.068, 0.082, 0.075), (0.028, 0.036, 0.135),
        M_FUR, bevel=0.003, rotation=(math.radians(10.0), 0.0, 0.0))
    box("hind_paw_%s" % side, (sx * 0.068, 0.028, 0.011), (0.032, 0.080, 0.020),
        M_FUR, bevel=0.004)

# Tail.
ball("tail", (0.0, 0.185, 0.125), (0.034, 0.032, 0.032), M_FUR)

bpy.ops.object.select_all(action="DESELECT")
for ob in parts:
    ob.select_set(True)
ctx.view_layer.objects.active = parts[0]
bpy.ops.object.join()
hare = ctx.view_layer.objects.active
hare.name = ASSET
hare.data.name = ASSET + "_mesh"

ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
dedupe_preserving_materials(hare)
assert_material_slots(hare, {"Mat_Fur", "Mat_Skin", "Mat_Coal"})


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
    try:
        bpy.ops.object.shade_auto_smooth(angle=math.radians(42))
    except Exception as e:
        print("auto smooth failed:", e)


finalize(hare)

xs = [v.co.x for v in hare.data.vertices]
ys = [v.co.y for v in hare.data.vertices]
zs = [v.co.z for v in hare.data.vertices]
print(
    "BBOX %.4f %.4f %.4f  minZ %.4f  tris %d"
    % (
        max(xs) - min(xs),
        max(ys) - min(ys),
        max(zs) - min(zs),
        min(zs),
        len(hare.data.polygons),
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

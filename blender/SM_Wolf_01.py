# -*- coding: utf-8 -*-
# SM_Wolf_01 - lean grey timber wolf.
# 1.15 x 0.29 x 0.78 m. Origin at the paws (0,0,0), muzzle points -Y.
# One mesh: the legs and tail are rigid, the body sells the gait and the lunge.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_Wolf_01"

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


def mat_pbr(name, rgb, metallic, rough, emission=None, strength=0.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    bs = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    bs.inputs["Base Color"].default_value = (rgb[0], rgb[1], rgb[2], 1.0)
    bs.inputs["Metallic"].default_value = metallic
    bs.inputs["Roughness"].default_value = rough
    if emission is not None:
        for key in ("Emission Color", "Emission"):
            if key in bs.inputs:
                bs.inputs[key].default_value = (emission[0], emission[1], emission[2], 1.0)
                break
        if "Emission Strength" in bs.inputs:
            bs.inputs["Emission Strength"].default_value = strength
    mat.diffuse_color = (rgb[0], rgb[1], rgb[2], 1.0)
    mat.roughness = rough
    return mat


M_FUR = mat_pbr("Mat_WolfFur", (0.420, 0.420, 0.430), 0.0, 0.82)
M_FUR_LIGHT = mat_pbr("Mat_WolfFurLight", (0.620, 0.600, 0.550), 0.0, 0.84)
M_COAL = mat_pbr("Mat_Coal", (0.018, 0.018, 0.020), 0.0, 0.55)
M_SKIN = mat_pbr("Mat_Skin", (0.34, 0.17, 0.14), 0.0, 0.70)
M_EYE = mat_pbr("Mat_WolfEye", (0.95, 0.62, 0.16), 0.0, 0.25,
                emission=(1.0, 0.55, 0.12), strength=1.5)

parts = []


def box(name, center, size, mat, bevel=0.0, rot=(0.0, 0.0, 0.0)):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center, rotation=rot)
    ob = ctx.object
    ob.name = name
    ob.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0.0:
        bpy.ops.object.modifier_add(type="BEVEL")
        mod = ob.modifiers[-1]
        mod.width = bevel
        mod.segments = 2
        bpy.ops.object.modifier_apply(modifier=mod.name)
    if any(abs(a) > 1e-6 for a in rot):
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    ob.data.materials.append(mat)
    parts.append(ob)
    return ob


def taper_y(ob, front_x, front_z, back_x, back_z):
    ys = [v.co.y for v in ob.data.vertices]
    lo, hi = min(ys), max(ys)
    for v in ob.data.vertices:
        t = (v.co.y - lo) / max(hi - lo, 1e-6)
        v.co.x *= front_x + (back_x - front_x) * t
        v.co.z *= front_z + (back_z - front_z) * t


def taper_z(ob, bottom_x, top_x):
    zs = [v.co.z for v in ob.data.vertices]
    lo, hi = min(zs), max(zs)
    for v in ob.data.vertices:
        t = (v.co.z - lo) / max(hi - lo, 1e-6)
        v.co.x *= bottom_x + (top_x - bottom_x) * t


def sphere(name, center, radius, mat):
    bpy.ops.mesh.primitive_uv_sphere_add(
        segments=12, ring_count=8, radius=radius, location=center)
    ob = ctx.object
    ob.name = name
    ob.data.materials.append(mat)
    parts.append(ob)
    return ob


# ---------------------------------------------------------------- torso
torso = box("torso", (0.0, 0.020, 0.455), (0.205, 0.620, 0.235), M_FUR, 0.040)
taper_y(torso, 0.95, 1.00, 0.72, 0.82)

chest = box("chest", (0.0, -0.235, 0.455), (0.245, 0.240, 0.290), M_FUR, 0.045)
taper_y(chest, 0.86, 0.90, 1.00, 1.00)

rup = box("ruff", (0.0, -0.345, 0.565), (0.265, 0.150, 0.220), M_FUR, 0.050)
taper_y(rup, 0.85, 0.85, 1.00, 1.00)

neck = box("neck", (0.0, -0.345, 0.565), (0.170, 0.170, 0.190), M_FUR, 0.035,
           (18.0, 0.0, 0.0))

# Pale throat and chest blaze: a wolf reads by contrast, not only silhouette.
box("chest_blaze", (0.0, -0.353, 0.400), (0.145, 0.055, 0.180), M_FUR_LIGHT, 0.018)
box("throat_blaze", (0.0, -0.405, 0.545), (0.105, 0.055, 0.110), M_FUR_LIGHT, 0.014)

# ---------------------------------------------------------------- head
head = box("head", (0.0, -0.450, 0.645), (0.195, 0.220, 0.180), M_FUR, 0.035)
taper_y(head, 0.82, 0.82, 1.00, 1.00)

muzzle = box("muzzle", (0.0, -0.575, 0.600), (0.085, 0.230, 0.090), M_FUR_LIGHT, 0.020)
taper_y(muzzle, 0.62, 0.62, 1.00, 1.00)

jaw = box("jaw", (0.0, -0.570, 0.555), (0.075, 0.180, 0.032), M_SKIN, 0.010)
taper_y(jaw, 0.70, 0.70, 1.00, 1.00)

nose = sphere("nose", (0.0, -0.690, 0.610), 0.019, M_COAL)
for side in (-1, 1):
    eye = sphere("eye_%d" % side, (side * 0.050, -0.552, 0.675), 0.010, M_EYE)
    ear = box("ear_%d" % side, (side * 0.062, -0.425, 0.755),
              (0.066, 0.055, 0.170), M_FUR, 0.010,
              (-8.0, 0.0, side * 12.0))
    taper_z(ear, 1.0, 0.14)
    # Pale inner ear.
    inner = box("inner_ear_%d" % side, (side * 0.062, -0.432, 0.755),
                (0.030, 0.012, 0.105), M_SKIN, 0.004,
                (-8.0, 0.0, side * 12.0))
    taper_z(inner, 0.9, 0.14)
    # Cheek fur tufts.
    box("cheek_%d" % side, (side * 0.095, -0.505, 0.600),
        (0.065, 0.090, 0.075), M_FUR, 0.012, (0.0, side * 18.0, side * 8.0))

# ---------------------------------------------------------------- legs
for side in (-1, 1):
    # Front leg: shoulder, forearm, paw with claws.
    box("front_upper_%d" % side, (side * 0.090, -0.205, 0.330),
        (0.070, 0.100, 0.270), M_FUR, 0.020, (-8.0, 0.0, 0.0))
    box("front_lower_%d" % side, (side * 0.090, -0.235, 0.140),
        (0.055, 0.070, 0.240), M_FUR, 0.015, (4.0, 0.0, 0.0))
    box("front_paw_%d" % side, (side * 0.090, -0.270, 0.028),
        (0.080, 0.130, 0.056), M_FUR, 0.015)
    box("front_claws_%d" % side, (side * 0.090, -0.330, 0.016),
        (0.068, 0.025, 0.016), M_COAL, 0.006)

    # Hind leg: thigh, shin, paw.
    box("hind_upper_%d" % side, (side * 0.095, 0.245, 0.330),
        (0.095, 0.160, 0.270), M_FUR, 0.025, (12.0, 0.0, 0.0))
    box("hind_lower_%d" % side, (side * 0.095, 0.285, 0.140),
        (0.060, 0.080, 0.240), M_FUR, 0.015, (-5.0, 0.0, 0.0))
    box("hind_paw_%d" % side, (side * 0.095, 0.300, 0.028),
        (0.080, 0.135, 0.056), M_FUR, 0.015)
    box("hind_claws_%d" % side, (side * 0.095, 0.362, 0.016),
        (0.068, 0.025, 0.016), M_COAL, 0.006)

# ---------------------------------------------------------------- tail
tail1 = box("tail_1", (0.0, 0.355, 0.480), (0.115, 0.180, 0.140), M_FUR, 0.030,
            (-24.0, 0.0, 0.0))
taper_y(tail1, 1.0, 1.0, 0.80, 0.80)
tail2 = box("tail_2", (0.0, 0.455, 0.395), (0.100, 0.170, 0.120), M_FUR, 0.025,
            (-30.0, 0.0, 0.0))
taper_y(tail2, 1.0, 1.0, 0.65, 0.65)
tail3 = box("tail_3", (0.0, 0.535, 0.310), (0.080, 0.150, 0.090), M_FUR_LIGHT, 0.020,
            (-34.0, 0.0, 0.0))
taper_y(tail3, 1.0, 1.0, 0.40, 0.40)

# ---------------------------------------------------------------- finish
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
obj.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

# Keep the wolf exactly 1.15 m nose-to-tail, as in the asset registry.
ys = [v.co.y for v in obj.data.vertices]
length = max(ys) - min(ys)
scale_y = 1.15 / max(length, 1e-6)
for v in obj.data.vertices:
    v.co.y *= scale_y

bpy.ops.object.select_all(action="DESELECT")
obj.select_set(True)
ctx.view_layer.objects.active = obj
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.mesh.normals_make_consistent(inside=False)
bpy.ops.mesh.quads_convert_to_tris(quad_method="BEAUTY", ngon_method="BEAUTY")
bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.01)
bpy.ops.object.mode_set(mode="OBJECT")
bpy.ops.object.shade_auto_smooth(angle=math.radians(38))

# Rest the paws exactly on z = 0.
bpy.context.view_layer.update()
min_z = min((obj.matrix_world @ v.co).z for v in obj.data.vertices)
obj.location.z -= min_z
bpy.ops.object.select_all(action="DESELECT")
obj.select_set(True)
ctx.view_layer.objects.active = obj
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

dedupe_preserving_materials(obj)
assert_material_slots(obj, {
    "Mat_WolfFur", "Mat_WolfFurLight", "Mat_Coal", "Mat_Skin", "Mat_WolfEye"})

xs = [v.co.x for v in obj.data.vertices]
ys = [v.co.y for v in obj.data.vertices]
zs = [v.co.z for v in obj.data.vertices]
print(
    "BBOX %.3f %.3f %.3f  minY %.3f maxY %.3f minZ %.3f  tris %d"
    % (
        max(xs) - min(xs),
        max(ys) - min(ys),
        max(zs) - min(zs),
        min(ys),
        max(ys),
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

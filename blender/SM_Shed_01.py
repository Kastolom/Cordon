# -*- coding: utf-8 -*-
# SM_Shed_01 - board-sided workshop shed with a mono-pitch metal roof.
# 3.0 x 3.5 x 2.6 m, origin at the centre of the base (0,0,0). Door faces -Y.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_Shed_01"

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


M_WOOD = mat_pbr("Mat_RoughWood", (0.28, 0.22, 0.16), 0.0, 0.85)
M_METAL = mat_pbr("Mat_CorrugatedMetal", (0.35, 0.36, 0.36), 0.80, 0.55)
M_SNOW = mat_pbr("Mat_Snow", (0.90, 0.93, 0.96), 0.0, 0.55)

parts = []


def box(name, center, size, mat, rotation=(0.0, 0.0, 0.0), bevel=0.0):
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


# --- dimensions -------------------------------------------------------------
HALF_X = 1.50
HALF_Y = 1.75
FRONT_H = 2.10
BACK_H = 2.50
BOARD_H = 0.150
BOARD_T = 0.045
DOOR_HALF = 0.50
DOOR_TOP = 1.95
SLOPE = math.atan2(BACK_H - FRONT_H, HALF_Y * 2.0)

# --- floor ------------------------------------------------------------------
for i in range(8):
    x = -1.26 + i * 0.36
    box("floor_%d" % i, (x, 0.0, 0.020), (0.350, 3.360, 0.040), M_WOOD, bevel=0.002)

# --- front wall (door opening in the middle) --------------------------------
levels = []
z = BOARD_H * 0.5
while z < FRONT_H:
    levels.append(z)
    z += BOARD_H
for i, z in enumerate(levels):
    if z + BOARD_H * 0.5 < DOOR_TOP:
        box("front_l_%d" % i, ((-HALF_X - DOOR_HALF) * 0.5, -HALF_Y + BOARD_T * 0.5, z),
            (HALF_X - DOOR_HALF, BOARD_T, BOARD_H - 0.006), M_WOOD, bevel=0.002)
        box("front_r_%d" % i, ((HALF_X + DOOR_HALF) * 0.5, -HALF_Y + BOARD_T * 0.5, z),
            (HALF_X - DOOR_HALF, BOARD_T, BOARD_H - 0.006), M_WOOD, bevel=0.002)
    else:
        box("front_t_%d" % i, (0.0, -HALF_Y + BOARD_T * 0.5, z),
            (HALF_X * 2.0, BOARD_T, BOARD_H - 0.006), M_WOOD, bevel=0.002)

# Door jambs and lintel.
box("jamb_l", (-DOOR_HALF - 0.03, -HALF_Y + 0.075, DOOR_TOP * 0.5),
    (0.060, 0.150, DOOR_TOP), M_WOOD, bevel=0.003)
box("jamb_r", (DOOR_HALF + 0.03, -HALF_Y + 0.075, DOOR_TOP * 0.5),
    (0.060, 0.150, DOOR_TOP), M_WOOD, bevel=0.003)
box("lintel", (0.0, -HALF_Y + 0.075, DOOR_TOP + 0.03),
    (DOOR_HALF * 2.0 + 0.12, 0.150, 0.060), M_WOOD, bevel=0.003)
box("threshold", (0.0, -HALF_Y + 0.02, 0.030), (1.100, 0.180, 0.060), M_WOOD, bevel=0.004)

# --- back wall (vent slot high up) ------------------------------------------
z = BOARD_H * 0.5
i = 0
while z < BACK_H:
    if 1.58 <= z <= 1.86:
        box("back_l_%d" % i, ((-HALF_X - 0.40) * 0.5, HALF_Y - BOARD_T * 0.5, z),
            (HALF_X - 0.40, BOARD_T, BOARD_H - 0.006), M_WOOD, bevel=0.002)
        box("back_r_%d" % i, ((HALF_X + 0.40) * 0.5, HALF_Y - BOARD_T * 0.5, z),
            (HALF_X - 0.40, BOARD_T, BOARD_H - 0.006), M_WOOD, bevel=0.002)
    else:
        box("back_%d" % i, (0.0, HALF_Y - BOARD_T * 0.5, z),
            (HALF_X * 2.0, BOARD_T, BOARD_H - 0.006), M_WOOD, bevel=0.002)
    z += BOARD_H
    i += 1

# --- side walls: boards follow the roof slope -------------------------------
for side, sx in (("l", -1.0), ("r", 1.0)):
    y = -HALF_Y + 0.07
    i = 0
    while y < HALF_Y:
        height = FRONT_H + (y + HALF_Y) / (HALF_Y * 2.0) * (BACK_H - FRONT_H)
        box("side_%s_%d" % (side, i),
            (sx * (HALF_X - BOARD_T * 0.5), y, height * 0.5),
            (BOARD_T, 0.135, height - 0.006), M_WOOD, bevel=0.002)
        y += 0.140
        i += 1

# --- corner posts -----------------------------------------------------------
for sx in (-1.0, 1.0):
    box("post_front_%d" % (1 if sx > 0 else 0),
        (sx * (HALF_X - 0.02), -HALF_Y + 0.02, FRONT_H * 0.5),
        (0.110, 0.110, FRONT_H), M_WOOD, bevel=0.003)
    box("post_back_%d" % (1 if sx > 0 else 0),
        (sx * (HALF_X - 0.02), HALF_Y - 0.02, BACK_H * 0.5),
        (0.110, 0.110, BACK_H), M_WOOD, bevel=0.003)

# --- roof and snow ----------------------------------------------------------
box("roof", (0.0, 0.0, 2.360), (3.300, 3.900, 0.050), M_METAL,
    rotation=(SLOPE, 0.0, 0.0))
box("roof_snow", (0.0, 0.0, 2.410), (3.200, 3.800, 0.030), M_SNOW,
    rotation=(SLOPE, 0.0, 0.0))

# --- interior: shelves and a crate -----------------------------------------
for i, z in enumerate((1.05, 1.45)):
    box("shelf_%d" % i, (-1.28, 0.10, z), (0.300, 1.300, 0.030), M_WOOD, bevel=0.002)
box("crate", (1.05, 1.20, 0.190), (0.450, 0.450, 0.380), M_WOOD, bevel=0.004)
box("crate_lid", (1.05, 1.20, 0.390), (0.470, 0.470, 0.030), M_WOOD, bevel=0.003)

bpy.ops.object.select_all(action="DESELECT")
for ob in parts:
    ob.select_set(True)
ctx.view_layer.objects.active = parts[0]
bpy.ops.object.join()
shed = ctx.view_layer.objects.active
shed.name = ASSET
shed.data.name = ASSET + "_mesh"

ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")

dedupe_preserving_materials(shed)
assert_material_slots(shed, {"Mat_RoughWood", "Mat_CorrugatedMetal", "Mat_Snow"})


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
    bpy.ops.object.shade_auto_smooth(angle=math.radians(35))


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


finalize(shed)
fit_bbox(shed, 3.0, 3.5, 2.6)
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
shed.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

xs = [v.co.x for v in shed.data.vertices]
ys = [v.co.y for v in shed.data.vertices]
zs = [v.co.z for v in shed.data.vertices]
print(
    "BBOX %.4f %.4f %.4f  minZ %.4f  tris %d"
    % (
        max(xs) - min(xs),
        max(ys) - min(ys),
        max(zs) - min(zs),
        min(zs),
        len(shed.data.polygons),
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

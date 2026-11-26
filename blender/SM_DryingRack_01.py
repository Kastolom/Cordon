# -*- coding: utf-8 -*-
# SM_DryingRack_01 - wall-side drying rack for firewood and clothes, 1.20 x 0.35 x 1.10 m
# Origin at the centre of the base (0,0,0). Front faces -Y.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_DryingRack_01"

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


M_WOOD = mat_pbr("Mat_RoughWood", (0.45, 0.36, 0.24), 0.0, 0.85)
M_STEEL = mat_pbr("Mat_ForgedSteel", (0.23, 0.23, 0.24), 0.90, 0.45)


def box(name, center, size, mat, rot_y=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
    ob = ctx.object
    ob.name = name
    ob.dimensions = size
    if rot_y:
        ob.rotation_euler = (0.0, math.radians(rot_y), 0.0)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.materials.append(mat)
    return ob


def cyl(name, center, radius, depth, mat, axis="Z", verts=10):
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=verts, radius=radius, depth=depth, location=center
    )
    ob = ctx.object
    ob.name = name
    if axis == "Y":
        ob.rotation_euler = (math.radians(90), 0.0, 0.0)
    elif axis == "X":
        ob.rotation_euler = (0.0, math.radians(90), 0.0)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.materials.append(mat)
    return ob


def join(name, objs):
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
    bpy.ops.mesh.quads_convert_to_tris(quad_method="BEAUTY", ngon_method="BEAUTY")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.01)
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.ops.object.shade_auto_smooth(angle=math.radians(35))


parts = []

# --- Corner posts (0.04 x 0.04) -------------------------------------------
POST_X = 0.58
POST_Y = 0.155
for sx, side in ((-1, "left"), (1, "right")):
    for sy, where in ((-1, "front"), (1, "back")):
        parts.append(box(
            f"post_{side}_{where}",
            (sx * POST_X, sy * POST_Y, 0.55),
            (0.04, 0.04, 1.10),
            M_WOOD,
        ))

# --- Side rails under the shelves -----------------------------------------
SHELF_Z = (0.30, 0.60, 0.90)
for i, z in enumerate(SHELF_Z):
    for sy, where in ((-1, "front"), (1, "back")):
        parts.append(box(
            f"rail_{i}_{where}",
            (0.0, sy * 0.150, z - 0.025),
            (1.16, 0.035, 0.030),
            M_WOOD,
        ))

# --- Shelf slats -----------------------------------------------------------
for i, z in enumerate(SHELF_Z):
    for j in range(6):
        y = -0.135 + j * 0.054
        parts.append(box(
            f"slat_{i}_{j}",
            (0.0, y, z),
            (1.10, 0.042, 0.014),
            M_WOOD,
        ))

# --- Top bar with six hooks ------------------------------------------------
parts.append(box("top_bar", (0.0, -0.150, 1.075), (1.16, 0.035, 0.030), M_WOOD))
parts.append(box("top_bar_back", (0.0, 0.150, 1.075), (1.16, 0.035, 0.030), M_WOOD))

for j in range(6):
    x = -0.45 + j * 0.18
    parts.append(cyl("hook_shank_%d" % j, (x, -0.150, 1.030), 0.005, 0.060, M_STEEL, verts=8))
    parts.append(cyl("hook_grip_%d" % j, (x, -0.130, 1.000), 0.005, 0.045, M_STEEL, axis="Y", verts=8))
    parts.append(cyl("hook_tip_%d" % j, (x, -0.110, 1.008), 0.005, 0.020, M_STEEL, verts=8))

# --- Diagonal braces on both sides ----------------------------------------
for sx, side in ((-1, "left"), (1, "right")):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(sx * POST_X, 0.0, 0.45))
    brace = ctx.object
    brace.name = f"brace_{side}"
    brace.dimensions = (0.026, 0.026, 0.40)
    brace.rotation_euler = (math.radians(38), 0.0, 0.0)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    brace.data.materials.append(M_WOOD)
    parts.append(brace)

# --- Drip tray --------------------------------------------------------------
# Support bars carry the tray between the corner posts.
for sy, where in ((-1, "front"), (1, "back")):
    parts.append(box(f"tray_support_{where}", (0.0, sy * 0.150, 0.078), (1.160, 0.030, 0.020), M_WOOD))
parts.append(box("tray_floor", (0.0, 0.0, 0.095), (1.08, 0.30, 0.014), M_WOOD))
for sy, where in ((-1, "front"), (1, "back")):
    parts.append(box(f"tray_rim_{where}", (0.0, sy * 0.150, 0.110), (1.08, 0.014, 0.045), M_WOOD))
for sx, side in ((-1, "left"), (1, "right")):
    parts.append(box(f"tray_rim_{side}", (sx * 0.535, 0.0, 0.110), (0.014, 0.30, 0.045), M_WOOD))

# --- Wall-mount eyelets on the rear posts ---------------------------------
for sx, side in ((-1, "left"), (1, "right")):
    parts.append(box(
        f"eyelet_{side}",
        (sx * POST_X, POST_Y + 0.010, 0.94),
        (0.05, 0.020, 0.09),
        M_STEEL,
    ))
    parts.append(cyl(
        f"eyelet_bolt_{side}",
        (sx * POST_X, POST_Y + 0.020, 0.94),
        0.008, 0.020, M_STEEL, axis="Y", verts=8,
    ))

rack = join(ASSET, parts)
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
rack.name = ASSET
rack.data.name = ASSET + "_mesh"

dedupe_preserving_materials(rack)
assert_material_slots(rack, {"Mat_RoughWood", "Mat_ForgedSteel"})
finalize(rack)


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


fit_bbox(rack, 1.20, 0.35, 1.10)
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
rack.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

xs = [v.co.x for v in rack.data.vertices]
ys = [v.co.y for v in rack.data.vertices]
zs = [v.co.z for v in rack.data.vertices]
print(
    "BBOX %.4f %.4f %.4f  minZ %.4f  tris %d"
    % (
        max(xs) - min(xs),
        max(ys) - min(ys),
        max(zs) - min(zs),
        min(zs),
        len(rack.data.polygons),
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

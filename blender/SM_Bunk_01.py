# -*- coding: utf-8 -*-
# SM_Bunk_01 - plank bunk with a burlap straw mattress, pillow and folded blanket.
# 2.00 x 0.90 x 0.55 m. Origin at the centre of the base (0,0,0). Front faces -Y.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_Bunk_01"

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


M_WOOD = mat_pbr("Mat_AgedWood", (0.33, 0.25, 0.18), 0.0, 0.75)
M_BURLAP = mat_pbr("Mat_Burlap", (0.52, 0.44, 0.31), 0.0, 0.90)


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
    return ob


parts = []

# Frame: four legs, two long rails and two end rails.
LEG_Z = 0.26
for sx in (-1, 1):
    for sy in (-1, 1):
        parts.append(
            box(
                "leg_%d_%d" % (sx, sy),
                (sx * 0.90, sy * 0.385, LEG_Z * 0.5),
                (0.070, 0.070, LEG_Z),
                M_WOOD,
            )
        )

for sy in (-1, 1):
    parts.append(
        box("rail_long_%d" % sy, (0.0, sy * 0.420, 0.305), (1.940, 0.060, 0.090), M_WOOD)
    )
for sx in (-1, 1):
    parts.append(
        box("rail_end_%d" % sx, (sx * 0.940, 0.0, 0.305), (0.060, 0.840, 0.090), M_WOOD)
    )

# Corner braces from each leg up to the long rail.
for sx in (-1, 1):
    for sy in (-1, 1):
        parts.append(
            box(
                "brace_%d_%d" % (sx, sy),
                (sx * 0.795, sy * 0.418, 0.190),
                (0.230, 0.026, 0.034),
                M_WOOD,
                rotation=(0.0, sx * math.radians(52.0), 0.0),
            )
        )

# Deck: six planks laid across the frame.
for i in range(6):
    y = -0.35 + i * 0.140
    parts.append(box("deck_%d" % i, (0.0, y, 0.370), (1.860, 0.124, 0.030), M_WOOD))

# Low headboard at one end.
parts.append(box("headboard", (-0.960, 0.0, 0.430), (0.036, 0.800, 0.230), M_WOOD, bevel=0.004))

# Straw mattress in a burlap tick.
parts.append(
    box("mattress", (0.0, 0.0, 0.425), (1.840, 0.780, 0.100), M_BURLAP, bevel=0.022)
)

# Pillow at the head, folded blanket at the foot.
parts.append(
    box("pillow", (-0.600, 0.0, 0.505), (0.500, 0.380, 0.080), M_BURLAP, bevel=0.026)
)
parts.append(
    box("blanket", (0.560, 0.0, 0.500), (0.640, 0.760, 0.070), M_BURLAP, bevel=0.018)
)
parts.append(
    box("blanket_fold", (0.560, 0.0, 0.548), (0.540, 0.700, 0.024), M_BURLAP, bevel=0.010)
)

bpy.ops.object.select_all(action="DESELECT")
for ob in parts:
    ob.select_set(True)
ctx.view_layer.objects.active = parts[0]
bpy.ops.object.join()
bunk = ctx.view_layer.objects.active
bunk.name = ASSET
bunk.data.name = ASSET + "_mesh"

ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")

dedupe_preserving_materials(bunk)
assert_material_slots(bunk, {"Mat_AgedWood", "Mat_Burlap"})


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
    bpy.ops.object.shade_auto_smooth(angle=math.radians(38))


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


finalize(bunk)
fit_bbox(bunk, 2.00, 0.90, 0.55)
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
bunk.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

xs = [v.co.x for v in bunk.data.vertices]
ys = [v.co.y for v in bunk.data.vertices]
zs = [v.co.z for v in bunk.data.vertices]
print(
    "BBOX %.4f %.4f %.4f  minZ %.4f  tris %d"
    % (
        max(xs) - min(xs),
        max(ys) - min(ys),
        max(zs) - min(zs),
        min(zs),
        len(bunk.data.polygons),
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

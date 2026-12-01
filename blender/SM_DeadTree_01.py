# -*- coding: utf-8 -*-
# SM_DeadTree_01 - dead standing spruce with a broken top, 2.60 x 2.60 x 7.0 m.
# Origin at the centre of the base (0,0,0). Front faces -Y.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_DeadTree_01"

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


M_WOOD = mat_pbr("Mat_WeatheredWood", (0.30, 0.24, 0.18), 0.0, 0.80)
M_SNOW = mat_pbr("Mat_Snow", (0.90, 0.93, 0.96), 0.0, 0.65)

parts = []

# Trunk with a jagged broken top.
bpy.ops.mesh.primitive_cone_add(
    vertices=12,
    radius1=0.19,
    radius2=0.075,
    depth=6.30,
    location=(0.0, 0.0, 3.15),
)
trunk = ctx.object
trunk.name = "trunk"
top = [v for v in trunk.data.vertices if v.co.z > 3.10]
top.sort(key=lambda v: math.atan2(v.co.y, v.co.x))
for i, v in enumerate(top):
    v.co.z -= 0.10 + 0.22 * ((i * 5) % 3)
trunk.data.materials.append(M_WOOD)
parts.append(trunk)

# Root flare so the snag does not look like a pole stuck in the snow.
bpy.ops.mesh.primitive_cone_add(
    vertices=12,
    radius1=0.36,
    radius2=0.19,
    depth=0.55,
    location=(0.0, 0.0, 0.275),
)
flare = ctx.object
flare.name = "root_flare"
flare.data.materials.append(M_WOOD)
parts.append(flare)


def branch(name, z, yaw, length, tilt, radius):
    """Tapered bare branch, pivoting from the trunk surface."""
    bpy.ops.mesh.primitive_cone_add(
        vertices=8,
        radius1=radius,
        radius2=0.012,
        depth=length,
        location=(0.0, 0.0, 0.0),
    )
    ob = ctx.object
    ob.name = name
    for v in ob.data.vertices:
        v.co.z += length * 0.5
    ob.data.materials.append(M_WOOD)
    ob.rotation_euler = (0.0, math.radians(tilt), math.radians(yaw))
    ob.location = (0.0, 0.0, z)
    parts.append(ob)


# Main limbs lower down, a couple of short stubs higher up.
branch("branch_0", 1.15, 20.0, 1.70, 68.0, 0.095)
branch("branch_1", 1.95, 155.0, 1.60, 66.0, 0.090)
branch("branch_2", 2.70, 265.0, 1.45, 72.0, 0.080)
branch("branch_3", 3.40, 75.0, 1.30, 68.0, 0.070)
branch("branch_4", 4.05, 215.0, 1.10, 74.0, 0.060)
branch("branch_5", 4.65, 335.0, 0.95, 70.0, 0.050)
branch("branch_6", 5.20, 120.0, 0.78, 78.0, 0.042)
branch("branch_7", 5.70, 250.0, 0.60, 74.0, 0.034)
branch("branch_8", 6.10, 45.0, 0.45, 80.0, 0.026)

# Snow heaped around the base and a cap on the broken top.
bpy.ops.mesh.primitive_cone_add(
    vertices=14,
    radius1=0.62,
    radius2=0.30,
    depth=0.20,
    location=(0.0, 0.0, 0.10),
)
drift = ctx.object
drift.name = "snow_drift"
drift.data.materials.append(M_SNOW)
parts.append(drift)

bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, 6.14))
cap = ctx.object
cap.name = "snow_top"
cap.dimensions = (0.24, 0.20, 0.06)
bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
cap.data.materials.append(M_SNOW)
parts.append(cap)

bpy.ops.object.select_all(action="DESELECT")
for ob in parts:
    ob.select_set(True)
ctx.view_layer.objects.active = parts[0]
bpy.ops.object.join()
tree = ctx.view_layer.objects.active
tree.name = ASSET
tree.data.name = ASSET + "_mesh"

ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")

dedupe_preserving_materials(tree)
assert_material_slots(tree, {"Mat_WeatheredWood", "Mat_Snow"})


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


finalize(tree)
fit_bbox(tree, 2.60, 2.60, 7.0)
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
tree.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

xs = [v.co.x for v in tree.data.vertices]
ys = [v.co.y for v in tree.data.vertices]
zs = [v.co.z for v in tree.data.vertices]
print(
    "BBOX %.4f %.4f %.4f  minZ %.4f  tris %d"
    % (
        max(xs) - min(xs),
        max(ys) - min(ys),
        max(zs) - min(zs),
        min(zs),
        len(tree.data.polygons),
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

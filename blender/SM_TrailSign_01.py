# -*- coding: utf-8 -*-
# SM_TrailSign_01 - trail sign with three nailed arrow boards, 0.15 x 0.15 x 2.10 m.
# Origin at the centre of the base (0,0,0). Front faces -Y.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_TrailSign_01"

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


M_WOOD = mat_pbr("Mat_RoughWood", (0.26, 0.20, 0.14), 0.0, 0.82)
M_NAIL = mat_pbr("Mat_RustyNail", (0.20, 0.10, 0.06), 0.85, 0.65)

parts = []

# Post: a slightly tapered square beam with a pointed top.
bpy.ops.mesh.primitive_cone_add(
    vertices=4,
    radius1=0.094,
    radius2=0.080,
    depth=2.02,
    location=(0.0, 0.0, 1.01),
    rotation=(0.0, 0.0, math.radians(45.0)),
)
post = ctx.object
post.name = "post"
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
post.data.materials.append(M_WOOD)
parts.append(post)

bpy.ops.mesh.primitive_cone_add(
    vertices=4,
    radius1=0.080,
    radius2=0.012,
    depth=0.10,
    location=(0.0, 0.0, 2.06),
    rotation=(0.0, 0.0, math.radians(45.0)),
)
peak = ctx.object
peak.name = "post_tip"
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
peak.data.materials.append(M_WOOD)
parts.append(peak)


def arrow_board(index, z, yaw_deg, length):
    yaw = math.radians(yaw_deg)
    direction = (math.cos(yaw), math.sin(yaw))

    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, 0.0))
    board = ctx.object
    board.name = "board_%d" % index
    board.dimensions = (length, 0.045, 0.150)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    board.rotation_euler = (0.0, 0.0, yaw)
    board.location = (
        direction[0] * (length * 0.5 + 0.05),
        direction[1] * (length * 0.5 + 0.05),
        z,
    )
    board.data.materials.append(M_WOOD)
    parts.append(board)

    # Triangular tip, a flat prism lying in the XY plane.
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=3,
        radius=0.086,
        depth=0.045,
        location=(direction[0] * (length + 0.05),
                  direction[1] * (length + 0.05),
                  z),
    )
    tip = ctx.object
    tip.name = "board_%d_tip" % index
    tip.rotation_euler = (0.0, 0.0, yaw)
    tip.data.materials.append(M_WOOD)
    parts.append(tip)

    # Two rough nails near the post.
    for j, dz in enumerate((0.045, -0.045)):
        bpy.ops.mesh.primitive_cylinder_add(
            vertices=6,
            radius=0.011,
            depth=0.070,
            location=(direction[0] * 0.075,
                      direction[1] * 0.075,
                      z + dz),
            rotation=(math.radians(90.0), 0.0, yaw),
        )
        nail = ctx.object
        nail.name = "nail_%d_%d" % (index, j)
        nail.data.materials.append(M_NAIL)
        parts.append(nail)


arrow_board(0, 1.92, 0.0, 0.52)
arrow_board(1, 1.72, 205.0, 0.46)
arrow_board(2, 1.52, 95.0, 0.40)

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
assert_material_slots(obj, {"Mat_RoughWood", "Mat_RustyNail"})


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


finalize(obj)
fit_bbox(obj, 1.20, 1.20, 2.10)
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

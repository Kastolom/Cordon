# -*- coding: utf-8 -*-
# SM_ToolRoll_01 - canvas roll with three wrenches, 0.35 x 0.10 x 0.08 m
# Origin at the centre of the base (0,0,0). Front faces -Y.
# ToolRoll_Strap is a separate child mesh with its pivot at the buckle.
import bpy, math, os, sys
from mathutils import Matrix, Vector

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_ToolRoll_01"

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


M_CANVAS = mat_pbr("Mat_Canvas", (0.62, 0.55, 0.40), 0.0, 0.90)
M_STEEL = mat_pbr("Mat_ForgedSteel", (0.23, 0.23, 0.24), 0.90, 0.45)


def box(name, center, size, mat):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
    ob = ctx.object
    ob.name = name
    ob.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    ob.data.materials.append(mat)
    return ob


def cyl(name, center, radius, depth, mat, axis="Z", verts=16):
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=verts, radius=radius, depth=depth, location=center
    )
    ob = ctx.object
    ob.name = name
    if axis == "X":
        ob.rotation_euler = (0.0, math.radians(90), 0.0)
    elif axis == "Y":
        ob.rotation_euler = (math.radians(90), 0.0, 0.0)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.materials.append(mat)
    return ob


def torus(name, center, major, minor, mat, axis="Z", major_seg=16, minor_seg=6):
    rot = (0.0, 0.0, 0.0)
    if axis == "X":
        rot = (0.0, math.radians(90), 0.0)
    elif axis == "Y":
        rot = (math.radians(90), 0.0, 0.0)
    bpy.ops.mesh.primitive_torus_add(
        major_radius=major,
        minor_radius=minor,
        major_segments=major_seg,
        minor_segments=minor_seg,
        location=center,
        rotation=rot,
    )
    ob = ctx.object
    ob.name = name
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


def rebase(ob, pivot):
    """Move the object origin to a world-space pivot, keeping geometry in place."""
    delta = ob.matrix_world.translation - pivot
    ob.data.transform(Matrix.Translation(delta))
    ob.location = pivot


parts = []

# Canvas roll lying along X.
parts.append(cyl("roll", (0.0, 0.0, 0.040), 0.040, 0.320, M_CANVAS, axis="X", verts=16))
parts.append(cyl("roll_core", (0.0, 0.0, 0.040), 0.030, 0.324, M_CANVAS, axis="X", verts=12))

# Loose flap along the back of the roll.
parts.append(box("flap", (0.0, 0.047, 0.040), (0.300, 0.010, 0.070), M_CANVAS))

# Three wrench shafts with open-end heads sticking out of the open end.
for i, y in enumerate((-0.022, 0.0, 0.022)):
    parts.append(box("wrench_%d" % i, (0.163, y, 0.040), (0.050, 0.010, 0.006), M_STEEL))
    parts.append(box("wrench_head_%d" % i, (0.190, y - 0.005, 0.040), (0.010, 0.004, 0.008), M_STEEL))
    parts.append(box("wrench_jaw_%d" % i, (0.190, y + 0.005, 0.040), (0.010, 0.004, 0.008), M_STEEL))

root = join(ASSET, parts)
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
root.name = ASSET
root.data.name = ASSET + "_mesh"

dedupe_preserving_materials(root)
assert_material_slots(root, {"Mat_Canvas", "Mat_ForgedSteel"})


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


finalize(root)


# --- Strap: separate child, pivot at the buckle ---------------------------
PIVOT = Vector((-0.095, -0.050, 0.040))
strap_parts = [
    torus("strap_band", (-0.095, 0.0, 0.040), 0.042, 0.0050, M_CANVAS, axis="X", major_seg=16, minor_seg=5),
    box("buckle", (-0.095, -0.048, 0.040), (0.014, 0.006, 0.020), M_STEEL),
    box("strap_tail", (-0.095, -0.052, 0.040), (0.012, 0.010, 0.010), M_CANVAS),
]
strap = join("ToolRoll_Strap", strap_parts)
rebase(strap, PIVOT)
strap.parent = root
strap.matrix_parent_inverse = root.matrix_world.inverted()

finalize(strap)
dedupe_preserving_materials(strap)
assert_material_slots(strap, {"Mat_Canvas", "Mat_ForgedSteel"})


def fit_hierarchy(root_ob, size_x, size_y, size_z):
    ctx.view_layer.update()
    objs = [root_ob] + list(root_ob.children)
    pts = []
    for ob in objs:
        mw = ob.matrix_world
        pts.extend([mw @ v.co for v in ob.data.vertices])
    min_x = min(p.x for p in pts)
    max_x = max(p.x for p in pts)
    min_y = min(p.y for p in pts)
    max_y = max(p.y for p in pts)
    min_z = min(p.z for p in pts)
    max_z = max(p.z for p in pts)
    cx = (min_x + max_x) * 0.5
    cy = (min_y + max_y) * 0.5
    sx = size_x / max(max_x - min_x, 1e-6)
    sy = size_y / max(max_y - min_y, 1e-6)
    sz = size_z / max(max_z - min_z, 1e-6)
    for ob in objs:
        mw = ob.matrix_world
        inv = mw.inverted()
        for v in ob.data.vertices:
            w = mw @ v.co
            w = Vector(((w.x - cx) * sx, (w.y - cy) * sy, (w.z - min_z) * sz))
            v.co = inv @ w
        ob.data.update()
    ctx.view_layer.update()
    return (sx, sy, sz)


print("FIT", fit_hierarchy(root, 0.35, 0.10, 0.08))

ctx.view_layer.update()
pts = []
for ob in [root] + list(root.children):
    mw = ob.matrix_world
    pts.extend([mw @ v.co for v in ob.data.vertices])
print(
    "BBOX %.4f %.4f %.4f  minZ %.4f  tris %d + %d"
    % (
        max(p.x for p in pts) - min(p.x for p in pts),
        max(p.y for p in pts) - min(p.y for p in pts),
        max(p.z for p in pts) - min(p.z for p in pts),
        min(p.z for p in pts),
        len(root.data.polygons),
        len(strap.data.polygons),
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

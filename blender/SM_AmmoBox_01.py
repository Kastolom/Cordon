# -*- coding: utf-8 -*-
# SM_AmmoBox_01 - shotgun shell tin box, 0.22 x 0.14 x 0.08 m
# Origin at the centre of the base (0,0,0). Front faces -Y.
# AmmoBox_Lid is a separate child mesh with its pivot on the rear hinge edge.
import bpy, math, os, sys
from mathutils import Matrix, Vector

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_AmmoBox_01"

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


M_TIN = mat_pbr("Mat_PaintedTin", (0.55, 0.53, 0.48), 0.60, 0.55)
M_PAPER = mat_pbr("Mat_Paper", (0.90, 0.86, 0.72), 0.0, 0.85)


def box(name, center, size, mat):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
    ob = ctx.object
    ob.name = name
    ob.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    ob.data.materials.append(mat)
    return ob


def cyl(name, center, radius, depth, mat, axis="Z", verts=12):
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


parts = [
    box("body", (0.0, 0.0, 0.0275), (0.210, 0.130, 0.055), M_TIN),
    box("rim", (0.0, 0.0, 0.0590), (0.216, 0.136, 0.008), M_TIN),
    box("insert", (0.0, 0.0, 0.0560), (0.196, 0.116, 0.006), M_PAPER),
]

# Six shell bottoms in the cardboard insert.
for ix in (-0.048, 0.0, 0.048):
    for iy in (-0.030, 0.030):
        parts.append(cyl("shell_%.0f_%.0f" % (ix * 1000, iy * 1000),
                         (ix, iy, 0.0605), 0.0085, 0.005, M_PAPER, verts=10))

# Rear hinges and the front latch.
for sx in (-0.060, 0.060):
    parts.append(cyl("hinge_%.0f" % (sx * 1000), (sx, 0.0675, 0.0625), 0.0040, 0.022, M_TIN, axis="X", verts=8))
parts.append(box("latch", (0.0, -0.0672, 0.0640), (0.026, 0.004, 0.018), M_TIN))
parts.append(box("label", (0.0, -0.0655, 0.0300), (0.130, 0.002, 0.032), M_PAPER))

bpy.ops.object.select_all(action="DESELECT")
for ob in parts:
    ob.select_set(True)
ctx.view_layer.objects.active = parts[0]
bpy.ops.object.join()
root = ctx.view_layer.objects.active
root.name = ASSET
root.data.name = ASSET + "_mesh"

ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")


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


dedupe_preserving_materials(root)
assert_material_slots(root, {"Mat_PaintedTin", "Mat_Paper"})
finalize(root)


# --- Lid: separate child, pivot on the rear hinge edge ---------------------
PIVOT = Vector((0.0, 0.0675, 0.0630))
lid_parts = [
    box("lid_plate", (0.0, 0.0, 0.0700), (0.216, 0.136, 0.014), M_TIN),
    box("lid_stiffener", (0.0, 0.0, 0.0785), (0.150, 0.080, 0.003), M_TIN),
]
bpy.ops.object.select_all(action="DESELECT")
for ob in lid_parts:
    ob.select_set(True)
ctx.view_layer.objects.active = lid_parts[0]
bpy.ops.object.join()
lid = ctx.view_layer.objects.active
lid.name = "AmmoBox_Lid"
lid.data.name = "AmmoBox_Lid_mesh"

delta = lid.matrix_world.translation - PIVOT
lid.data.transform(Matrix.Translation(delta))
lid.location = PIVOT
lid.parent = root
lid.matrix_parent_inverse = root.matrix_world.inverted()

dedupe_preserving_materials(lid)
assert_material_slots(lid, {"Mat_PaintedTin"})
finalize(lid)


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


print("FIT", fit_hierarchy(root, 0.22, 0.14, 0.08))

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
        len(lid.data.polygons),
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

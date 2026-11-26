# -*- coding: utf-8 -*-
# SM_GunSafe_01 - welded gun cabinet, 0.45 x 0.35 x 1.35 m
# Origin at the centre of the base (0,0,0). Front faces -Y.
# Safe_Door (pivot at the left hinge axis) and Safe_Lock are separate children.
import bpy, math, os, sys
from mathutils import Matrix, Vector

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_GunSafe_01"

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


M_PAINT = mat_pbr("Mat_PaintedSteel_Peeling", (0.24, 0.31, 0.21), 0.45, 0.60)
M_DARK = mat_pbr("Mat_DarkMetal", (0.20, 0.20, 0.21), 0.85, 0.50)


def box(name, center, size, mat):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
    ob = ctx.object
    ob.name = name
    ob.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    ob.data.materials.append(mat)
    return ob


def cyl(name, center, radius, depth, mat, axis="Z", verts=10):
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
    box("plinth", (0.0, 0.0, 0.010), (0.470, 0.370, 0.020), M_PAINT),
    box("back", (0.0, 0.169, 0.675), (0.450, 0.012, 1.310), M_PAINT),
    box("side_l", (-0.219, 0.0, 0.675), (0.012, 0.350, 1.310), M_PAINT),
    box("side_r", (0.219, 0.0, 0.675), (0.012, 0.350, 1.310), M_PAINT),
    box("top", (0.0, 0.0, 1.330), (0.450, 0.350, 0.012), M_PAINT),
    box("bottom", (0.0, 0.0, 0.026), (0.450, 0.350, 0.012), M_PAINT),
    # Two shelves and the two rifle cradles.
    box("shelf_low", (0.0, 0.005, 0.460), (0.410, 0.320, 0.012), M_DARK),
    box("shelf_high", (0.0, 0.005, 0.860), (0.410, 0.320, 0.012), M_DARK),
    box("cradle_l", (-0.100, 0.020, 0.060), (0.030, 0.240, 0.060), M_DARK),
    box("cradle_r", (0.100, 0.020, 0.060), (0.030, 0.240, 0.060), M_DARK),
    # Hinges on the left edge.
    cyl("hinge_top", (-0.222, -0.168, 1.180), 0.008, 0.050, M_DARK, axis="Z", verts=8),
    cyl("hinge_bottom", (-0.222, -0.168, 0.170), 0.008, 0.050, M_DARK, axis="Z", verts=8),
]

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


def rebase(ob, pivot):
    delta = ob.matrix_world.translation - pivot
    ob.data.transform(Matrix.Translation(delta))
    ob.location = pivot


dedupe_preserving_materials(root)
assert_material_slots(root, {"Mat_PaintedSteel_Peeling", "Mat_DarkMetal"})
finalize(root)


# --- Door: separate child, pivot on the left vertical hinge axis ----------
DOOR_PIVOT = Vector((-0.222, -0.167, 0.675))
door_parts = [
    box("door_plate", (0.0, -0.167, 0.675), (0.440, 0.014, 1.310), M_PAINT),
    box("door_rib", (0.0, -0.176, 0.675), (0.330, 0.006, 0.900), M_PAINT),
    box("door_handle", (0.150, -0.182, 0.700), (0.024, 0.020, 0.170), M_DARK),
]
bpy.ops.object.select_all(action="DESELECT")
for ob in door_parts:
    ob.select_set(True)
ctx.view_layer.objects.active = door_parts[0]
bpy.ops.object.join()
door = ctx.view_layer.objects.active
door.name = "Safe_Door"
door.data.name = "Safe_Door_mesh"

rebase(door, DOOR_PIVOT)
door.parent = root
door.matrix_parent_inverse = root.matrix_world.inverted()

dedupe_preserving_materials(door)
assert_material_slots(door, {"Mat_PaintedSteel_Peeling", "Mat_DarkMetal"})
finalize(door)


# --- Lock: separate child of the door -------------------------------------
LOCK_PIVOT = Vector((0.150, -0.186, 0.780))
lock_parts = [
    cyl("lock_body", (0.150, -0.186, 0.780), 0.022, 0.012, M_DARK, axis="Y", verts=12),
    box("lock_keyhole", (0.150, -0.193, 0.780), (0.006, 0.004, 0.020), M_DARK),
]
bpy.ops.object.select_all(action="DESELECT")
for ob in lock_parts:
    ob.select_set(True)
ctx.view_layer.objects.active = lock_parts[0]
bpy.ops.object.join()
lock = ctx.view_layer.objects.active
lock.name = "Safe_Lock"
lock.data.name = "Safe_Lock_mesh"

rebase(lock, LOCK_PIVOT)
lock.parent = door
lock.matrix_parent_inverse = door.matrix_world.inverted()

assert_material_slots(lock, {"Mat_DarkMetal"})
finalize(lock)


def descendants(ob):
    out = []
    for child in ob.children:
        out.append(child)
        out.extend(descendants(child))
    return out


def fit_hierarchy(root_ob, size_x, size_y, size_z):
    ctx.view_layer.update()
    objs = [root_ob] + descendants(root_ob)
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


print("FIT", fit_hierarchy(root, 0.45, 0.35, 1.35))

ctx.view_layer.update()
pts = []
for ob in [root] + descendants(root):
    mw = ob.matrix_world
    pts.extend([mw @ v.co for v in ob.data.vertices])
print(
    "BBOX %.4f %.4f %.4f  minZ %.4f  tris %d + %d + %d"
    % (
        max(p.x for p in pts) - min(p.x for p in pts),
        max(p.y for p in pts) - min(p.y for p in pts),
        max(p.z for p in pts) - min(p.z for p in pts),
        min(p.z for p in pts),
        len(root.data.polygons),
        len(door.data.polygons),
        len(lock.data.polygons),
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

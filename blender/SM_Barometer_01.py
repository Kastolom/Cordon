# -*- coding: utf-8 -*-
# SM_Barometer_01 - brass wall barometer, 0.14 x 0.05 x 0.14 m
# Origin at the centre of the base (0,0,0). Dial faces -Y.
# Barometer_Needle is a separate child mesh with its pivot at the dial centre.
import bpy, math, os, sys
from mathutils import Matrix, Vector

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_Barometer_01"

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


M_BRASS = mat_pbr("Mat_Brass", (0.62, 0.48, 0.20), 0.90, 0.35)
M_GLASS = mat_pbr("Mat_Glass", (0.90, 0.94, 0.94), 0.0, 0.05)
M_BAKELITE = mat_pbr("Mat_Bakelite", (0.29, 0.23, 0.19), 0.0, 0.40)
M_ENAMEL = mat_pbr("Mat_WhiteEnamel", (0.86, 0.85, 0.79), 0.05, 0.70)
M_INK = mat_pbr("Mat_ScaleInk", (0.09, 0.09, 0.10), 0.0, 0.45)


def cyl(name, center, radius, depth, mat, axis="Z", verts=20):
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=verts, radius=radius, depth=depth, location=center
    )
    ob = ctx.object
    ob.name = name
    if axis == "Y":
        ob.rotation_euler = (math.radians(90), 0.0, 0.0)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.materials.append(mat)
    return ob


def torus(name, center, major, minor, mat, axis="Z", major_seg=20, minor_seg=6):
    rot = (0.0, 0.0, 0.0)
    if axis == "Y":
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


def box(name, center, size, mat):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
    ob = ctx.object
    ob.name = name
    ob.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    ob.data.materials.append(mat)
    return ob


CASE_Z = 0.0675

parts = [
    # Brass case and back plate.
    cyl("case", (0.0, 0.004, CASE_Z), 0.0675, 0.042, M_BRASS, axis="Y", verts=22),
    cyl("back", (0.0, 0.022, CASE_Z), 0.0620, 0.006, M_BRASS, axis="Y", verts=20),
    # Enamel dial and the printed scale ring.
    cyl("dial", (0.0, -0.0160, CASE_Z), 0.0570, 0.0020, M_ENAMEL, axis="Y", verts=20),
    torus("scale_ring", (0.0, -0.0175, CASE_Z), 0.0460, 0.0008, M_INK, axis="Y", major_seg=20, minor_seg=3),
    # Crystal and the bakelite ring holding it.
    cyl("glass", (0.0, -0.0205, CASE_Z), 0.0580, 0.0015, M_GLASS, axis="Y", verts=20),
    torus("bezel", (0.0, -0.0215, CASE_Z), 0.0600, 0.0042, M_BRASS, axis="Y", major_seg=22, minor_seg=5),
    torus("bakelite_ring", (0.0, -0.0240, CASE_Z), 0.0555, 0.0030, M_BAKELITE, axis="Y", major_seg=20, minor_seg=5),
    # Hanging lug and the adjustment screw.
    box("lug", (0.0, 0.004, 0.1340), (0.020, 0.010, 0.014), M_BRASS),
    torus("lug_ring", (0.0, 0.004, 0.1385), 0.0050, 0.0018, M_BRASS, axis="Y", major_seg=10, minor_seg=4),
    cyl("screw", (0.0, -0.0180, 0.0060), 0.0050, 0.010, M_BAKELITE, axis="Y", verts=10),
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


dedupe_preserving_materials(root)
assert_material_slots(root, {"Mat_Brass", "Mat_Glass", "Mat_Bakelite", "Mat_WhiteEnamel", "Mat_ScaleInk"})
finalize(root)


# --- Needle: separate child, pivot at the dial centre ---------------------
PIVOT = Vector((0.0, -0.0190, CASE_Z))
needle_parts = [
    box("needle_blade", (0.0, -0.0190, CASE_Z + 0.0275), (0.0032, 0.0012, 0.0550), M_BRASS),
    box("needle_tail", (0.0, -0.0190, CASE_Z - 0.0090), (0.0042, 0.0012, 0.0180), M_BRASS),
    cyl("needle_hub", (0.0, -0.0195, CASE_Z), 0.0050, 0.0025, M_BRASS, axis="Y", verts=12),
]

bpy.ops.object.select_all(action="DESELECT")
for ob in needle_parts:
    ob.select_set(True)
ctx.view_layer.objects.active = needle_parts[0]
bpy.ops.object.join()
needle = ctx.view_layer.objects.active
needle.name = "Barometer_Needle"
needle.data.name = "Barometer_Needle_mesh"

delta = needle.matrix_world.translation - PIVOT
needle.data.transform(Matrix.Translation(delta))
needle.location = PIVOT
needle.parent = root
needle.matrix_parent_inverse = root.matrix_world.inverted()

dedupe_preserving_materials(needle)
assert_material_slots(needle, {"Mat_Brass"})
finalize(needle)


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


print("FIT", fit_hierarchy(root, 0.14, 0.05, 0.14))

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
        len(needle.data.polygons),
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

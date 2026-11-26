# -*- coding: utf-8 -*-
# SM_RadioKarat_01 - field radio "Karat-2N" with a handset, 0.38 x 0.24 x 0.16 m
# Origin at the centre of the base (0,0,0). Front faces -Y.
# Radio_Tangent and Radio_Knob_01/02 are separate child meshes.
import bpy, math, os, sys
from mathutils import Matrix, Vector

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_RadioKarat_01"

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


M_METAL = mat_pbr("Mat_HammeredMetal", (0.50, 0.51, 0.53), 0.75, 0.50)
M_BAKE = mat_pbr("Mat_Bakelite", (0.29, 0.23, 0.19), 0.0, 0.35)
M_RUBBER = mat_pbr("Mat_Rubber", (0.075, 0.075, 0.080), 0.0, 0.90)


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


def torus(name, center, major, minor, mat, major_seg=10, minor_seg=4):
    bpy.ops.mesh.primitive_torus_add(
        major_radius=major,
        minor_radius=minor,
        major_segments=major_seg,
        minor_segments=minor_seg,
        location=center,
    )
    ob = ctx.object
    ob.name = name
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    ob.data.materials.append(mat)
    return ob


parts = [
    # Body and the front rim.
    box("body", (0.0, 0.0, 0.066), (0.376, 0.236, 0.128), M_METAL),
    box("rim_l", (-0.183, -0.121, 0.066), (0.010, 0.008, 0.116), M_METAL),
    box("rim_r", (0.183, -0.121, 0.066), (0.010, 0.008, 0.116), M_METAL),
    box("rim_t", (0.0, -0.121, 0.120), (0.366, 0.008, 0.008), M_METAL),
    box("rim_b", (0.0, -0.121, 0.012), (0.366, 0.008, 0.008), M_METAL),
    # Inset front panel and the scale window.
    box("panel", (0.0, -0.1195, 0.066), (0.340, 0.003, 0.096), M_BAKE),
    box("scale_window", (0.020, -0.1215, 0.096), (0.240, 0.002, 0.026), M_METAL),
    box("scale_needle", (-0.020, -0.1230, 0.096), (0.002, 0.001, 0.020), M_BAKE),
    # Carrying bar and the antenna / ground connectors.
    box("handle", (0.0, 0.100, 0.136), (0.160, 0.020, 0.014), M_METAL),
    cyl("connector_a", (-0.150, 0.118, 0.140), 0.009, 0.020, M_METAL, verts=8),
    cyl("connector_b", (-0.120, 0.118, 0.140), 0.009, 0.020, M_METAL, verts=8),
]

# Four toggle switches on the lower part of the panel.
for i, x in enumerate((-0.105, -0.060, 0.105, 0.150)):
    parts.append(box("toggle_%d" % i, (x, -0.124, 0.042), (0.012, 0.012, 0.026), M_BAKE))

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
assert_material_slots(root, {"Mat_HammeredMetal", "Mat_Bakelite"})
finalize(root)


# --- Two vernier knobs ----------------------------------------------------
for i, (x, name) in enumerate(((-0.125, "Radio_Knob_01"), (0.125, "Radio_Knob_02"))):
    pivot = Vector((x, -0.126, 0.066))
    knob = cyl(name, pivot, 0.017, 0.020, M_BAKE, axis="Y", verts=12)
    rebase(knob, pivot)
    knob.parent = root
    knob.matrix_parent_inverse = root.matrix_world.inverted()
    assert_material_slots(knob, {"Mat_Bakelite"})
    finalize(knob)


# --- Handset with the coiled cord ----------------------------------------
TANGENT_PIVOT = Vector((-0.105, 0.055, 0.146))
tangent_parts = [
    box("tangent_body", (-0.105, 0.055, 0.146), (0.075, 0.045, 0.028), M_BAKE),
    box("tangent_grip", (-0.105, 0.055, 0.160), (0.050, 0.030, 0.006), M_RUBBER),
]
bpy.ops.object.select_all(action="DESELECT")
for ob in tangent_parts:
    ob.select_set(True)
ctx.view_layer.objects.active = tangent_parts[0]
bpy.ops.object.join()
tangent = ctx.view_layer.objects.active
tangent.name = "Radio_Tangent"
tangent.data.name = "Radio_Tangent_mesh"

rebase(tangent, TANGENT_PIVOT)
tangent.parent = root
tangent.matrix_parent_inverse = root.matrix_world.inverted()
dedupe_preserving_materials(tangent)
assert_material_slots(tangent, {"Mat_Bakelite", "Mat_Rubber"})
finalize(tangent)

# Coiled cord between the handset and the case.
cord = []
for i in range(5):
    x = -0.040 + i * 0.024
    cord.append(torus("cord_%d" % i, (x, 0.088, 0.148), 0.013, 0.0025, M_RUBBER))
for ob in cord:
    finalize(ob)
    ob.parent = root
    ob.matrix_parent_inverse = root.matrix_world.inverted()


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


print("FIT", fit_hierarchy(root, 0.38, 0.24, 0.16))

ctx.view_layer.update()
pts = []
for ob in [root] + descendants(root):
    mw = ob.matrix_world
    pts.extend([mw @ v.co for v in ob.data.vertices])
print(
    "BBOX %.4f %.4f %.4f  minZ %.4f  tris %d, children %d"
    % (
        max(p.x for p in pts) - min(p.x for p in pts),
        max(p.y for p in pts) - min(p.y for p in pts),
        max(p.z for p in pts) - min(p.z for p in pts),
        min(p.z for p in pts),
        len(root.data.polygons),
        len(descendants(root)),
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

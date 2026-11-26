# -*- coding: utf-8 -*-
# SM_KeroseneLamp_01 - hurricane lantern, 0.18 x 0.18 x 0.34 m
# Origin at the centre of the base (0,0,0). Front faces -Y.
# Lamp_Handle and Lamp_WickKnob are separate child meshes with their own pivots.
import bpy, math, os, sys
from mathutils import Matrix, Vector

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_KeroseneLamp_01"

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
M_BRASS = mat_pbr("Mat_Brass", (0.62, 0.48, 0.20), 0.90, 0.35)
M_GLASS = mat_pbr("Mat_Glass", (0.90, 0.94, 0.94), 0.0, 0.05)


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


def torus(name, center, major, minor, mat, major_seg=16, minor_seg=5):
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


def lathe(name, profile, seg, mat):
    verts = []
    faces = []
    for r, z in profile:
        for i in range(seg):
            a = 2.0 * math.pi * i / seg
            verts.append((math.cos(a) * r, math.sin(a) * r, z))
    for k in range(len(profile) - 1):
        for i in range(seg):
            a = k * seg + i
            b = k * seg + (i + 1) % seg
            c = (k + 1) * seg + (i + 1) % seg
            d = (k + 1) * seg + i
            faces.append((a, b, c, d))
    bottom = len(verts)
    verts.append((0.0, 0.0, profile[0][1]))
    for i in range(seg):
        faces.append((bottom, (i + 1) % seg, i))
    top = len(verts)
    verts.append((0.0, 0.0, profile[-1][1]))
    base = (len(profile) - 1) * seg
    for i in range(seg):
        faces.append((top, base + i, base + (i + 1) % seg))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    ob = bpy.data.objects.new(name, mesh)
    ctx.collection.objects.link(ob)
    ob.data.materials.append(mat)
    return ob


parts = [
    cyl("tank", (0.0, 0.0, 0.062), 0.075, 0.105, M_TIN, verts=18),
    torus("base_ring", (0.0, 0.0, 0.012), 0.070, 0.006, M_TIN),
    torus("tank_rib", (0.0, 0.0, 0.080), 0.076, 0.004, M_TIN),
    cyl("filler_cap", (0.045, 0.0, 0.120), 0.014, 0.014, M_BRASS, verts=10),
    # Burner and the glass globe.
    cyl("burner", (0.0, 0.0, 0.135), 0.032, 0.040, M_BRASS, verts=14),
    lathe("globe", [
        (0.034, 0.155),
        (0.050, 0.185),
        (0.052, 0.225),
        (0.042, 0.255),
        (0.030, 0.273),
    ], 18, M_GLASS),
    cyl("top_cap", (0.0, 0.0, 0.284), 0.030, 0.020, M_TIN, verts=14),
]

# Wire guard: four rods from the tank shoulder to the top cap, two rings
# and a cross brace that ties the ring to the cap.
for i in range(4):
    a = math.radians(45 + 90 * i)
    x = math.cos(a) * 0.076
    y = math.sin(a) * 0.076
    parts.append(cyl("guard_rod_%d" % i, (x, y, 0.200), 0.0018, 0.180, M_BRASS, verts=6))
parts.append(torus("guard_ring_low", (0.0, 0.0, 0.165), 0.076, 0.0018, M_BRASS))
parts.append(torus("guard_ring_high", (0.0, 0.0, 0.287), 0.076, 0.0018, M_BRASS))
parts.append(box("guard_cross_x", (0.0, 0.0, 0.287), (0.152, 0.012, 0.006), M_BRASS))
parts.append(box("guard_cross_y", (0.0, 0.0, 0.287), (0.012, 0.152, 0.006), M_BRASS))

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
assert_material_slots(root, {"Mat_PaintedTin", "Mat_Brass", "Mat_Glass"})
finalize(root)


def rebase(ob, pivot):
    delta = ob.matrix_world.translation - pivot
    ob.data.transform(Matrix.Translation(delta))
    ob.location = pivot


# --- Handle: separate child, pivot on the top hinge axis ------------------
HANDLE_PIVOT = Vector((0.0, 0.0, 0.290))
handle_parts = []
arc_pts = []
for i in range(7):
    t = i / 6.0
    x = -0.048 + 0.096 * t
    z = 0.290 + 0.040 * math.sin(math.pi * t)
    arc_pts.append(Vector((x, 0.0, z)))

for i in range(len(arc_pts) - 1):
    a = arc_pts[i]
    b = arc_pts[i + 1]
    mid = (a + b) * 0.5
    d = b - a
    length = d.length
    ob = cyl("handle_seg_%d" % i, (mid.x, mid.y, mid.z), 0.0022, length, M_TIN, verts=6)
    ob.rotation_euler = (0.0, math.atan2(d.x, d.z), 0.0)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    handle_parts.append(ob)

handle_parts.append(cyl("handle_hinge_l", (-0.048, 0.0, 0.290), 0.005, 0.014, M_BRASS, axis="X", verts=8))
handle_parts.append(cyl("handle_hinge_r", (0.048, 0.0, 0.290), 0.005, 0.014, M_BRASS, axis="X", verts=8))

bpy.ops.object.select_all(action="DESELECT")
for ob in handle_parts:
    ob.select_set(True)
ctx.view_layer.objects.active = handle_parts[0]
bpy.ops.object.join()
handle = ctx.view_layer.objects.active
handle.name = "Lamp_Handle"
handle.data.name = "Lamp_Handle_mesh"

rebase(handle, HANDLE_PIVOT)
handle.parent = root
handle.matrix_parent_inverse = root.matrix_world.inverted()

dedupe_preserving_materials(handle)
assert_material_slots(handle, {"Mat_PaintedTin", "Mat_Brass"})
finalize(handle)


# --- Wick knob: separate child on the burner ------------------------------
KNOB_PIVOT = Vector((0.038, 0.0, 0.140))
knob = cyl("Lamp_WickKnob", KNOB_PIVOT, 0.011, 0.012, M_BRASS, axis="X", verts=12)
rebase(knob, KNOB_PIVOT)
knob.parent = root
knob.matrix_parent_inverse = root.matrix_world.inverted()
assert_material_slots(knob, {"Mat_Brass"})
finalize(knob)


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


print("FIT", fit_hierarchy(root, 0.18, 0.18, 0.34))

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
        len(handle.data.polygons),
        len(knob.data.polygons),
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

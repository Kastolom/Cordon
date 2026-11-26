# -*- coding: utf-8 -*-
# SM_RadioBattery_01 - acid battery for the field radio, 0.22 x 0.14 x 0.26 m
# Origin at the centre of the base (0,0,0). Front faces -Y.
# Battery_Handle is a separate child mesh with its pivot on the ear axis.
import bpy, bmesh, math, os, sys
from mathutils import Vector

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_RadioBattery_01"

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


M_BAKELITE = mat_pbr("Mat_Bakelite", (0.055, 0.045, 0.040), 0.0, 0.40)
M_RUBBER = mat_pbr("Mat_Rubber", (0.075, 0.075, 0.080), 0.0, 0.90)
M_LEAD = mat_pbr("Mat_Lead", (0.30, 0.30, 0.32), 0.70, 0.60)


def box(name, center, size, mat, rot_z=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
    ob = ctx.object
    ob.name = name
    ob.dimensions = size
    if rot_z:
        ob.rotation_euler = (0.0, 0.0, math.radians(rot_z))
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.materials.append(mat)
    return ob


def cyl(name, center, radius, depth, mat, verts=12):
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=verts, radius=radius, depth=depth, location=center
    )
    ob = ctx.object
    ob.name = name
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    ob.data.materials.append(mat)
    return ob


parts = []

# Plinth, body and lid.
parts.append(box("plinth", (0.0, 0.0, 0.010), (0.210, 0.130, 0.020), M_BAKELITE))
parts.append(box("body", (0.0, 0.0, 0.120), (0.200, 0.120, 0.200), M_BAKELITE))
parts.append(box("lid", (0.0, 0.0, 0.230), (0.205, 0.125, 0.020), M_BAKELITE))

# Stiffening ribs on the front and back faces.
for sx in (-0.060, 0.0, 0.060):
    for sy in (-1, 1):
        parts.append(box(
            "rib_%.0f_%d" % (sx * 1000, sy),
            (sx, sy * 0.0605, 0.120),
            (0.010, 0.007, 0.170),
            M_BAKELITE,
        ))

# Raised label plate on the front.
parts.append(box("label", (0.0, -0.0625, 0.135), (0.130, 0.005, 0.085), M_BAKELITE))

# Filler caps and lead terminals.
for sx in (-0.045, 0.045):
    parts.append(cyl("filler_cap_%.0f" % (sx * 1000), (sx, 0.0, 0.244), 0.028, 0.012, M_BAKELITE, verts=12))
    parts.append(cyl("filler_neck_%.0f" % (sx * 1000), (sx, 0.0, 0.239), 0.020, 0.006, M_BAKELITE, verts=12))

for sx, sign in ((-1, "-"), (1, "+")):
    parts.append(cyl("terminal_" + sign, (sx * 0.062, 0.0, 0.250), 0.014, 0.020, M_LEAD, verts=10))
    parts.append(cyl("terminal_nut_" + sign, (sx * 0.062, 0.0, 0.259), 0.009, 0.008, M_LEAD, verts=6))

# Handle ears (lead) that hold the strap.
for sx in (-1, 1):
    parts.append(box(
        "ear_%d" % sx,
        (sx * 0.084, 0.0, 0.238),
        (0.014, 0.030, 0.026),
        M_LEAD,
    ))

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
assert_material_slots(root, {"Mat_Bakelite", "Mat_Lead"})
finalize(root)


# --- Handle: separate child, pivot on the ear axis ------------------------
def arc_strap(name, x0, x1, z_base, arch, width, seg, mat):
    verts = []
    for i in range(seg + 1):
        t = i / seg
        x = x0 + (x1 - x0) * t
        z = z_base + arch * math.sin(math.pi * t)
        verts.append((x, -width * 0.5, z))
        verts.append((x, width * 0.5, z))

    faces = []
    for i in range(seg):
        a = i * 2
        faces.append((a, a + 1, a + 3, a + 2))

    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    ob = bpy.data.objects.new(name, mesh)
    ctx.collection.objects.link(ob)
    ctx.view_layer.objects.active = ob

    bpy.ops.object.modifier_add(type="SOLIDIFY")
    mod = ob.modifiers[-1]
    mod.thickness = 0.006
    mod.offset = 0.0
    bpy.ops.object.modifier_apply(modifier=mod.name)
    ob.data.materials.append(mat)
    return ob


PIVOT = Vector((0.0, 0.0, 0.2385))
handle = arc_strap("Battery_Handle", -0.086, 0.086, 0.2440, 0.016, 0.026, 12, M_RUBBER)

for v in handle.data.vertices:
    v.co -= PIVOT
handle.location = PIVOT
handle.data.materials.append(M_RUBBER)

finalize(handle)
dedupe_preserving_materials(handle)
assert_material_slots(handle, {"Mat_Rubber"})

handle.parent = root
handle.matrix_parent_inverse = root.matrix_world.inverted()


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


print("FIT", fit_hierarchy(root, 0.22, 0.14, 0.26))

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
        len(handle.data.polygons),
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

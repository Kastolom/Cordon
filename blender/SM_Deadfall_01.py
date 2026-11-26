# -*- coding: utf-8 -*-
# SM_Deadfall_01 - dry fallen birch as a firewood source, 0.40 x 2.20 x 0.35 m
# Origin at the centre of the base (0,0,0). Log lies along Y, snow on top.
# Branches are separate child meshes with their origins at the trunk surface.
import bpy, bmesh, math, os, random, sys
from mathutils import Vector

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_Deadfall_01"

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
rng = random.Random(1187)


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


M_WOOD = mat_pbr("Mat_WeatheredWood", (0.42, 0.39, 0.34), 0.0, 0.85)
M_BARK = mat_pbr("Mat_BirchBark", (0.72, 0.70, 0.64), 0.0, 0.85)
M_SNOW = mat_pbr("Mat_Snow", (0.90, 0.93, 0.98), 0.0, 0.55)


def join(name, objs):
    objs = [o for o in objs if o is not None]
    bpy.ops.object.select_all(action="DESELECT")
    for ob in objs:
        ob.select_set(True)
    ctx.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    ob = ctx.view_layer.objects.active
    ob.name = name
    ob.data.name = name + "_mesh"
    return ob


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


# --- Trunk ----------------------------------------------------------------
TRUNK_R = 0.135
TRUNK_LEN = 2.20
bpy.ops.mesh.primitive_cylinder_add(
    vertices=24,
    radius=TRUNK_R,
    depth=TRUNK_LEN,
    location=(0.0, 0.0, TRUNK_R),
)
trunk = ctx.object
trunk.name = "trunk"
trunk.rotation_euler = (math.radians(90), 0.0, 0.0)
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
trunk.data.materials.append(M_WOOD)

# Rough broken end at +Y: pull the cap ring inward and jitter the rim.
for v in trunk.data.vertices:
    if v.co.y > TRUNK_LEN * 0.5 - 0.01:
        keep = rng.uniform(0.72, 0.98)
        v.co.x *= keep
        v.co.z = TRUNK_R + (v.co.z - TRUNK_R) * keep
        v.co.y += rng.uniform(-0.035, 0.005)
    elif v.co.y < -TRUNK_LEN * 0.5 + 0.01:
        v.co.y += rng.uniform(-0.005, 0.035)

# Bark patches: thin curved shells on the upper half of the trunk.
def bark_patch(name, y_center, y_len, angle_center, angle_span, radius, mat):
    seg = 6
    rows = 2
    verts = []
    for r in range(rows + 1):
        y = y_center - y_len * 0.5 + y_len * r / rows
        for i in range(seg + 1):
            a = angle_center - angle_span * 0.5 + angle_span * i / seg
            verts.append((math.cos(a) * radius, y, TRUNK_R + math.sin(a) * radius))
    faces = []
    for r in range(rows):
        for i in range(seg):
            a = r * (seg + 1) + i
            faces.append((a, a + 1, a + seg + 2, a + seg + 1))

    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    ob = bpy.data.objects.new(name, mesh)
    ctx.collection.objects.link(ob)
    ctx.view_layer.objects.active = ob
    bpy.ops.object.modifier_add(type="SOLIDIFY")
    mod = ob.modifiers[-1]
    mod.thickness = 0.004
    mod.offset = 0.0
    bpy.ops.object.modifier_apply(modifier=mod.name)
    ob.data.materials.append(mat)
    return ob


parts = [
    trunk,
    bark_patch("bark_a", -0.55, 0.55, math.radians(115), math.radians(75), TRUNK_R + 0.003, M_BARK),
    bark_patch("bark_b", 0.35, 0.40, math.radians(60), math.radians(60), TRUNK_R + 0.003, M_BARK),
    bark_patch("bark_c", 0.90, 0.18, math.radians(140), math.radians(45), TRUNK_R + 0.003, M_BARK),
]

# Snow: two soft caps on the upper surface.
def snow(name, center, size):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=10, radius=1.0, location=center)
    ob = ctx.object
    ob.name = name
    ob.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    ob.data.materials.append(M_SNOW)
    return ob


parts.append(snow("snow_main", (0.01, -0.35, TRUNK_R + 0.02), (0.118, 0.72, 0.035)))
parts.append(snow("snow_second", (-0.02, 0.62, TRUNK_R + 0.015), (0.095, 0.34, 0.028)))

root = join(ASSET, parts)
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
root.name = ASSET
root.data.name = ASSET + "_mesh"
dedupe_preserving_materials(root)
assert_material_slots(root, {"Mat_WeatheredWood", "Mat_BirchBark", "Mat_Snow"})
finalize(root)


# --- Branches (separate children, origin at the base) ---------------------
def branch(name, base, direction, length, r0, r1, mat):
    d = Vector(direction).normalized()
    quat = Vector((0.0, 0.0, 1.0)).rotation_difference(d)
    bpy.ops.mesh.primitive_cone_add(
        vertices=10, radius1=r0, radius2=r1, depth=length, location=(0.0, 0.0, 0.0)
    )
    ob = ctx.object
    ob.name = name
    ob.rotation_euler = quat.to_euler()
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    for v in ob.data.vertices:
        v.co += d * (length * 0.5)
    ob.data.materials.append(mat)
    finalize(ob)

    # Put the geometry on the base point; the object origin stays at the pivot.
    ob.location = base
    ob.parent = root
    ob.matrix_parent_inverse = root.matrix_world.inverted()
    return ob


branches = [
    branch(
        "Deadfall_Branch_01",
        (0.085, -0.62, 0.195),
        (0.16, 0.92, 0.42),
        0.40, 0.030, 0.013, M_WOOD,
    ),
    branch(
        "Deadfall_Branch_02",
        (-0.100, 0.08, 0.175),
        (-0.14, -0.90, 0.40),
        0.34, 0.026, 0.011, M_WOOD,
    ),
    branch(
        "Deadfall_Branch_03",
        (0.110, 0.62, 0.180),
        (0.55, 0.55, 0.62),
        0.20, 0.024, 0.010, M_WOOD,
    ),
]
for ob in branches:
    dedupe_preserving_materials(ob)
    assert_material_slots(ob, {"Mat_WeatheredWood"})


def fit_hierarchy(root_ob, size_x, size_y, size_z):
    """Scale the whole hierarchy about the base centre to the exact envelope."""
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


print("FIT", fit_hierarchy(root, 0.40, 2.20, 0.35))

# Verify world bounds after the fit.
ctx.view_layer.update()
pts = []
for ob in [root] + list(root.children):
    mw = ob.matrix_world
    pts.extend([mw @ v.co for v in ob.data.vertices])
print(
    "BBOX %.4f %.4f %.4f  minZ %.4f"
    % (
        max(p.x for p in pts) - min(p.x for p in pts),
        max(p.y for p in pts) - min(p.y for p in pts),
        max(p.z for p in pts) - min(p.z for p in pts),
        min(p.z for p in pts),
    )
)
print("TRIS", len(root.data.polygons), [len(b.data.polygons) for b in branches])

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

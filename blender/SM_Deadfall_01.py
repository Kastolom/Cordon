# -*- coding: utf-8 -*-
# SM_Deadfall_01 - dry fallen birch as a firewood source, 0.40 x 2.20 x 0.35 m
# The trunk is cut into six sections (Deadfall_Section_01..06) so the log gets
# shorter as the player saws chunks off. Branches belong to their sections.
import bpy, math, os, sys, random
from mathutils import Vector

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_Deadfall_01"
rng = random.Random(31)

for obj in list(bpy.data.objects):
    bpy.data.objects.remove(obj, do_unlink=True)
for block in (bpy.data.meshes, bpy.data.materials, bpy.data.cameras, bpy.data.lights, bpy.data.images, bpy.data.curves):
    for item in list(block):
        block.remove(item)

ctx = bpy.context
os.makedirs("blender", exist_ok=True)
os.makedirs("Models/fbx", exist_ok=True)
os.makedirs("Models/glb", exist_ok=True)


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
M_SPLIT = mat_pbr("Mat_SplitWood", (0.78, 0.68, 0.52), 0.0, 0.80)


def select_only(ob):
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    ctx.view_layer.objects.active = ob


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
    select_only(ob)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.mesh.quads_convert_to_tris(quad_method="BEAUTY", ngon_method="BEAUTY")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.01)
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.ops.object.shade_auto_smooth(angle=math.radians(40))


TRUNK_R = 0.135
TRUNK_LEN = 2.20
SECTIONS = 6
SEC_LEN = TRUNK_LEN / SECTIONS

# Root is an empty: hiding a section must not hide its neighbours.
root = bpy.data.objects.new(ASSET, None)
ctx.collection.objects.link(root)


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


def snow(name, center, size):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=10, radius=1.0, location=center)
    ob = ctx.object
    ob.name = name
    ob.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    ob.data.materials.append(M_SNOW)
    return ob


def section_index(y):
    i = int((y + TRUNK_LEN * 0.5) / SEC_LEN)
    return max(0, min(SECTIONS - 1, i))


# --- Six trunk sections ----------------------------------------------------
sections = []
for i in range(SECTIONS):
    yc = -TRUNK_LEN * 0.5 + SEC_LEN * (i + 0.5)

    bpy.ops.mesh.primitive_cylinder_add(
        vertices=24, radius=TRUNK_R, depth=SEC_LEN, location=(0.0, yc, TRUNK_R))
    seg = ctx.object
    seg.name = "seg_%d" % i
    seg.rotation_euler = (math.radians(90), 0.0, 0.0)
    select_only(seg)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

    seg.data.materials.append(M_WOOD)   # 0: bark side
    seg.data.materials.append(M_SPLIT)  # 1: saw cut
    for poly in seg.data.polygons:
        if abs(poly.normal.y) > 0.9:
            poly.material_index = 1

    # Broken ends only on the outer sections.
    if i == SECTIONS - 1:
        for v in seg.data.vertices:
            if v.co.y > SEC_LEN * 0.5 - 0.01:
                keep = rng.uniform(0.72, 0.98)
                v.co.x *= keep
                v.co.z = (v.co.z) * keep
                v.co.y += rng.uniform(-0.030, 0.004)
    if i == 0:
        for v in seg.data.vertices:
            if v.co.y < -SEC_LEN * 0.5 + 0.01:
                v.co.y += rng.uniform(-0.004, 0.030)

    sections.append(seg)

# --- Bark patches, assigned to their section -------------------------------
bark_specs = [
    ("bark_a", -0.55, 0.50, math.radians(115), math.radians(75)),
    ("bark_b", 0.35, 0.36, math.radians(60), math.radians(60)),
    ("bark_c", 0.90, 0.18, math.radians(140), math.radians(45)),
]
for name, y_center, y_len, angle, span in bark_specs:
    patch = bark_patch(name, y_center, y_len, angle, span, TRUNK_R + 0.003, M_BARK)
    idx = section_index(y_center)
    patch.parent = sections[idx]
    patch.matrix_parent_inverse = sections[idx].matrix_world.inverted()

# --- Snow on a few sections ------------------------------------------------
for i in (1, 2, 4):
    yc = -TRUNK_LEN * 0.5 + SEC_LEN * (i + 0.5)
    patch = snow("snow_%d" % i, (0.01, yc, TRUNK_R + 0.02),
                 (0.112, SEC_LEN * 0.42, 0.032))
    patch.parent = sections[i]
    patch.matrix_parent_inverse = sections[i].matrix_world.inverted()

# --- Branches, children of their sections ----------------------------------
def branch(name, base, direction, length, r0, r1, mat, parent):
    d = Vector(direction).normalized()
    quat = Vector((0.0, 0.0, 1.0)).rotation_difference(d)
    bpy.ops.mesh.primitive_cone_add(
        vertices=10, radius1=r0, radius2=r1, depth=length, location=(0.0, 0.0, 0.0))
    ob = ctx.object
    ob.name = name
    ob.rotation_euler = quat.to_euler()
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    for v in ob.data.vertices:
        v.co += d * (length * 0.5)
    ob.data.materials.append(mat)
    finalize(ob)

    ob.location = base
    ob.parent = parent
    ob.matrix_parent_inverse = parent.matrix_world.inverted()
    return ob


# --- Branches are created after the sections are joined -------------------

# --- Join each section, set its origin, parent it to the empty root --------
for i, seg in enumerate(sections):
    yc = -TRUNK_LEN * 0.5 + SEC_LEN * (i + 0.5)
    children = [c for c in list(seg.children)]
    parts = [seg] + children
    merged = join("Deadfall_Section_%02d" % (i + 1), parts)
    ctx.scene.cursor.location = (0.0, yc, TRUNK_R)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    merged.name = "Deadfall_Section_%02d" % (i + 1)
    merged.data.name = merged.name + "_mesh"
    dedupe_preserving_materials(merged)
    merged.parent = root
    merged.matrix_parent_inverse = root.matrix_world.inverted()

# Branches were parented to section meshes before the join; re-create the
# three of them under the merged sections so they survive the join cleanup.
branch_targets = [
    ("Deadfall_Branch_01", (0.085, -0.62, 0.195), (0.16, 0.92, 0.42), 0.40, 0.030, 0.013, -0.62),
    ("Deadfall_Branch_02", (-0.100, 0.08, 0.175), (-0.14, -0.90, 0.40), 0.34, 0.026, 0.011, 0.08),
    ("Deadfall_Branch_03", (0.110, 0.62, 0.180), (0.55, 0.55, 0.62), 0.20, 0.024, 0.010, 0.62),
]
for name, base, direction, length, r0, r1, y in branch_targets:
    parent = bpy.data.objects["Deadfall_Section_%02d" % (section_index(y) + 1)]
    branch(name, base, direction, length, r0, r1, M_WOOD, parent)


def mesh_descendants(root_ob):
    out = []
    stack = [root_ob]
    while stack:
        ob = stack.pop()
        stack.extend(ob.children)
        if ob.type == "MESH":
            out.append(ob)
    return out


def fit_hierarchy(root_ob, size_x, size_y, size_z):
    """Scale the whole hierarchy about the base centre to the exact envelope."""
    ctx.view_layer.update()
    objs = mesh_descendants(root_ob)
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

ctx.view_layer.update()
pts = []
for ob in mesh_descendants(root):
    mw = ob.matrix_world
    pts.extend([mw @ v.co for v in ob.data.vertices])
print("BBOX %.3f x %.3f x %.3f  minZ %.3f" % (
    max(p.x for p in pts) - min(p.x for p in pts),
    max(p.y for p in pts) - min(p.y for p in pts),
    max(p.z for p in pts) - min(p.z for p in pts),
    min(p.z for p in pts)))
print("SECTIONS", [o.name for o in root.children])

try:
    bpy.ops.file.pack_all()
except Exception as e:
    print("pack_all failed:", e)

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
print("BUILD OK", ASSET)

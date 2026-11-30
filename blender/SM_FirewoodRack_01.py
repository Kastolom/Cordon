# -*- coding: utf-8 -*-
# SM_FirewoodRack_01 - firewood rack with shed roof, logs and a chopping stump
# 1.60 x 0.55 x 1.40 m. Origin at the centre of the base (0,0,0). Front faces -Y.
# SM_FirewoodRack_Log_01..08 are separate child meshes with their pivots at log centres.
import bpy, math, os, sys
from mathutils import Matrix, Vector

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_FirewoodRack_01"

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


M_WOOD = mat_pbr("Mat_RoughWood", (0.45, 0.36, 0.24), 0.0, 0.85)
M_BARK = mat_pbr("Mat_BirchBark", (0.70, 0.68, 0.62), 0.0, 0.85)
M_STEEL = mat_pbr("Mat_ForgedSteel", (0.23, 0.23, 0.24), 0.90, 0.45)
M_SPLIT = mat_pbr("Mat_SplitWood", (0.78, 0.68, 0.52), 0.0, 0.80)


def box(name, center, size, mat, rot_x=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
    ob = ctx.object
    ob.name = name
    ob.dimensions = size
    if rot_x:
        ob.rotation_euler = (math.radians(rot_x), 0.0, 0.0)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.materials.append(mat)
    return ob


def cyl(name, center, radius, depth, mat, axis="Z", verts=12):
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=verts, radius=radius, depth=depth, location=center
    )
    ob = ctx.object
    ob.name = name
    if axis == "Y":
        ob.rotation_euler = (math.radians(90), 0.0, 0.0)
    elif axis == "X":
        ob.rotation_euler = (0.0, math.radians(90), 0.0)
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


FRAME_L, FRAME_R = -0.80, 0.33
parts = []

# Four posts: the front pair is taller so the shed roof keeps its 15 degrees.
for x in (FRAME_L, FRAME_R):
    parts.append(box("post_front_%.2f" % x, (x, -0.22, 0.680), (0.060, 0.060, 1.360), M_WOOD))
    parts.append(box("post_back_%.2f" % x, (x, 0.22, 0.626), (0.060, 0.060, 1.252), M_WOOD))

# Two horizontal beams carry the roof: the rear one sits against the wall,
# the front one rests on the front posts. They span the rack frame only,
# stopping at the right post where the chopping stump begins.
BEAM_X = (FRAME_L + FRAME_R) * 0.5
BEAM_LEN = abs(FRAME_R - FRAME_L) + 0.07
parts.append(box("beam_back", (BEAM_X, 0.200, 1.225), (BEAM_LEN, 0.060, 0.060), M_WOOD))
parts.append(box("beam_front", (BEAM_X, -0.200, 1.332), (BEAM_LEN, 0.060, 0.060), M_WOOD))

# Two rails per level: the logs lie across both, no cantilevered ends.
for i, z in enumerate((0.25, 0.50, 0.75, 1.00)):
    for sy, side in ((-1, "f"), (1, "b")):
        parts.append(cyl(
            "rail_%d_%s" % (i, side),
            ((FRAME_L + FRAME_R) * 0.5, sy * 0.17, z),
            0.018, abs(FRAME_R - FRAME_L), M_WOOD, axis="X", verts=10,
        ))

# Shed roof: boards run down the slope and rest on both beams. They cover the
# rack frame; the chopping stump stays outside under the open sky.
for i in range(8):
    x = BEAM_X - 0.553 + i * 0.158
    parts.append(box("roof_%d" % i, (x, 0.0, 1.316),
                     (0.158, 0.560, 0.020), M_WOOD, rot_x=-15.0))

# Nails at the rail ends.
for i, z in enumerate((0.25, 0.50, 0.75, 1.00)):
    for x in (FRAME_L, FRAME_R):
        for sy in (-1, 1):
            parts.append(cyl("nail_%d_%.2f_%d" % (i, x, sy), (x, sy * 0.17, z),
                             0.008, 0.014, M_STEEL, axis="X", verts=8))

# Chopping stump at the right end.
parts.append(cyl("stump", (0.58, 0.02, 0.125), 0.150, 0.250, M_WOOD, verts=16))

root = join(ASSET, parts)
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
root.name = ASSET
root.data.name = ASSET + "_mesh"

# The stump top is a sawn face, brighter than the bark: split-wood material.
root.data.materials.append(M_SPLIT)
split_index = len(root.data.materials) - 1
for poly in root.data.polygons:
    if (poly.normal.z > 0.9 and poly.center.z < 0.4
            and abs(poly.center.x - 0.58) < 0.17
            and abs(poly.center.y - 0.02) < 0.17):
        poly.material_index = split_index

dedupe_preserving_materials(root)
assert_material_slots(root, {"Mat_RoughWood", "Mat_ForgedSteel", "Mat_SplitWood"})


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

# --- Eight logs as separate children --------------------------------------
logs = []
log_specs = [
    (-0.660, 0.0, 0.330, 0.062),
    (-0.360, 0.0, 0.334, 0.066),
    (-0.060, 0.0, 0.328, 0.060),
    (0.240, 0.0, 0.332, 0.064),
    (-0.520, 0.0, 0.578, 0.060),
    (-0.200, 0.0, 0.584, 0.066),
    (0.120, 0.0, 0.580, 0.062),
    (-0.340, 0.0, 0.826, 0.058),
]
for i, (x, y, z, r) in enumerate(log_specs):
    # The logs on the rack are split: half-round with a flat split face on top.
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=14, radius=r, depth=0.460, location=(x, y, z))
    log = ctx.object
    log.name = "SM_FirewoodRack_Log_%02d" % (i + 1)
    log.data.name = log.name + "_mesh"
    log.rotation_euler = (math.radians(90), 0.0, 0.0)
    bpy.ops.object.select_all(action="DESELECT")
    log.select_set(True)
    ctx.view_layer.objects.active = log
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

    log.data.materials.append(M_BARK)   # 0: bark on the round side
    log.data.materials.append(M_SPLIT)  # 1: split face and sawn ends

    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.bisect(
        plane_co=(x, y, z), plane_no=(0.0, 0.0, 1.0),
        clear_outer=True, use_fill=True)
    bpy.ops.object.mode_set(mode="OBJECT")

    for poly in log.data.polygons:
        wood = poly.normal.z > 0.9 or abs(poly.normal.y) > 0.9
        poly.material_index = 1 if wood else 0

    finalize(log)
    log.parent = root
    log.matrix_parent_inverse = root.matrix_world.inverted()
    logs.append(log)

for log in logs:
    dedupe_preserving_materials(log)
    assert_material_slots(log, {"Mat_BirchBark", "Mat_SplitWood"})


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


print("FIT", fit_hierarchy(root, 1.60, 0.55, 1.40))

ctx.view_layer.update()
pts = []
for ob in [root] + descendants(root):
    mw = ob.matrix_world
    pts.extend([mw @ v.co for v in ob.data.vertices])
print(
    "BBOX %.4f %.4f %.4f  minZ %.4f  tris %d + logs %d"
    % (
        max(p.x for p in pts) - min(p.x for p in pts),
        max(p.y for p in pts) - min(p.y for p in pts),
        max(p.z for p in pts) - min(p.z for p in pts),
        min(p.z for p in pts),
        len(root.data.polygons),
        sum(len(log.data.polygons) for log in logs),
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

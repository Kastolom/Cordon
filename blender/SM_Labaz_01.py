# -*- coding: utf-8 -*-
# SM_Labaz_01 - raised storage hut on four stilts with a lean-to roof and ladder.
# 3.40 x 3.85 x 4.14 m overall, origin at the centre of the base. Door and ladder are children.
# The cabin is 2.2 m deep and 2.15 m high with a 1.05 m doorway, so the player can walk inside.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_Labaz_01"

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
    bs = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bs.inputs["Base Color"].default_value = (rgb[0], rgb[1], rgb[2], 1.0)
    bs.inputs["Metallic"].default_value = metallic
    bs.inputs["Roughness"].default_value = rough
    mat.diffuse_color = (rgb[0], rgb[1], rgb[2], 1.0)
    mat.roughness = rough
    return mat


M_OLD = mat_pbr("Mat_WeatheredWood", (0.22, 0.20, 0.16), 0.0, 0.85)
M_DECK = mat_pbr("Mat_RoughWood", (0.28, 0.19, 0.10), 0.0, 0.80)
M_SNOW = mat_pbr("Mat_Snow", (0.82, 0.86, 0.90), 0.0, 0.55)


def box(name, center, size, mat, bevel=0.0, rot=(0.0, 0.0, 0.0)):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center, rotation=rot)
    ob = ctx.object
    ob.name = name
    ob.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0.0:
        bpy.ops.object.modifier_add(type="BEVEL")
        mod = ob.modifiers[-1]
        mod.width = bevel
        mod.segments = 2
        bpy.ops.object.modifier_apply(modifier=mod.name)
    if any(abs(a) > 1e-6 for a in rot):
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    ob.data.materials.append(mat)
    return ob


def cyl(name, center, radius, depth, mat, verts=12, rot=(0.0, 0.0, 0.0)):
    bpy.ops.mesh.primitive_cylinder_add(
        radius=radius, depth=depth, location=center, rotation=rot, vertices=verts)
    ob = ctx.object
    ob.name = name
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.materials.append(mat)
    return ob


def join(parts, name):
    bpy.ops.object.select_all(action="DESELECT")
    for ob in parts:
        ob.select_set(True)
    ctx.view_layer.objects.active = parts[0]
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
    bpy.ops.object.shade_auto_smooth(angle=math.radians(38))


def parent_to(child, parent, pivot):
    bpy.ops.object.select_all(action="DESELECT")
    child.select_set(True)
    ctx.view_layer.objects.active = child
    ctx.scene.cursor.location = pivot
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    child.parent = parent
    child.matrix_parent_inverse = parent.matrix_world.inverted()


parts = []

# Deck, joists and four stilts with diagonal braces.
parts.append(box("deck", (0.0, 0.60, 1.61), (3.20, 3.60, 0.12), M_DECK, 0.02))
parts.append(box("deck_rim_f", (0.0, -1.16, 1.56), (3.22, 0.08, 0.14), M_OLD, 0.01))
parts.append(box("deck_rim_b", (0.0, 2.36, 1.56), (3.22, 0.08, 0.14), M_OLD, 0.01))
for sx in (-1.0, 1.0):
    for sy, y in ((-1.0, -0.92), (1.0, 2.16)):
        x = sx * 1.30
        parts.append(cyl("stilt_%.1f_%.1f" % (sx, sy), (x, y, 0.78),
                         0.09, 1.56, M_OLD, 12))
        parts.append(box("foot_%.1f_%.1f" % (sx, sy), (x, y, 0.05),
                         (0.26, 0.26, 0.10), M_OLD, 0.02))
        parts.append(box("brace_%.1f_%.1f" % (sx, sy), (x, y, 0.55),
                         (0.075, 0.075, 1.30), M_OLD, 0.01,
                         (math.radians(28.0 * sy), 0.0, 0.0)))

# Cabin shell: weathered plank walls with a wide door opening in the front.
parts.append(box("wall_front_l", (-0.9625, -0.10, 2.745), (0.875, 0.10, 2.15), M_OLD, 0.01))
parts.append(box("wall_front_r", (0.9625, -0.10, 2.745), (0.875, 0.10, 2.15), M_OLD, 0.01))
parts.append(box("wall_front_top", (0.0, -0.10, 3.81), (2.80, 0.10, 0.02), M_OLD, 0.01))
parts.append(box("wall_back", (0.0, 2.10, 2.745), (2.80, 0.10, 2.15), M_OLD, 0.01))
for sx in (-1.40, 1.40):
    parts.append(box("wall_side_%.2f" % sx, (sx, 1.00, 2.745),
                     (0.10, 2.20, 2.15), M_OLD, 0.01))
parts.append(box("cabin_floor", (0.0, 1.00, 1.68), (2.74, 2.10, 0.04), M_DECK, 0.01))

# Lean-to roof with an overhang and snow.
parts.append(box("roof", (0.0, 1.00, 3.92), (3.40, 3.00, 0.08), M_DECK, 0.02,
                 (math.radians(-4.0), 0.0, 0.0)))
parts.append(box("roof_snow", (0.0, 1.00, 3.98), (3.36, 2.96, 0.05), M_SNOW, 0.02,
                 (math.radians(-4.0), 0.0, 0.0)))
for sx in (-1.0, 1.0):
    parts.append(box("roof_beam_%.1f" % sx, (sx * 1.30, 1.00, 3.90),
                     (0.08, 2.90, 0.10), M_OLD, 0.01))

# Deck railing with a gap at the ladder and a wide opening at the door.
parts.append(box("rail_l", (-1.075, -1.20, 2.12), (1.05, 0.06, 0.06), M_OLD, 0.01))
parts.append(box("rail_r", (1.075, -1.20, 2.12), (1.05, 0.06, 0.06), M_OLD, 0.01))
for sx in (-1.60, 1.60):
    parts.append(box("rail_side_%.1f" % sx, (sx, -0.60, 2.12),
                     (0.06, 1.10, 0.06), M_OLD, 0.01))
for x in (-1.60, -1.075, 1.075, 1.60):
    parts.append(box("rail_post_%.2f" % x, (x, -1.20, 1.96),
                     (0.06, 0.06, 0.34), M_OLD, 0.01))

root = join(parts, ASSET)

# ---------------------------------------------------------------- the door
door_parts = []
door_parts.append(box("door_panel", (0.0, -0.055, 2.73),
                      (1.00, 0.05, 2.05), M_DECK, 0.01))
for i, x in enumerate((-0.31, 0.0, 0.31)):
    door_parts.append(box("door_plank_%d" % i, (x, -0.085, 2.73),
                          (0.29, 0.02, 1.97), M_OLD, 0.005))
door_parts.append(box("door_brace", (0.0, -0.10, 2.73),
                      (0.045, 0.02, 1.85), M_OLD, 0.004,
                      (0.0, math.radians(32.0), 0.0)))
for z in (2.05, 3.45):
    door_parts.append(box("door_hinge_%.2f" % z, (-0.50, -0.06, z),
                          (0.08, 0.06, 0.05), M_OLD, 0.004))
door_parts.append(box("door_handle", (0.42, -0.11, 2.65),
                      (0.05, 0.04, 0.10), M_OLD, 0.004))
door = join(door_parts, "Labaz_Door")
parent_to(door, root, (-0.50, -0.05, 1.70))

# ---------------------------------------------------------------- the ladder
ladder_parts = []
for sx in (-0.24, 0.24):
    ladder_parts.append(box("ladder_rail_%.2f" % sx, (sx, -1.32, 0.86),
                            (0.06, 0.07, 1.70), M_OLD, 0.01))
for i in range(6):
    z = 0.18 + i * 0.28
    ladder_parts.append(box("rung_%d" % i, (0.0, -1.32, z),
                            (0.50, 0.06, 0.06), M_OLD, 0.01))
ladder = join(ladder_parts, "Labaz_Ladder")
parent_to(ladder, root, (0.0, -1.32, 0.02))

# Root origin at the centre of the base.
bpy.ops.object.select_all(action="DESELECT")
root.select_set(True)
ctx.view_layer.objects.active = root
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
root.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

finalize(root)
finalize(door)
finalize(ladder)
dedupe_preserving_materials(root)
dedupe_preserving_materials(door)
dedupe_preserving_materials(ladder)
assert_material_slots(root, {"Mat_WeatheredWood", "Mat_RoughWood", "Mat_Snow"})
assert_material_slots(door, {"Mat_WeatheredWood", "Mat_RoughWood"})
assert_material_slots(ladder, {"Mat_WeatheredWood"})

bpy.context.view_layer.update()
xmin = ymin = zmin = 999.0
xmax = ymax = zmax = -999.0
tris = 0
for ob in (root, door, ladder):
    for v in ob.data.vertices:
        w = ob.matrix_world @ v.co
        xmin, xmax = min(xmin, w.x), max(xmax, w.x)
        ymin, ymax = min(ymin, w.y), max(ymax, w.y)
        zmin, zmax = min(zmin, w.z), max(zmax, w.z)
    tris += len(ob.data.polygons)
print(
    "BBOX %.3f %.3f %.3f  minZ %.3f  tris %d  children %s"
    % (xmax - xmin, ymax - ymin, zmax - zmin, zmin, tris,
       [c.name for c in root.children])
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

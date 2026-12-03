# -*- coding: utf-8 -*-
# SM_FireTower_01 - 22 m fire lookout tower with five switchback flights and a cabin.
# 7.00 x 7.00 x 22.16 m with the external stairs, origin at the centre of the base.
# Children: Tower_CabinDoor (hinged cabin door), Tower_Stairs (flights and landings).
import bpy, math, os, sys
from mathutils import Vector

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_FireTower_01"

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


M_STEEL = mat_pbr("Mat_RustedStructuralSteel", (0.28, 0.17, 0.09), 0.70, 0.65)
M_WOOD = mat_pbr("Mat_AgedWood", (0.18, 0.12, 0.07), 0.0, 0.75)
M_ROOF = mat_pbr("Mat_CorrugatedMetal", (0.30, 0.32, 0.33), 0.70, 0.55)
M_GLASS = mat_pbr("Mat_ClearGlass", (0.55, 0.65, 0.70), 0.0, 0.10)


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


def beam(name, p1, p2, width, mat, bevel=0.0):
    p1 = Vector(p1)
    p2 = Vector(p2)
    d = p2 - p1
    if d.length < 1e-5:
        return None
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(p1 + p2) * 0.5)
    ob = ctx.object
    ob.name = name
    ob.dimensions = (width, width, d.length)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    ob.rotation_mode = "QUATERNION"
    ob.rotation_quaternion = d.to_track_quat("Z", "Y")
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    if bevel > 0.0:
        bpy.ops.object.modifier_add(type="BEVEL")
        mod = ob.modifiers[-1]
        mod.width = bevel
        mod.segments = 1
        bpy.ops.object.modifier_apply(modifier=mod.name)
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
    parts = [p for p in parts if p is not None]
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


# ------------------------------------------------------------ truss and legs
parts = []
base = 1.90
top = 1.35
height = 19.0


def corners(z):
    t = z / height
    h = base + (top - base) * t
    return [Vector((-h, -h, z)), Vector((h, -h, z)),
            Vector((h, h, z)), Vector((-h, h, z))]


for i in range(4):
    p0 = corners(0.0)[i]
    p1 = corners(height)[i]
    parts.append(beam("leg_%d" % i, p0, p1, 0.16, M_STEEL, 0.01))

for level in range(2, 20, 2):
    z = level
    c = corners(z)
    c0 = corners(z - 2.0)
    for i in range(4):
        a = c[i]
        b = c[(i + 1) % 4]
        parts.append(beam("ring_%d_%d" % (level, i), a, b, 0.09, M_STEEL))
        # X-bracing on each face between adjacent levels.
        parts.append(beam("brace_a_%d_%d" % (level, i), c0[i], b, 0.06, M_STEEL))
        parts.append(beam("brace_b_%d_%d" % (level, i), c0[(i + 1) % 4], a, 0.06, M_STEEL))

# ------------------------------------------------------------ stairs
flights = [
    (Vector((-2.0, -2.8, 0.0)), Vector((2.0, -2.8, 3.8))),
    (Vector((2.8, -2.0, 3.8)), Vector((2.8, 2.0, 7.6))),
    (Vector((2.0, 2.8, 7.6)), Vector((-2.0, 2.8, 11.4))),
    (Vector((-2.8, 2.0, 11.4)), Vector((-2.8, -2.0, 15.2))),
    (Vector((-2.0, -2.8, 15.2)), Vector((2.0, -2.8, 19.0))),
]

stairs_parts = []
for f, (p0, p1) in enumerate(flights):
    d = p1 - p0
    yaw = math.atan2(d.x, d.y)
    steps = 24
    for i in range(steps):
        t = (i + 0.5) / steps
        c = p0.lerp(p1, t)
        stairs_parts.append(box(
            "step_%d_%d" % (f, i), (c.x, c.y, c.z),
            (0.95, 0.26, 0.16), M_WOOD, 0.008, (0.0, 0.0, yaw)))
    # Stringers under the flight.
    for side in (-0.48, 0.48):
        off = Vector((math.cos(yaw) * side, -math.sin(yaw) * side, 0.0))
        stairs_parts.append(beam("string_%d_%.1f" % (f, side),
                                 p0 + off + Vector((0, 0, -0.08)),
                                 p1 + off + Vector((0, 0, -0.08)), 0.07, M_STEEL))
    # Outer handrail: posts and a sloped rail.
    for i in range(0, steps + 1, 4):
        t = i / steps
        c = p0.lerp(p1, t)
        off = Vector((math.cos(yaw) * 0.50, -math.sin(yaw) * 0.50, 0.0))
        stairs_parts.append(box("post_%d_%d" % (f, i),
                                (c.x + off.x, c.y + off.y, c.z + 0.55),
                                (0.05, 0.05, 1.00), M_STEEL, 0.005))
    off = Vector((math.cos(yaw) * 0.50, -math.sin(yaw) * 0.50, 0.0))
    stairs_parts.append(beam("hand_%d" % f,
                             p0 + off + Vector((0, 0, 1.05)),
                             p1 + off + Vector((0, 0, 1.05)), 0.06, M_STEEL))
    # Corner landing at the top of the flight.
    stairs_parts.append(box("landing_%d" % f,
                            (p1.x, p1.y, p1.z - 0.05),
                            (1.40, 1.40, 0.10), M_WOOD, 0.01))

stairs = join(stairs_parts, "Tower_Stairs")

# ------------------------------------------------------------ top deck and cabin
parts.append(box("deck", (0.0, 0.0, 18.96), (4.80, 4.80, 0.10), M_WOOD, 0.02))
parts.append(box("deck_rim", (0.0, -2.40, 18.90), (4.84, 0.08, 0.14), M_STEEL, 0.01))
for sx in (-1.0, 1.0):
    for sy in (-1.0, 1.0):
        parts.append(beam("deck_brace_%.1f_%.1f" % (sx, sy),
                          (sx * 1.60, sy * 1.60, 17.2),
                          (sx * 1.90, sy * 1.90, 18.9), 0.08, M_STEEL))

# Cabin walls with a door opening in the front.
parts.append(box("cab_front_l", (-1.05, -1.50, 20.20), (0.90, 0.10, 2.40), M_WOOD, 0.01))
parts.append(box("cab_front_r", (1.00, -1.50, 20.20), (1.00, 0.10, 2.40), M_WOOD, 0.01))
parts.append(box("cab_front_top", (0.0, -1.50, 21.32), (3.00, 0.10, 0.16), M_WOOD, 0.01))
parts.append(box("cab_back", (0.0, 1.50, 20.20), (3.00, 0.10, 2.40), M_WOOD, 0.01))
for sx in (-1.50, 1.50):
    parts.append(box("cab_side_%.1f" % sx, (sx, 0.0, 20.20),
                     (0.10, 3.00, 2.40), M_WOOD, 0.01))
parts.append(box("cab_floor", (0.0, 0.0, 19.03), (2.90, 2.90, 0.06), M_WOOD, 0.01))

# Windows: two on the front, one on each side, one at the back.
for x, z, w, h in ((-0.70, 20.65, 0.60, 0.55), (0.70, 20.65, 0.60, 0.55)):
    parts.append(box("win_f_%.1f" % x, (x, -1.56, z), (w, 0.03, h), M_GLASS))
for sx in (-1.56, 1.56):
    parts.append(box("win_s_%.1f" % sx, (sx, 0.0, 20.65), (0.03, 0.75, 0.55), M_GLASS))
parts.append(box("win_b", (0.0, 1.56, 20.65), (0.75, 0.03, 0.55), M_GLASS))

# Roof: a low corrugated pyramid with an overhang.
for sx in (-1.0, 1.0):
    for sy in (-1.0, 1.0):
        parts.append(beam("roof_seam_%.1f_%.1f" % (sx, sy),
                          (sx * 1.70, sy * 1.70, 21.48),
                          (0.0, 0.0, 22.0), 0.12, M_ROOF))
parts.append(box("roof_ridge", (0.0, 0.0, 21.98), (0.30, 0.30, 0.10), M_ROOF, 0.02))

# Balcony rail with an opening at the stair entry (front-right corner).
parts.append(box("bal_rail_l", (-2.40, 0.0, 19.55), (0.06, 4.80, 0.06), M_STEEL))
parts.append(box("bal_rail_r", (2.40, 0.60, 19.55), (0.06, 3.60, 0.06), M_STEEL))
parts.append(box("bal_rail_b", (0.0, 2.40, 19.55), (4.80, 0.06, 0.06), M_STEEL))
parts.append(box("bal_rail_f", (-1.00, -2.40, 19.55), (2.80, 0.06, 0.06), M_STEEL))
for sx in (-1.0, 1.0):
    for sy in (-1.0, 1.0):
        if sx > 0.0 and sy < 0.0:
            continue
        parts.append(box("bal_post_%.1f_%.1f" % (sx, sy),
                         (sx * 2.36, sy * 2.36, 19.32),
                         (0.07, 0.07, 0.60), M_STEEL))

root = join(parts, ASSET)

# ------------------------------------------------------------ cabin door
door_parts = []
door_parts.append(box("door_panel", (0.0, -1.565, 20.18),
                      (0.90, 0.06, 1.90), M_WOOD, 0.01))
for i, x in enumerate((-0.28, 0.0, 0.28)):
    door_parts.append(box("door_plank_%d" % i, (x, -1.60, 20.18),
                          (0.26, 0.02, 1.84), M_WOOD, 0.005))
door_parts.append(box("door_handle", (0.34, -1.615, 20.10),
                      (0.05, 0.04, 0.12), M_STEEL, 0.005))
for z in (19.50, 20.85):
    door_parts.append(box("door_hinge_%.2f" % z, (0.44, -1.575, z),
                          (0.08, 0.06, 0.07), M_STEEL, 0.005))
door = join(door_parts, "Tower_CabinDoor")
parent_to(door, root, (0.45, -1.565, 19.23))

# ------------------------------------------------------------ origin and export
bpy.ops.object.select_all(action="DESELECT")
root.select_set(True)
ctx.view_layer.objects.active = root
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
root.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

# The stair assembly is a child of the tower root.
stairs.parent = root
stairs.matrix_parent_inverse = root.matrix_world.inverted()

finalize(root)
finalize(door)
finalize(stairs)
dedupe_preserving_materials(root)
dedupe_preserving_materials(door)
dedupe_preserving_materials(stairs)
assert_material_slots(root, {"Mat_RustedStructuralSteel", "Mat_AgedWood",
                             "Mat_CorrugatedMetal", "Mat_ClearGlass"})
assert_material_slots(door, {"Mat_AgedWood", "Mat_RustedStructuralSteel"})
assert_material_slots(stairs, {"Mat_AgedWood", "Mat_RustedStructuralSteel"})

bpy.context.view_layer.update()
xmin = ymin = zmin = 999.0
xmax = ymax = zmax = -999.0
tris = 0
for ob in (root, door, stairs):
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

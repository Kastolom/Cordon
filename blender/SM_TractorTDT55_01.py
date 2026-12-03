# -*- coding: utf-8 -*-
# SM_TractorTDT55_01 - abandoned tracked logging tractor TDT-55.
# 2.35 x 5.8 x 2.55 m, origin at the centre of the base, nose towards -Y.
# Children: Tractor_Hood (hinged at the front), Tractor_Door (cab door).
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_TractorTDT55_01"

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


M_PAINT = mat_pbr("Mat_FadedOrangePaint", (0.45, 0.20, 0.075), 0.25, 0.65)
M_IRON = mat_pbr("Mat_GreasyIron", (0.075, 0.075, 0.07), 0.80, 0.65)
M_MUD = mat_pbr("Mat_MudSnow", (0.14, 0.13, 0.11), 0.0, 0.85)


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


def cyl(name, center, radius, depth, mat, verts=16, rot=(0.0, 0.0, 0.0)):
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


# ------------------------------------------------------------ running gear
parts = []
for sx, tag in ((-1.0, "l"), (1.0, "r")):
    x = sx * 0.90
    # Track frame and mud-caked outer band.
    parts.append(box("track_%s" % tag, (x, 0.0, 0.43),
                     (0.55, 4.60, 0.62), M_IRON, 0.08))
    parts.append(box("mud_%s" % tag, (sx * 1.185, 0.0, 0.36),
                     (0.04, 4.40, 0.42), M_MUD, 0.01))
    parts.append(box("fender_%s" % tag, (x, 0.0, 0.875),
                     (0.64, 4.68, 0.06), M_PAINT, 0.015))
    parts.append(box("fender_lip_%s" % tag, (sx * 1.21, 0.0, 0.86),
                     (0.03, 4.68, 0.12), M_IRON, 0.01))

    # Road wheels, idler and drive sprocket.
    for i, y in enumerate((-1.70, -0.85, 0.0, 0.85, 1.70)):
        parts.append(cyl("wheel_%s_%d" % (tag, i), (x, y, 0.36),
                         0.225, 0.58, M_IRON, 16, (0.0, math.radians(90.0), 0.0)))
    parts.append(cyl("sprocket_%s" % tag, (x, 2.02, 0.47), 0.33, 0.56,
                     M_IRON, 16, (0.0, math.radians(90.0), 0.0)))
    parts.append(cyl("idler_%s" % tag, (x, -2.02, 0.42), 0.28, 0.56,
                     M_IRON, 16, (0.0, math.radians(90.0), 0.0)))

    # Tread bars top and bottom.
    for i, y in enumerate((-1.9, -1.2, -0.5, 0.2, 0.9, 1.6)):
        parts.append(box("tread_top_%s_%d" % (tag, i), (x, y, 0.775),
                         (0.60, 0.16, 0.05), M_MUD, 0.01))
        parts.append(box("tread_bot_%s_%d" % (tag, i), (x, y, 0.075),
                         (0.60, 0.16, 0.05), M_MUD, 0.01))
    for y in (-2.32, 2.32):
        parts.append(box("tread_end_%s_%.1f" % (tag, y), (x, y, 0.42),
                         (0.60, 0.05, 0.44), M_MUD, 0.01))

# Chassis and engine bay.
parts.append(box("chassis", (0.0, 0.10, 0.92), (1.55, 4.10, 0.34), M_IRON, 0.03))
parts.append(box("belly", (0.0, 0.10, 0.73), (1.25, 3.80, 0.20), M_MUD, 0.03))
parts.append(box("fuel_tank", (0.0, 0.32, 1.20), (1.30, 0.55, 0.38), M_PAINT, 0.03))
parts.append(box("rear_bumper", (0.0, 2.68, 0.78), (1.60, 0.18, 0.24), M_IRON, 0.02))

# ------------------------------------------------------------ cab
parts.append(box("cab_body", (0.0, 1.20, 1.62), (1.36, 1.24, 0.72), M_PAINT, 0.04))
parts.append(box("cab_roof", (0.0, 1.20, 2.24), (1.52, 1.42, 0.08), M_PAINT, 0.03))
for sx in (-0.665, 0.665):
    for y in (0.60, 1.80):
        parts.append(box("pillar_%.1f_%.1f" % (sx, y), (sx, y, 1.92),
                         (0.07, 0.07, 0.58), M_PAINT, 0.01))
# Dark glazing: front, back and the fixed left window.
parts.append(box("glass_front", (0.0, 0.595, 1.93), (1.18, 0.02, 0.50), M_IRON))
parts.append(box("glass_back", (0.0, 1.805, 1.93), (1.18, 0.02, 0.50), M_IRON))
parts.append(box("glass_left", (-0.675, 1.20, 1.93), (0.02, 1.02, 0.50), M_IRON))
parts.append(box("cab_sill", (0.0, 1.20, 1.29), (1.36, 1.24, 0.10), M_IRON, 0.02))

# ROPS frame over the roof.
for sx in (-0.66, 0.66):
    for y in (0.62, 1.78):
        parts.append(box("rops_post_%.1f_%.1f" % (sx, y), (sx, y, 2.40),
                         (0.06, 0.06, 0.30), M_IRON, 0.008))
parts.append(box("rops_top", (0.0, 1.20, 2.52), (1.38, 1.26, 0.05), M_IRON, 0.01))

# Steps and grab rail on the right.
for i, z in enumerate((0.52, 0.88)):
    parts.append(box("step_%d" % i, (0.78, 0.42, z), (0.26, 0.42, 0.05), M_IRON, 0.01))
parts.append(cyl("grab_rail", (0.74, 0.42, 1.55), 0.022, 1.10, M_IRON, 8,
                 (0.0, math.radians(90.0), 0.0)))

# ------------------------------------------------------------ rear logging arch
for sx in (-0.55, 0.55):
    parts.append(box("arch_post_%.2f" % sx, (sx, 2.45, 1.80),
                     (0.12, 0.14, 1.30), M_IRON, 0.01,
                     (math.radians(-8.0), 0.0, 0.0)))
parts.append(box("arch_top", (0.0, 2.58, 2.40), (1.22, 0.14, 0.14), M_IRON, 0.015))
parts.append(cyl("winch_drum", (0.0, 2.20, 1.12), 0.16, 0.62, M_IRON, 16,
                 (0.0, math.radians(90.0), 0.0)))
parts.append(box("winch_frame", (0.0, 2.20, 0.95), (0.80, 0.34, 0.22), M_IRON, 0.02))
parts.append(cyl("winch_cable", (0.0, 2.62, 1.05), 0.022, 0.70, M_IRON, 8,
                 (0.0, math.radians(90.0), 0.0)))
parts.append(box("fairlead", (0.0, 2.86, 1.02), (0.30, 0.10, 0.18), M_IRON, 0.02))
parts.append(box("hitch", (0.0, 2.92, 0.62), (0.22, 0.18, 0.18), M_IRON, 0.02))

# ------------------------------------------------------------ front blade
parts.append(box("blade_center", (0.0, -2.88, 0.46), (0.96, 0.10, 0.70), M_IRON, 0.02))
for sx in (-1.0, 1.0):
    parts.append(box("blade_wing_%.1f" % sx, (sx * 0.70, -2.72, 0.46),
                     (0.78, 0.10, 0.70), M_IRON, 0.02,
                     (0.0, 0.0, math.radians(sx * -22.0))))
parts.append(box("blade_top", (0.0, -2.85, 0.82), (2.30, 0.16, 0.06), M_IRON, 0.01))
parts.append(box("blade_edge", (0.0, -2.88, 0.14), (2.20, 0.12, 0.08), M_MUD, 0.01))
for sx in (-1.0, 1.0):
    parts.append(box("push_arm_%.1f" % sx, (sx * 0.46, -2.08, 0.62),
                     (0.09, 1.45, 0.09), M_IRON, 0.01))
    parts.append(cyl("blade_ram_%.1f" % sx, (sx * 0.36, -1.80, 1.15),
                     0.045, 1.10, M_IRON, 10,
                     (math.radians(62.0), 0.0, 0.0)))

root = join(parts, ASSET)

# ------------------------------------------------------------ hood (child)
hood_parts = []
hood_parts.append(box("hood_body", (0.0, -1.15, 1.36),
                      (1.26, 1.90, 0.70), M_PAINT, 0.04))
hood_parts.append(box("hood_top", (0.0, -1.15, 1.73),
                      (1.10, 1.70, 0.10), M_PAINT, 0.03))
hood_parts.append(box("grille", (0.0, -2.115, 1.33),
                      (1.06, 0.05, 0.50), M_IRON, 0.01))
for i in range(5):
    x = -0.36 + i * 0.18
    hood_parts.append(box("grille_bar_%d" % i, (x, -2.145, 1.33),
                          (0.035, 0.03, 0.44), M_IRON, 0.004))
hood_parts.append(cyl("radiator_cap", (0.0, -2.10, 1.74), 0.065, 0.05, M_IRON, 10))
for sx in (-1.0, 1.0):
    hood_parts.append(cyl("headlight_%.1f" % sx, (sx * 0.44, -2.16, 1.48),
                          0.085, 0.06, M_IRON, 12,
                          (math.radians(90.0), 0.0, 0.0)))
    hood_parts.append(cyl("headlight_lens_%.1f" % sx, (sx * 0.44, -2.19, 1.48),
                          0.07, 0.01, M_MUD, 12,
                          (math.radians(90.0), 0.0, 0.0)))
hood_parts.append(cyl("exhaust", (0.48, -1.82, 2.00), 0.045, 0.55, M_IRON, 10))
hood_parts.append(cyl("exhaust_cap", (0.48, -1.82, 2.29), 0.075, 0.04, M_IRON, 10))
hood_parts.append(cyl("air_filter", (0.62, -0.55, 1.66), 0.10, 0.36, M_IRON, 12,
                      (math.radians(90.0), 0.0, 0.0)))
hood = join(hood_parts, "Tractor_Hood")
parent_to(hood, root, (0.0, -2.10, 1.02))

# ------------------------------------------------------------ cab door (child)
door_parts = []
door_parts.append(box("door_panel", (0.705, 1.05, 1.60),
                      (0.035, 0.52, 0.66), M_PAINT, 0.015))
door_parts.append(box("door_window", (0.725, 1.05, 1.90),
                      (0.02, 0.40, 0.38), M_IRON))
door_parts.append(box("door_handle", (0.735, 0.83, 1.58),
                      (0.03, 0.10, 0.035), M_IRON, 0.005))
door_parts.append(box("door_hinge_up", (0.705, 0.80, 1.82),
                      (0.05, 0.07, 0.12), M_IRON, 0.005))
door_parts.append(box("door_hinge_low", (0.705, 0.80, 1.30),
                      (0.05, 0.07, 0.12), M_IRON, 0.005))
door = join(door_parts, "Tractor_Door")
parent_to(door, root, (0.705, 0.78, 1.25))

# Root origin at the centre of the base.
bpy.ops.object.select_all(action="DESELECT")
root.select_set(True)
ctx.view_layer.objects.active = root
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
root.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

finalize(root)
finalize(hood)
finalize(door)

# Settle the tracks onto the ground: the lowest tread link becomes Z=0.
for ob in (root, hood, door):
    for v in ob.data.vertices:
        v.co.z -= 0.05

dedupe_preserving_materials(root)
dedupe_preserving_materials(hood)
dedupe_preserving_materials(door)
assert_material_slots(root, {"Mat_FadedOrangePaint", "Mat_GreasyIron", "Mat_MudSnow"})
assert_material_slots(hood, {"Mat_FadedOrangePaint", "Mat_GreasyIron", "Mat_MudSnow"})
assert_material_slots(door, {"Mat_FadedOrangePaint", "Mat_GreasyIron"})

bpy.context.view_layer.update()
xmin = ymin = zmin = 999.0
xmax = ymax = zmax = -999.0
tris = 0
for ob in (root, hood, door):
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

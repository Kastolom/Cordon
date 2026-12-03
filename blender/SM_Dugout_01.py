# -*- coding: utf-8 -*-
# SM_Dugout_01 - earth-sheltered winter dugout with a timber front.
# 4.0 x 5.2 x 2.3 m (without the stovepipe). Origin at the floor centre.
# The door is a child mesh with its pivot on the left hinge.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_Dugout_01"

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


M_WOOD = mat_pbr("Mat_RoughWood", (0.26, 0.18, 0.10), 0.0, 0.80)
M_AGED = mat_pbr("Mat_AgedWood", (0.15, 0.10, 0.06), 0.0, 0.75)
M_EARTH = mat_pbr("Mat_Earth", (0.10, 0.085, 0.065), 0.0, 0.95)
M_SNOW = mat_pbr("Mat_Snow", (0.82, 0.86, 0.90), 0.0, 0.80)
M_METAL = mat_pbr("Mat_GalvanizedMetal", (0.38, 0.41, 0.43), 0.70, 0.50)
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


def cyl(name, center, radius, depth, mat, rot=(0.0, 0.0, 0.0), verts=12):
    bpy.ops.mesh.primitive_cylinder_add(
        radius=radius, depth=depth, location=center, rotation=rot, vertices=verts)
    ob = ctx.object
    ob.name = name
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.materials.append(mat)
    return ob


def gable(name, y, x0, x1, z0, z1, thickness, mat):
    """Thin triangular prism in the XZ plane, extruded along Y."""
    xm = (x0 + x1) * 0.5
    h = thickness * 0.5
    verts = [
        (x0, y - h, z0), (x1, y - h, z0), (xm, y - h, z1),
        (x0, y + h, z0), (x1, y + h, z0), (xm, y + h, z1),
    ]
    faces = [(0, 1, 2), (5, 4, 3), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)]
    mesh = bpy.data.meshes.new(name + "_mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    ob = bpy.data.objects.new(name, mesh)
    ctx.collection.objects.link(ob)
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


# ---------------------------------------------------------------- the shell
parts = []

# Floor and the room's timber lining.
parts.append(box("floor", (0.0, 0.05, 0.02), (3.60, 4.80, 0.04), M_AGED, 0.004))
parts.append(box("wall_l", (-1.79, 0.05, 1.02), (0.10, 4.85, 2.00), M_WOOD, 0.004))
parts.append(box("wall_r", (1.79, 0.05, 1.02), (0.10, 4.85, 2.00), M_WOOD, 0.004))
parts.append(box("wall_back", (0.0, 2.40, 1.02), (3.60, 0.10, 2.00), M_WOOD, 0.004))
parts.append(box("ceiling", (0.0, 0.05, 2.04), (3.55, 4.85, 0.08), M_AGED, 0.004))
for i, y in enumerate((-1.70, -0.50, 0.70, 1.90)):
    parts.append(box("beam_%d" % i, (0.0, y, 1.95), (3.55, 0.12, 0.14), M_WOOD, 0.004))

# Earth body: sides, back and the heavy roof roll.
parts.append(box("earth_l", (-2.08, 0.10, 1.00), (0.45, 5.00, 2.00), M_EARTH, 0.03))
parts.append(box("earth_r", (2.08, 0.10, 1.00), (0.45, 5.00, 2.00), M_EARTH, 0.03))
parts.append(box("earth_back", (0.0, 2.60, 1.00), (4.60, 0.45, 2.00), M_EARTH, 0.03))

roof_angle = math.degrees(math.atan2(0.42, 2.30))
for sx, name in ((-1.0, "roof_l"), (1.0, "roof_r")):
    parts.append(box(
        name, (sx * 1.15, 0.10, 2.21), (2.40, 5.40, 0.12), M_EARTH,
        0.02, (0.0, math.radians(roof_angle * sx), 0.0)))
    parts.append(box(
        name + "_snow", (sx * 1.15, 0.10, 2.30), (2.50, 5.42, 0.05), M_SNOW,
        0.015, (0.0, math.radians(roof_angle * sx), 0.0)))
parts.append(box("ridge", (0.0, 0.10, 2.55), (0.24, 5.40, 0.08), M_WOOD, 0.02))
parts.append(box("eave_l", (-2.30, 0.10, 2.00), (0.10, 5.40, 0.10), M_WOOD, 0.01))
parts.append(box("eave_r", (2.30, 0.10, 2.00), (0.10, 5.40, 0.10), M_WOOD, 0.01))

# Snow drifts banked against the earth sides.
parts.append(box("drift_l", (-2.55, 0.10, 0.22), (0.60, 5.20, 0.44), M_SNOW, 0.12))
parts.append(box("drift_r", (2.55, 0.10, 0.22), (0.60, 5.20, 0.44), M_SNOW, 0.12))
parts.append(box("drift_back", (0.0, 2.80, 0.22), (4.90, 0.60, 0.44), M_SNOW, 0.12))

# Timber front: wall segments around the door and window.
parts.append(box("front_l", (-1.45, -2.44, 1.01), (1.10, 0.12, 1.98), M_WOOD, 0.004))
parts.append(box("front_r1", (0.275, -2.44, 1.01), (0.55, 0.12, 1.98), M_WOOD, 0.004))
parts.append(box("front_r2", (1.525, -2.44, 1.01), (0.95, 0.12, 1.98), M_WOOD, 0.004))
parts.append(box("front_win_low", (0.80, -2.44, 0.635), (0.50, 0.12, 1.23), M_WOOD, 0.004))
parts.append(box("front_win_high", (0.80, -2.44, 1.875), (0.50, 0.12, 0.25), M_WOOD, 0.004))
parts.append(box("front_door_top", (-0.45, -2.44, 1.95), (0.90, 0.12, 0.10), M_WOOD, 0.004))
parts.append(gable("front_gable", -2.44, -2.0, 2.0, 2.00, 2.46, 0.12, M_WOOD))
parts.append(box("front_plinth", (0.0, -2.47, 0.06), (4.02, 0.18, 0.12), M_AGED, 0.01))

# Vertical battens break up the flat timber front.
for i, x in enumerate((-1.90, -1.65, -1.40, -1.15, 0.25, 1.25, 1.50, 1.75)):
    parts.append(box("batten_%d" % i, (x, -2.515, 1.01),
                     (0.035, 0.02, 1.90), M_AGED, 0.002))
for i, x in enumerate((-1.5, -1.0, -0.5, 0.5, 1.0, 1.5)):
    h = 0.46 * (1.0 - abs(x) / 2.0)
    if h < 0.08:
        continue
    parts.append(box("gable_batten_%d" % i, (x, -2.515, 2.0 + h * 0.5),
                     (0.035, 0.02, h), M_AGED, 0.002))

# Door frame, threshold and window frame.
parts.append(box("door_post_l", (-0.95, -2.47, 0.96), (0.10, 0.16, 1.92), M_WOOD, 0.004))
parts.append(box("door_post_r", (0.05, -2.47, 0.96), (0.10, 0.16, 1.92), M_WOOD, 0.004))
parts.append(box("door_lintel", (-0.45, -2.47, 1.94), (1.10, 0.16, 0.10), M_WOOD, 0.004))
parts.append(box("threshold", (-0.45, -2.56, 0.04), (1.10, 0.30, 0.08), M_AGED, 0.006))

for x, z, w, h in ((0.80, 1.81, 0.56, 0.06), (0.80, 1.19, 0.56, 0.06),
                   (0.52, 1.50, 0.06, 0.56), (1.08, 1.50, 0.06, 0.56),
                   (0.80, 1.50, 0.03, 0.50), (0.80, 1.50, 0.50, 0.03)):
    parts.append(box("win_bar_%.2f_%.2f" % (x, z), (x, -2.47, z),
                     (w, 0.10, h), M_WOOD, 0.003))
parts.append(box("window_glass", (0.80, -2.44, 1.50), (0.50, 0.02, 0.50), M_GLASS))

# Stovepipe: flange, pipe and rain cap.
parts.append(cyl("pipe_flange", (-1.25, 1.55, 2.35), 0.14, 0.05, M_METAL, (0, 0, 0), 12))
parts.append(cyl("stovepipe", (-1.25, 1.55, 2.78), 0.08, 0.86, M_METAL, (0, 0, 0), 12))
parts.append(cyl("pipe_cap", (-1.25, 1.55, 3.22), 0.13, 0.06, M_METAL, (0, 0, 0), 12))
parts.append(cyl("pipe_stem", (-1.25, 1.55, 3.27), 0.025, 0.06, M_METAL, (0, 0, 0), 8))

# Snow banks beside the entrance.
parts.append(box("bank_l", (-1.95, -2.72, 0.18), (0.75, 0.65, 0.36), M_SNOW, 0.06))
parts.append(box("bank_r", (1.95, -2.72, 0.18), (0.75, 0.65, 0.36), M_SNOW, 0.06))

root = join(parts, ASSET)

# ---------------------------------------------------------------- the door
door_parts = []
for i, x in enumerate((-0.735, -0.45, -0.165)):
    door_parts.append(box("door_plank_%d" % i, (x, -2.53, 0.955),
                          (0.27, 0.05, 1.81), M_WOOD, 0.004))
door_parts.append(box("door_brace", (-0.45, -2.56, 0.95),
                      (0.055, 0.04, 1.55), M_AGED, 0.003,
                      (0.0, math.radians(26.0), 0.0)))
for z in (0.40, 1.55):
    door_parts.append(box("hinge_%.1f" % z, (-0.90, -2.54, z),
                          (0.13, 0.07, 0.07), M_METAL, 0.005))
    door_parts.append(cyl("hinge_pin_%.1f" % z, (-0.90, -2.54, z),
                          0.018, 0.12, M_METAL, (0, 0, 0), 8))
door_parts.append(box("handle", (-0.12, -2.585, 1.00),
                      (0.05, 0.04, 0.13), M_METAL, 0.005))
door = join(door_parts, "Dugout_Door")

# Door pivot: left hinge, vertical axis.
bpy.ops.object.select_all(action="DESELECT")
door.select_set(True)
ctx.view_layer.objects.active = door
ctx.scene.cursor.location = (-0.90, -2.53, 0.02)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")

door.parent = root
door.matrix_parent_inverse = root.matrix_world.inverted()

# Root origin at the floor centre.
bpy.ops.object.select_all(action="DESELECT")
root.select_set(True)
ctx.view_layer.objects.active = root
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
root.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

finalize(root)
finalize(door)

dedupe_preserving_materials(root)
dedupe_preserving_materials(door)
assert_material_slots(root, {
    "Mat_RoughWood", "Mat_AgedWood", "Mat_Earth",
    "Mat_Snow", "Mat_GalvanizedMetal", "Mat_ClearGlass",
})
assert_material_slots(door, {"Mat_RoughWood", "Mat_AgedWood", "Mat_GalvanizedMetal"})

bpy.context.view_layer.update()
xmin = ymin = zmin = 999.0
xmax = ymax = zmax = -999.0
tris = 0
for ob in (root, door):
    for v in ob.data.vertices:
        w = ob.matrix_world @ v.co
        xmin, xmax = min(xmin, w.x), max(xmax, w.x)
        ymin, ymax = min(ymin, w.y), max(ymax, w.y)
        zmin, zmax = min(zmin, w.z), max(zmax, w.z)
    tris += len(ob.data.polygons)
print(
    "BBOX %.3f %.3f %.3f  minZ %.3f  tris %d  doorLocal %s"
    % (xmax - xmin, ymax - ymin, zmax - zmin, zmin, tris,
       tuple(round(v, 3) for v in door.location))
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

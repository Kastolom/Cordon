# -*- coding: utf-8 -*-
# SM_WeatherStation_01 - boarded weather-station hut "Gребень".
# 5.0 x 6.0 x 3.8 m, origin at the centre of the base, facade towards -Y.
# The door is a separate child on a hinge for CabinDoor.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_WeatherStation_01"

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


def mat_pbr(name, rgb, metallic, rough, alpha=1.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bs = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bs.inputs["Base Color"].default_value = (rgb[0], rgb[1], rgb[2], alpha)
    bs.inputs["Metallic"].default_value = metallic
    bs.inputs["Roughness"].default_value = rough
    if alpha < 1.0:
        bs.inputs["Alpha"].default_value = alpha
        mat.blend_method = "BLEND"
    mat.diffuse_color = (rgb[0], rgb[1], rgb[2], alpha)
    mat.roughness = rough
    return mat


M_WOOD = mat_pbr("Mat_PeelingWhiteWood", (0.64, 0.64, 0.59), 0.0, 0.78)
M_METAL = mat_pbr("Mat_GalvanizedMetal", (0.58, 0.60, 0.62), 0.85, 0.40)
M_SNOW = mat_pbr("Mat_Snow", (0.88, 0.90, 0.95), 0.0, 0.55)
M_GLASS = mat_pbr("Mat_ClearGlass", (0.55, 0.68, 0.72), 0.0, 0.12, 0.35)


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


def cyl(name, center, radius, depth, mat, rot=(0.0, 0.0, 0.0), verts=16):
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


parts = []

# --------------------------------------------------------------- floor
parts.append(box("floor", (0.0, 0.0, 0.050), (5.00, 6.00, 0.100), M_WOOD, 0.012))
parts.append(box("porch", (0.60, -3.32, 0.050), (1.55, 0.55, 0.100), M_WOOD, 0.012))

# --------------------------------------------------------------- walls
# Front wall (y = -2.94), door opening x 0.10..1.10, z 0.10..2.20.
parts.append(box("front_left", (-1.20, -2.94, 1.50), (2.60, 0.120, 2.80), M_WOOD, 0.010))
parts.append(box("front_right", (1.80, -2.94, 1.50), (1.40, 0.120, 2.80), M_WOOD, 0.010))
parts.append(box("front_top", (0.60, -2.94, 2.55), (1.00, 0.120, 0.70), M_WOOD, 0.010))
parts.append(box("front_sill", (0.60, -2.94, 0.075), (1.00, 0.120, 0.050), M_WOOD, 0.006))

# Side walls (x = +/-2.44).
for side in (-1, 1):
    parts.append(box("side_%d" % side, (side * 2.44, 0.0, 1.50),
                      (0.120, 5.88, 2.80), M_WOOD, 0.010))

# Back wall.
parts.append(box("back", (0.0, 2.94, 1.50), (5.00, 0.120, 2.80), M_WOOD, 0.010))

# Siding battens: vertical boards on the outside.
for side in (-1, 1):
    for i in range(7):
        y = -2.70 + i * 0.90
        parts.append(box(
            "side_batten_%d_%d" % (side, i),
            (side * 2.505, y, 1.48),
            (0.018, 0.065, 2.66), M_WOOD, 0.002))

# --------------------------------------------------------------- windows
# Front window beside the door.
parts.append(box("front_glass", (1.80, -2.995, 1.65), (0.90, 0.020, 0.72), M_GLASS, 0.004))
parts.append(box("front_frame_top", (1.80, -3.010, 2.04), (1.04, 0.035, 0.06), M_METAL, 0.004))
parts.append(box("front_frame_bottom", (1.80, -3.010, 1.26), (1.04, 0.035, 0.06), M_METAL, 0.004))
for x in (1.31, 2.29):
    parts.append(box("front_frame_side_%.2f" % x, (x, -3.010, 1.65),
                      (0.06, 0.035, 0.84), M_METAL, 0.004))

# A side window on the west wall.
parts.append(box("side_glass", (-2.505, 0.85, 1.58), (0.020, 0.78, 0.62), M_GLASS, 0.004))
for z in (1.28, 1.90):
    parts.append(box("side_frame_h_%.2f" % z, (-2.515, 0.85, z),
                      (0.035, 0.90, 0.06), M_METAL, 0.004))
for y in (0.44, 1.26):
    parts.append(box("side_frame_v_%.2f" % y, (-2.515, y, 1.59),
                      (0.035, 0.06, 0.72), M_METAL, 0.004))

# Door frame.
for x in (0.06, 1.14):
    parts.append(box("door_post_%.2f" % x, (x, -3.015, 1.16),
                      (0.08, 0.060, 2.18), M_WOOD, 0.005))
parts.append(box("door_lintel", (0.60, -3.015, 2.23), (1.18, 0.060, 0.08), M_WOOD, 0.005))

# --------------------------------------------------------------- roof
# Gable roof with the ridge along Y at z = 3.80.
ROOF_ANGLE = math.atan2(0.90, 2.70)
for side in (-1, 1):
    parts.append(box(
        "roof_%d" % side, (side * 1.35, 0.0, 3.36),
        (2.90, 6.30, 0.075), M_METAL, 0.008,
        (0.0, side * ROOF_ANGLE, 0.0)))
    parts.append(box(
        "roof_snow_%d" % side, (side * 1.35, 0.0, 3.420),
        (2.70, 6.15, 0.065), M_SNOW, 0.012,
        (0.0, side * ROOF_ANGLE, 0.0)))

parts.append(box("ridge_cap", (0.0, 0.0, 3.835), (0.22, 6.35, 0.08), M_METAL, 0.006))
parts.append(cyl("chimney", (-1.25, 1.55, 3.10), 0.115, 1.35, M_METAL, (0.0, 0.0, 0.0), 14))
parts.append(box("chimney_cap", (-1.25, 1.55, 3.790), (0.32, 0.32, 0.06), M_METAL, 0.008))
parts.append(box("chimney_snow", (-1.25, 1.55, 3.825), (0.34, 0.34, 0.04), M_SNOW, 0.008))

# Small gable boards on the front/back triangles.
for y in (-2.96, 2.96):
    parts.append(box("gable_%0.2f" % y, (0.0, y, 3.30), (5.00, 0.08, 0.55), M_WOOD, 0.006))

# Eaves snow and a small weather vane bracket.
for side in (-1, 1):
    parts.append(box("eave_snow_%d" % side, (side * 2.58, 0.0, 2.94),
                      (0.24, 6.25, 0.07), M_SNOW, 0.010))
parts.append(box("porch_beam", (0.60, -3.34, 2.18), (1.30, 0.08, 0.08), M_WOOD, 0.006))
parts.append(cyl("porch_post", (1.12, -3.52, 1.05), 0.045, 2.10, M_WOOD, (0.0, 0.0, 0.0), 10))

root = join(parts, ASSET)

# --------------------------------------------------------------- door child
HINGE = (0.10, -3.01, 0.10)
door_parts = []
door_parts.append(box("door_panel", (0.60, -3.01, 1.15), (1.00, 0.055, 2.10), M_WOOD, 0.008))
door_parts.append(box("door_window", (0.78, -3.043, 1.62), (0.38, 0.012, 0.42), M_GLASS, 0.003))
for x in (0.56, 0.98):
    door_parts.append(box("door_window_v_%.2f" % x, (x, -3.048, 1.62),
                          (0.04, 0.018, 0.48), M_WOOD, 0.002))
for z in (1.40, 1.84):
    door_parts.append(box("door_window_h_%.2f" % z, (0.78, -3.048, z),
                          (0.48, 0.018, 0.04), M_WOOD, 0.002))
door_parts.append(box("door_handle", (1.00, -3.055, 1.05), (0.06, 0.045, 0.10), M_METAL, 0.004))
door = join(door_parts, "WeatherStation_Door")
bpy.ops.object.select_all(action="DESELECT")
door.select_set(True)
ctx.view_layer.objects.active = door
ctx.scene.cursor.location = HINGE
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
door.parent = root
door.matrix_parent_inverse = root.matrix_world.inverted()

# Root origin at the base centre.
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
    "Mat_PeelingWhiteWood", "Mat_GalvanizedMetal", "Mat_Snow", "Mat_ClearGlass"})

bpy.context.view_layer.update()
xs = []
ys = []
zs = []
tris = 0
for ob in (root, door):
    for v in ob.data.vertices:
        w = ob.matrix_world @ v.co
        xs.append(w.x)
        ys.append(w.y)
        zs.append(w.z)
    tris += len(ob.data.polygons)
print(
    "BBOX %.3f %.3f %.3f  minY %.3f maxY %.3f minZ %.3f  tris %d  doorLocal %s"
    % (
        max(xs) - min(xs),
        max(ys) - min(ys),
        max(zs) - min(zs),
        min(ys),
        max(ys),
        min(zs),
        tris,
        tuple(round(v, 3) for v in door.location),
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

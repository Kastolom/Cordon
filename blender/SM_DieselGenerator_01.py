# -*- coding: utf-8 -*-
# SM_DieselGenerator_01 - single-cylinder diesel generator on skids.
# 0.90 x 0.55 x 0.75 m, origin at the centre of the base, panel towards -Y.
# The flywheel is a child with its pivot on the axle, so it can spin in Unity.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_DieselGenerator_01"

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


M_IRON = mat_pbr("Mat_GreasyIron", (0.055, 0.055, 0.050), 0.72, 0.78)
M_ORANGE = mat_pbr("Mat_FadedOrangePaint", (0.42, 0.16, 0.045), 0.15, 0.68)
M_RUBBER = mat_pbr("Mat_Rubber", (0.020, 0.020, 0.022), 0.0, 0.90)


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


# ------------------------------------------------------------------ skid
root_parts = []
for side in (-1, 1):
    root_parts.append(box("skid_%d" % side, (side * 0.40, 0.0, 0.045),
                          (0.10, 0.55, 0.075), M_ORANGE, 0.008))
    for front in (-1, 1):
        root_parts.append(box(
            "skid_pad_%d_%d" % (side, front),
            (side * 0.40, front * 0.20, 0.012),
            (0.10, 0.08, 0.024), M_RUBBER, 0.004))

for y in (-0.20, 0.20):
    root_parts.append(box("skid_cross_%.2f" % y, (0.0, y, 0.055),
                          (0.72, 0.08, 0.06), M_ORANGE, 0.006))

# --------------------------------------------------------------- engine
root_parts.append(box("crankcase", (0.0, 0.05, 0.205), (0.42, 0.30, 0.17), M_IRON, 0.018))
root_parts.append(box("engine_block", (0.0, -0.05, 0.360), (0.34, 0.34, 0.27), M_IRON, 0.018))
root_parts.append(box("cylinder_head", (0.0, -0.05, 0.525), (0.32, 0.28, 0.09), M_IRON, 0.012))
root_parts.append(box("valve_cover", (0.0, -0.05, 0.580), (0.22, 0.18, 0.035), M_ORANGE, 0.008))

# Cooling fins on the cylinder.
for i in range(5):
    root_parts.append(box(
        "fin_%d" % i, (0.0, -0.05, 0.445 + i * 0.020),
        (0.38, 0.36, 0.008), M_IRON, 0.002))

# Air filter and intake.
root_parts.append(cyl("air_filter", (-0.13, 0.04, 0.615), 0.070, 0.125, M_IRON,
                      (0.0, 0.0, 0.0), 14))
root_parts.append(cyl("air_filter_cap", (-0.13, 0.04, 0.686), 0.074, 0.018, M_ORANGE,
                      (0.0, 0.0, 0.0), 14))

# --------------------------------------------------------------- fuel tank
root_parts.append(box("fuel_tank", (0.0, -0.02, 0.655), (0.55, 0.38, 0.155),
                      M_ORANGE, 0.022))
for x in (-0.20, 0.20):
    root_parts.append(box("tank_strap_%.2f" % x, (x, -0.02, 0.660),
                          (0.035, 0.42, 0.180), M_IRON, 0.004))
root_parts.append(cyl("filler_cap", (0.18, -0.12, 0.745), 0.040, 0.030, M_IRON,
                      (0.0, 0.0, 0.0), 12))
root_parts.append(cyl("fuel_valve", (-0.20, -0.20, 0.300), 0.018, 0.060, M_IRON,
                      (math.radians(90.0), 0.0, 0.0), 10))
root_parts.append(cyl("fuel_line", (-0.20, -0.18, 0.365), 0.010, 0.180, M_RUBBER,
                      (0.0, math.radians(-18.0), 0.0), 8))

# --------------------------------------------------------------- exhaust
root_parts.append(cyl("exhaust_pipe", (0.15, 0.12, 0.655), 0.022, 0.190, M_IRON,
                      (0.0, 0.0, 0.0), 12))
root_parts.append(box("muffler", (0.19, 0.19, 0.676), (0.11, 0.14, 0.095), M_IRON, 0.010))

# --------------------------------------------------------------- controls
root_parts.append(box("panel", (0.0, -0.240, 0.475), (0.32, 0.050, 0.20), M_ORANGE, 0.010))
root_parts.append(cyl("gauge", (0.0, -0.263, 0.510), 0.042, 0.022, M_IRON,
                      (math.radians(90.0), 0.0, 0.0), 16))
root_parts.append(cyl("gauge_face", (0.0, -0.276, 0.510), 0.033, 0.004, M_RUBBER,
                      (math.radians(90.0), 0.0, 0.0), 16))
root_parts.append(box("switch", (0.09, -0.270, 0.455), (0.035, 0.018, 0.055), M_IRON, 0.004))
root_parts.append(box("throttle", (0.09, -0.270, 0.395), (0.050, 0.018, 0.020), M_IRON, 0.003))
root_parts.append(box("starter_handle", (-0.28, 0.17, 0.555), (0.055, 0.16, 0.050),
                     M_IRON, 0.008, (0.0, math.radians(18.0), 0.0)))
root_parts.append(cyl("handle_grip", (-0.34, 0.21, 0.575), 0.024, 0.100, M_RUBBER,
                      (math.radians(90.0), 0.0, 0.0), 10))

# Lifting bar over the engine.
for side in (-1, 1):
    root_parts.append(box("lift_post_%d" % side, (side * 0.22, 0.02, 0.660),
                          (0.030, 0.040, 0.150), M_IRON, 0.004))
root_parts.append(box("lift_bar", (0.0, 0.02, 0.735), (0.470, 0.040, 0.030), M_IRON, 0.005))

root = join(root_parts, ASSET)

# --------------------------------------------------------------- flywheel
fly_parts = []
fly_parts.append(cyl("flywheel", (0.0, 0.0, 0.0), 0.180, 0.060, M_IRON,
                     (0.0, math.radians(90.0), 0.0), 20))
fly_parts.append(cyl("flywheel_hub", (0.0, 0.0, 0.0), 0.060, 0.075, M_IRON,
                     (0.0, math.radians(90.0), 0.0), 14))
fly_parts.append(cyl("pulley", (0.0, -0.200, 0.0), 0.100, 0.040, M_IRON,
                     (0.0, math.radians(90.0), 0.0), 16))
fly_parts.append(cyl("pulley_groove", (0.0, -0.220, 0.0), 0.108, 0.012, M_ORANGE,
                     (0.0, math.radians(90.0), 0.0), 16))
for i in range(4):
    angle = math.radians(i * 90.0)
    fly_parts.append(box(
        "spoke_%d" % i,
        (0.0, math.sin(angle) * 0.090, math.cos(angle) * 0.090),
        (0.032, 0.130, 0.020), M_IRON, 0.004,
        (angle, 0.0, 0.0)))

flywheel = join(fly_parts, "Generator_Flywheel")
AXLE = (0.42, 0.05, 0.360)
bpy.ops.object.select_all(action="DESELECT")
flywheel.select_set(True)
ctx.view_layer.objects.active = flywheel
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
flywheel.location = (0.0, 0.0, 0.0)

flywheel.parent = root
flywheel.matrix_parent_inverse = root.matrix_world.inverted()
flywheel.location = AXLE

# Root origin at the base centre.
bpy.ops.object.select_all(action="DESELECT")
root.select_set(True)
ctx.view_layer.objects.active = root
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
root.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

finalize(root)
finalize(flywheel)

bpy.context.view_layer.update()

dedupe_preserving_materials(root)
dedupe_preserving_materials(flywheel)
assert_material_slots(root, {"Mat_GreasyIron", "Mat_FadedOrangePaint", "Mat_Rubber"})
assert_material_slots(flywheel, {"Mat_GreasyIron", "Mat_FadedOrangePaint"})

bpy.context.view_layer.update()
xs = []
ys = []
zs = []
for ob in (root, flywheel):
    for v in ob.data.vertices:
        w = ob.matrix_world @ v.co
        xs.append(w.x)
        ys.append(w.y)
        zs.append(w.z)
print(
    "BBOX %.3f %.3f %.3f  minY %.3f maxY %.3f minZ %.3f  tris %d  childLocal %s"
    % (
        max(xs) - min(xs),
        max(ys) - min(ys),
        max(zs) - min(zs),
        min(ys),
        max(ys),
        min(zs),
        len(root.data.polygons) + len(flywheel.data.polygons),
        tuple(round(v, 3) for v in flywheel.location),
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

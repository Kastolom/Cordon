# -*- coding: utf-8 -*-
# SM_Transmitter_01 - short-wave "Angara" transmitter with two verniers.
# 0.60 x 0.40 x 0.45 m, origin at the centre of the base, panel towards -Y.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_Transmitter_01"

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


M_METAL = mat_pbr("Mat_HammeredMetal", (0.20, 0.21, 0.22), 0.75, 0.50)
M_BAKE = mat_pbr("Mat_Bakelite", (0.10, 0.07, 0.05), 0.0, 0.35)
M_INK = mat_pbr("Mat_ScaleInk", (0.80, 0.78, 0.68), 0.0, 0.45)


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


root_parts = []
root_parts.append(box("body", (0.0, 0.02, 0.230), (0.560, 0.340, 0.360), M_METAL, 0.012))
root_parts.append(box("panel", (0.0, -0.165, 0.275), (0.500, 0.030, 0.280), M_METAL, 0.006))
root_parts.append(box("faceplate", (0.0, -0.184, 0.295), (0.440, 0.008, 0.220), M_BAKE, 0.004))

# Frequency scale: light window with dark ticks.
root_parts.append(box("scale_window", (0.0, -0.190, 0.355), (0.340, 0.005, 0.075), M_INK, 0.002))
for i in range(9):
    x = -0.150 + i * 0.0375
    root_parts.append(box(
        "scale_tick_%d" % i, (x, -0.194, 0.355),
        (0.004, 0.003, 0.040 if i % 2 == 0 else 0.025), M_BAKE, 0.001))

# Panel details: indicator, connectors, toggle plate.
root_parts.append(box("indicator_bezel", (0.155, -0.190, 0.355), (0.050, 0.008, 0.032), M_METAL, 0.003))
root_parts.append(box("indicator", (0.155, -0.196, 0.355), (0.030, 0.004, 0.014), M_INK, 0.001))
for i in range(3):
    root_parts.append(cyl(
        "connector_%d" % i, (0.10 + i * 0.045, -0.185, 0.205),
        0.012, 0.020, M_METAL, (math.radians(90.0), 0.0, 0.0), 10))
root_parts.append(box("toggle_plate", (0.155, -0.180, 0.235), (0.055, 0.008, 0.060), M_METAL, 0.002))

# Ventilation slats on the sides.
for side in (-1, 1):
    for i in range(4):
        root_parts.append(box(
            "vent_%d_%d" % (side, i),
            (side * 0.2975, 0.02, 0.160 + i * 0.045),
            (0.006, 0.260, 0.018), M_BAKE, 0.002))

# Handles and feet.
for side in (-1, 1):
    root_parts.append(box("handle_post_%d" % side, (side * 0.19, 0.02, 0.415),
                          (0.030, 0.050, 0.070), M_METAL, 0.004))
    root_parts.append(box("handle_bar_%d" % side, (side * 0.19, 0.02, 0.438),
                          (0.120, 0.040, 0.025), M_METAL, 0.004))
    for front in (-1, 1):
        root_parts.append(box(
            "foot_%d_%d" % (side, front),
            (side * 0.235, front * 0.145, 0.015),
            (0.050, 0.040, 0.030), M_BAKE, 0.003))

# Antenna output on the back.
root_parts.append(cyl("antenna_socket", (0.0, 0.170, 0.330), 0.022, 0.040, M_METAL,
                      (math.radians(90.0), 0.0, 0.0), 12))
root_parts.append(cyl("antenna_pin", (0.0, 0.185, 0.330), 0.006, 0.030, M_BAKE,
                      (math.radians(90.0), 0.0, 0.0), 8))

root = join(root_parts, ASSET)

# --------------------------------------------------------------- verniers
KNOB1 = (-0.150, -0.180, 0.285)
KNOB2 = (-0.055, -0.180, 0.285)

for index, (center, radius) in enumerate(((KNOB1, 0.038), (KNOB2, 0.028)), start=1):
    parts = []
    parts.append(cyl("knob_%d" % index, center, radius, 0.030, M_BAKE,
                     (math.radians(90.0), 0.0, 0.0), 18))
    parts.append(cyl("knob_%d_cap" % index, (center[0], center[1] - 0.015, center[2]),
                     radius * 0.55, 0.008, M_METAL,
                     (math.radians(90.0), 0.0, 0.0), 12))
    parts.append(box("knob_%d_pointer" % index,
                     (center[0], center[1] - 0.018, center[2] + radius * 0.55),
                     (0.007, 0.005, radius * 0.8), M_INK, 0.001))
    knob = join(parts, "Transmitter_Knob_0%d" % index)
    bpy.ops.object.select_all(action="DESELECT")
    knob.select_set(True)
    ctx.view_layer.objects.active = knob
    ctx.scene.cursor.location = center
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    knob.parent = root
    knob.matrix_parent_inverse = root.matrix_world.inverted()

# --------------------------------------------------------------- switch
SWITCH_PIVOT = (0.175, -0.180, 0.235)
switch_parts = []
switch_parts.append(box("switch_base", SWITCH_PIVOT, (0.026, 0.026, 0.020), M_METAL, 0.002))
switch_parts.append(box("switch_lever", (0.175, -0.180, 0.255),
                        (0.016, 0.018, 0.050), M_BAKE, 0.002,
                        (math.radians(-18.0), 0.0, 0.0)))
switch = join(switch_parts, "Transmitter_Switch")
bpy.ops.object.select_all(action="DESELECT")
switch.select_set(True)
ctx.view_layer.objects.active = switch
ctx.scene.cursor.location = SWITCH_PIVOT
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
switch.parent = root
switch.matrix_parent_inverse = root.matrix_world.inverted()

# Root origin at the base centre.
bpy.ops.object.select_all(action="DESELECT")
root.select_set(True)
ctx.view_layer.objects.active = root
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
root.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

finalize(root)
finalize(root.children[0])
finalize(root.children[1])
finalize(root.children[2])

bpy.context.view_layer.update()
min_z = min(
    (ob.matrix_world @ v.co).z
    for ob in [root] + list(root.children)
    for v in ob.data.vertices
)
root.location.z -= min_z
bpy.ops.object.select_all(action="DESELECT")
root.select_set(True)
ctx.view_layer.objects.active = root
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

dedupe_preserving_materials(root)
for child in root.children:
    dedupe_preserving_materials(child)
assert_material_slots(root, {"Mat_HammeredMetal", "Mat_Bakelite", "Mat_ScaleInk"})

bpy.context.view_layer.update()
xs = []
ys = []
zs = []
tris = 0
for ob in [root] + list(root.children):
    for v in ob.data.vertices:
        w = ob.matrix_world @ v.co
        xs.append(w.x)
        ys.append(w.y)
        zs.append(w.z)
    tris += len(ob.data.polygons)
print(
    "BBOX %.3f %.3f %.3f  minY %.3f maxY %.3f minZ %.3f  tris %d  children %s"
    % (
        max(xs) - min(xs),
        max(ys) - min(ys),
        max(zs) - min(zs),
        min(ys),
        max(ys),
        min(zs),
        tris,
        [c.name for c in root.children],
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

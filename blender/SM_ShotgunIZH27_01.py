# -*- coding: utf-8 -*-
# SM_ShotgunIZH27_01 - over-under IZH-27 break-action shotgun.
# 0.06 x 1.15 x 0.18 m. Origin at the bottom of the pistol grip (0,0,0).
# Muzzle points -Y. The barrel block is a child with its pivot at the hinge.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_ShotgunIZH27_01"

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


M_WOOD = mat_pbr("Mat_WalnutStock", (0.20, 0.105, 0.045), 0.0, 0.42)
M_STEEL = mat_pbr("Mat_BluedSteel", (0.055, 0.065, 0.085), 0.88, 0.28)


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


def sphere(name, center, radius, mat):
    bpy.ops.mesh.primitive_uv_sphere_add(
        segments=12, ring_count=8, radius=radius, location=center)
    ob = ctx.object
    ob.name = name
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


# ---------------------------------------------------------------- receiver
root_parts = []

# Butt stock: body, comb, butt plate and a slim grip.
root_parts.append(box("stock_body", (0.0, 0.195, 0.077), (0.052, 0.290, 0.086), M_WOOD, 0.008))
root_parts.append(box("stock_comb", (0.0, 0.160, 0.116), (0.046, 0.165, 0.026), M_WOOD, 0.006))
root_parts.append(box("butt_plate", (0.0, 0.345, 0.078), (0.050, 0.016, 0.094), M_STEEL, 0.003))
root_parts.append(box("pistol_grip", (0.0, 0.035, 0.040), (0.046, 0.072, 0.080), M_WOOD, 0.010, (12.0, 0.0, 0.0)))
root_parts.append(box("grip_cap", (0.0, 0.020, 0.006), (0.044, 0.060, 0.012), M_STEEL, 0.003))

# Receiver, top lever, trigger guard and trigger.
root_parts.append(box("receiver", (0.0, 0.022, 0.080), (0.058, 0.155, 0.078), M_STEEL, 0.005))
root_parts.append(box("top_lever", (0.0, 0.030, 0.121), (0.024, 0.062, 0.008), M_STEEL, 0.002))
root_parts.append(box("trigger_guard", (0.0, 0.010, 0.018), (0.012, 0.105, 0.010), M_STEEL, 0.002))
root_parts.append(box("guard_front", (0.0, -0.038, 0.032), (0.010, 0.014, 0.040), M_STEEL, 0.002))
root_parts.append(box("trigger", (0.0, 0.016, 0.040), (0.008, 0.012, 0.026), M_STEEL, 0.001, (10.0, 0.0, 0.0)))
root_parts.append(cyl("hinge_pin", (0.0, -0.052, 0.106), 0.012, 0.064, M_STEEL, (0.0, math.radians(90.0), 0.0), 12))
root_parts.append(box("forend_latch", (0.0, -0.088, 0.070), (0.030, 0.020, 0.020), M_STEEL, 0.002))

root = join(root_parts, ASSET)

# ------------------------------------------------------------ barrel block
HINGE = (0.0, -0.055, 0.106)
barrel_parts = []

# Two stacked barrels, muzzle at -Y.
barrel_parts.append(cyl("barrel_upper", (0.0, -0.430, 0.145), 0.0155, 0.755, M_STEEL, (math.radians(90.0), 0.0, 0.0), 16))
barrel_parts.append(cyl("barrel_lower", (0.0, -0.430, 0.105), 0.0155, 0.755, M_STEEL, (math.radians(90.0), 0.0, 0.0), 16))
barrel_parts.append(box("muzzle_band", (0.0, -0.805, 0.125), (0.058, 0.020, 0.062), M_STEEL, 0.004))
barrel_parts.append(box("top_rib", (0.0, -0.430, 0.162), (0.012, 0.750, 0.006), M_STEEL, 0.001))
barrel_parts.append(sphere("bead", (0.0, -0.795, 0.171), 0.0065, M_STEEL))

# Fore-end follows the barrels when the gun is broken open.
barrel_parts.append(box("forend", (0.0, -0.210, 0.076), (0.054, 0.240, 0.060), M_WOOD, 0.010))
for i in range(3):
    barrel_parts.append(box(
        "forend_groove_%d" % i,
        (0.0, -0.160 - i * 0.045, 0.048),
        (0.040, 0.010, 0.006), M_STEEL, 0.001))
barrel_parts.append(box("extractor", (0.0, -0.090, 0.120), (0.050, 0.026, 0.020), M_STEEL, 0.002))

barrels = join(barrel_parts, "Shotgun_Barrels")

# Pivot of the barrel block sits exactly on the hinge pin.
bpy.ops.object.select_all(action="DESELECT")
barrels.select_set(True)
ctx.view_layer.objects.active = barrels
ctx.scene.cursor.location = HINGE
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")

barrels.parent = root
barrels.matrix_parent_inverse = root.matrix_world.inverted()

# Root origin at the grip base.
bpy.ops.object.select_all(action="DESELECT")
root.select_set(True)
ctx.view_layer.objects.active = root
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
root.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

finalize(root)
finalize(barrels)

# The tilted grip dips a few millimetres below zero; lift the whole gun so the
# origin sits exactly at the lowest point.
bpy.context.view_layer.update()
min_z = min(
    (ob.matrix_world @ v.co).z
    for ob in (root, barrels)
    for v in ob.data.vertices
)
root.location.z -= min_z
bpy.ops.object.select_all(action="DESELECT")
root.select_set(True)
ctx.view_layer.objects.active = root
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

dedupe_preserving_materials(root)
dedupe_preserving_materials(barrels)
assert_material_slots(root, {"Mat_WalnutStock", "Mat_BluedSteel"})
assert_material_slots(barrels, {"Mat_WalnutStock", "Mat_BluedSteel"})

bpy.context.view_layer.update()
for ob in (root, barrels):
    xs = [v.co.x for v in ob.data.vertices]
    ys = [v.co.y for v in ob.data.vertices]
    zs = [v.co.z for v in ob.data.vertices]
    print(
        "BBOX %s %.3f %.3f %.3f  minY %.3f minZ %.3f  tris %d  loc %.3f %.3f %.3f"
        % (
            ob.name,
            max(xs) - min(xs),
            max(ys) - min(ys),
            max(zs) - min(zs),
            min(ys),
            min(zs),
            len(ob.data.polygons),
            ob.location.x,
            ob.location.y,
            ob.location.z,
        )
    )

print("HINGE LOCAL", barrels.matrix_world.translation)
print("CHILDREN", [c.name for c in root.children])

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

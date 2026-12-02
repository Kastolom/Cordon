# -*- coding: utf-8 -*-
# SM_AntennaMast_01 - 15 m tubular antenna mast with three guy tiers.
# 1.2 x 1.2 x 15.0 m, origin at the centre of the base, front towards -Y.
import bpy, math, os, sys
from mathutils import Vector

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_AntennaMast_01"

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


def mat_pbr(name, rgb, metallic, rough, emission=None, strength=0.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bs = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bs.inputs["Base Color"].default_value = (rgb[0], rgb[1], rgb[2], 1.0)
    bs.inputs["Metallic"].default_value = metallic
    bs.inputs["Roughness"].default_value = rough
    if emission is not None:
        for key in ("Emission Color", "Emission"):
            if key in bs.inputs:
                bs.inputs[key].default_value = (emission[0], emission[1], emission[2], 1.0)
                break
        if "Emission Strength" in bs.inputs:
            bs.inputs["Emission Strength"].default_value = strength
    mat.diffuse_color = (rgb[0], rgb[1], rgb[2], 1.0)
    mat.roughness = rough
    return mat


M_GALV = mat_pbr("Mat_GalvanizedMetal", (0.58, 0.60, 0.62), 0.85, 0.40)
M_RUBBER = mat_pbr("Mat_Rubber", (0.020, 0.020, 0.022), 0.0, 0.90)
M_LAMP = mat_pbr("Mat_EmberBed", (0.85, 0.10, 0.03), 0.0, 0.40,
                 emission=(1.0, 0.06, 0.02), strength=3.0)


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


def cyl_between(name, a, b, radius, mat, verts=8):
    va = Vector(a)
    vb = Vector(b)
    direction = vb - va
    length = direction.length
    mid = (va + vb) * 0.5
    rotation = direction.to_track_quat("Z", "Y").to_euler()
    return cyl(name, tuple(mid), radius, length, mat, tuple(rotation), verts)


def sphere(name, center, radius, mat):
    bpy.ops.mesh.primitive_uv_sphere_add(
        segments=12, ring_count=8, radius=radius, location=center)
    ob = ctx.object
    ob.name = name
    ob.data.materials.append(mat)
    return ob


parts = []

# --------------------------------------------------------------- base
parts.append(box("base_plate", (0.0, 0.0, 0.060), (1.00, 1.00, 0.120), M_GALV, 0.012))
for sx, sy in ((-1, -1), (-1, 1), (1, -1), (1, 1)):
    parts.append(cyl("anchor_%.0f_%.0f" % (sx, sy), (sx * 0.42, sy * 0.42, 0.145),
                     0.030, 0.060, M_GALV, (0.0, 0.0, 0.0), 10))
    parts.append(cyl("anchor_nut_%.0f_%.0f" % (sx, sy),
                     (sx * 0.42, sy * 0.42, 0.180),
                     0.048, 0.025, M_GALV, (0.0, 0.0, 0.0), 10))

# --------------------------------------------------------------- mast
parts.append(cyl("mast_lower", (0.0, 0.0, 2.620), 0.050, 5.000, M_GALV,
                 (0.0, 0.0, 0.0), 16))
parts.append(cyl("mast_middle", (0.0, 0.0, 7.620), 0.044, 5.000, M_GALV,
                 (0.0, 0.0, 0.0), 16))
parts.append(cyl("mast_upper", (0.0, 0.0, 12.485), 0.038, 4.730, M_GALV,
                 (0.0, 0.0, 0.0), 16))

for z in (5.120, 10.120, 14.850):
    parts.append(cyl("flange_%.2f" % z, (0.0, 0.0, z), 0.090, 0.035, M_GALV,
                     (0.0, 0.0, 0.0), 16))

# Top cap, lightning rod and red obstruction lamp.
parts.append(cyl("top_cap", (0.0, 0.0, 14.890), 0.050, 0.070, M_GALV,
                 (0.0, 0.0, 0.0), 12))
parts.append(cyl("lightning_rod", (0.0, 0.0, 14.965), 0.008, 0.150, M_GALV,
                 (0.0, 0.0, 0.0), 8))
parts.append(cyl("lamp_base", (0.0, 0.0, 14.905), 0.045, 0.045, M_GALV,
                 (0.0, 0.0, 0.0), 12))
parts.append(sphere("red_lamp", (0.0, 0.0, 14.955), 0.055, M_LAMP))

# --------------------------------------------------------------- guys
TIERS = (5.000, 10.000, 14.450)
ANCHOR_RADIUS = 0.560
for tier_index, z in enumerate(TIERS):
    for i in range(3):
        angle = math.radians(120.0 * i + 15.0)
        ax = math.cos(angle) * ANCHOR_RADIUS
        ay = math.sin(angle) * ANCHOR_RADIUS
        parts.append(cyl_between(
            "guy_%d_%d" % (tier_index, i),
            (ax, ay, 0.125), (0.0, 0.0, z), 0.006, M_GALV, 6))
        parts.append(cyl("guy_anchor_%d_%d" % (tier_index, i),
                         (ax, ay, 0.180), 0.028, 0.110, M_GALV,
                         (0.0, 0.0, 0.0), 8))
        parts.append(cyl("guy_turnbuckle_%d_%d" % (tier_index, i),
                         (ax * 0.92, ay * 0.92, 0.290), 0.020, 0.160, M_RUBBER,
                         (0.0, 0.0, 0.0), 8))

# --------------------------------------------------------------- feed and ladder
parts.append(box("feed_box", (0.0, -0.075, 0.260), (0.180, 0.130, 0.220), M_GALV, 0.008))
parts.append(cyl("feed_conduit", (0.045, -0.055, 3.500), 0.016, 6.500, M_RUBBER,
                 (0.0, 0.0, 0.0), 8))
parts.append(cyl("feed_stub", (0.0, -0.165, 0.240), 0.014, 0.180, M_RUBBER,
                 (math.radians(90.0), 0.0, 0.0), 8))

for i in range(10):
    z = 0.700 + i * 0.480
    parts.append(box("rung_%d" % i, (0.0, 0.060, z),
                     (0.260, 0.016, 0.016), M_GALV, 0.002))
for side in (-1, 1):
    parts.append(box("ladder_rail_%d" % side, (side * 0.125, 0.060, 2.850),
                     (0.018, 0.018, 4.400), M_GALV, 0.002))

# --------------------------------------------------------------- finish
bpy.ops.object.select_all(action="DESELECT")
for ob in parts:
    ob.select_set(True)
ctx.view_layer.objects.active = parts[0]
bpy.ops.object.join()
obj = ctx.view_layer.objects.active
obj.name = ASSET
obj.data.name = ASSET + "_mesh"

ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
obj.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

bpy.ops.object.select_all(action="DESELECT")
obj.select_set(True)
ctx.view_layer.objects.active = obj
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.mesh.normals_make_consistent(inside=False)
bpy.ops.mesh.quads_convert_to_tris(quad_method="BEAUTY", ngon_method="BEAUTY")
bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.01)
bpy.ops.object.mode_set(mode="OBJECT")
bpy.ops.object.shade_auto_smooth(angle=math.radians(38))

dedupe_preserving_materials(obj)
assert_material_slots(obj, {"Mat_GalvanizedMetal", "Mat_Rubber", "Mat_EmberBed"})

bpy.context.view_layer.update()
xs = [v.co.x for v in obj.data.vertices]
ys = [v.co.y for v in obj.data.vertices]
zs = [v.co.z for v in obj.data.vertices]
print(
    "BBOX %.3f %.3f %.3f  minZ %.3f  tris %d"
    % (max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs),
       min(zs), len(obj.data.polygons))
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

# -*- coding: utf-8 -*-
# SM_Bonfire_01 - signal fire ring: river stones, charred logs, ash and a
# pot crane made of two forked sticks and a crossbar. 0.90 x 0.90 x 0.45 m.
# Origin at the centre of the base (0,0,0). Front faces -Y.
import bpy, math, os, sys, random

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_Bonfire_01"
random.seed(11)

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


M_STONE = mat_pbr("Mat_RiverStone", (0.16, 0.15, 0.14), 0.0, 0.85)
M_CHAR = mat_pbr("Mat_CharredWood", (0.045, 0.035, 0.030), 0.0, 0.80)
M_ASH = mat_pbr("Mat_Ash", (0.20, 0.19, 0.18), 0.0, 0.95)

parts = []

# Ash bed in the middle.
bpy.ops.mesh.primitive_cylinder_add(
    vertices=18, radius=0.30, depth=0.045, location=(0.0, 0.0, 0.022))
ash = ctx.object
ash.name = "ash_bed"
ash.data.materials.append(M_ASH)
parts.append(ash)

# Ring of twelve rounded river stones.
for i in range(12):
    angle = math.radians(i * 30.0 + random.uniform(-6.0, 6.0))
    radius = 0.395 + random.uniform(-0.02, 0.03)
    size = random.uniform(0.070, 0.110)
    bpy.ops.mesh.primitive_ico_sphere_add(
        subdivisions=1,
        radius=1.0,
        location=(math.cos(angle) * radius,
                  math.sin(angle) * radius,
                  size * random.uniform(0.55, 0.75)),
    )
    stone = ctx.object
    stone.name = "stone_%02d" % i
    stone.scale = (size, size * random.uniform(0.75, 1.05), size * random.uniform(0.55, 0.80))
    stone.rotation_euler = (
        random.uniform(-0.3, 0.3),
        random.uniform(-0.3, 0.3),
        random.uniform(0.0, math.pi * 2.0),
    )
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    stone.data.materials.append(M_STONE)
    parts.append(stone)

# Charred logs lying across the ash, plus two leaning on the ring.
for i in range(4):
    yaw = math.radians(i * 47.0 + 15.0)
    length = random.uniform(0.52, 0.66)
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=8,
        radius=random.uniform(0.038, 0.052),
        depth=length,
        location=(random.uniform(-0.05, 0.05),
                  random.uniform(-0.05, 0.05),
                  0.075 + i * 0.018),
        rotation=(math.radians(90.0), 0.0, yaw),
    )
    log = ctx.object
    log.name = "log_%d" % i
    log.data.materials.append(M_CHAR)
    parts.append(log)


def stick(name, base, yaw_deg, tilt_deg, length, radius):
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=7,
        radius=radius,
        depth=length,
        location=(0.0, 0.0, 0.0),
    )
    ob = ctx.object
    ob.name = name
    for v in ob.data.vertices:
        v.co.z += length * 0.5
    ob.rotation_euler = (0.0, math.radians(tilt_deg), math.radians(yaw_deg))
    ob.location = base
    ob.data.materials.append(M_CHAR)
    parts.append(ob)
    return ob


# Two forked sticks holding the crossbar over the fire.
fork_tops = []
for i, (yaw, x) in enumerate(((0.0, 0.30), (180.0, -0.30))):
    stick("fork_%d" % i, (x, 0.0, 0.0), yaw, 20.0, 0.34, 0.022)
    top = (x - math.copysign(0.115, x), 0.0, 0.320)
    fork_tops.append(top)
    stick("fork_%d_a" % i, top, yaw + 16.0, 24.0, 0.16, 0.013)
    stick("fork_%d_b" % i, top, yaw - 16.0, 24.0, 0.16, 0.013)

bpy.ops.mesh.primitive_cylinder_add(
    vertices=7,
    radius=0.016,
    depth=0.72,
    location=(0.0, 0.0, 0.372),
    rotation=(0.0, math.radians(90.0), 0.0),
)
bar = ctx.object
bar.name = "crossbar"
bar.data.materials.append(M_CHAR)
parts.append(bar)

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

dedupe_preserving_materials(obj)
assert_material_slots(obj, {"Mat_RiverStone", "Mat_CharredWood", "Mat_Ash"})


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


def fit_bbox(ob, size_x, size_y, size_z):
    xs = [v.co.x for v in ob.data.vertices]
    ys = [v.co.y for v in ob.data.vertices]
    zs = [v.co.z for v in ob.data.vertices]
    cx = (min(xs) + max(xs)) * 0.5
    cy = (min(ys) + max(ys)) * 0.5
    scale = (
        size_x / max(max(xs) - min(xs), 1e-6),
        size_y / max(max(ys) - min(ys), 1e-6),
        size_z / max(max(zs) - min(zs), 1e-6),
    )
    z_min = min(zs)
    for v in ob.data.vertices:
        v.co.x = (v.co.x - cx) * scale[0]
        v.co.y = (v.co.y - cy) * scale[1]
        v.co.z = (v.co.z - z_min) * scale[2]


finalize(obj)
fit_bbox(obj, 0.90, 0.90, 0.45)
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
obj.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

xs = [v.co.x for v in obj.data.vertices]
ys = [v.co.y for v in obj.data.vertices]
zs = [v.co.z for v in obj.data.vertices]
print(
    "BBOX %.4f %.4f %.4f  minZ %.4f  tris %d"
    % (
        max(xs) - min(xs),
        max(ys) - min(ys),
        max(zs) - min(zs),
        min(zs),
        len(obj.data.polygons),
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

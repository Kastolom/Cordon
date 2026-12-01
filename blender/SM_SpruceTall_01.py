# -*- coding: utf-8 -*-
# SM_SpruceTall_01 - snowy spruce, 3.60 x 3.60 x 11.0 m.
# Origin at the centre of the base (0,0,0). Front faces -Y.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_SpruceTall_01"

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


M_NEEDLES = mat_pbr("Mat_SpruceNeedles", (0.055, 0.090, 0.048), 0.0, 0.88)
M_BARK = mat_pbr("Mat_WeatheredWood", (0.30, 0.24, 0.18), 0.0, 0.80)
M_SNOW = mat_pbr("Mat_Snow", (0.90, 0.93, 0.96), 0.0, 0.65)


def cone(name, z_base, depth, radius, mat, sides=14, yaw=0.0, zigzag=0.0):
    bpy.ops.mesh.primitive_cone_add(
        vertices=sides,
        radius1=radius,
        radius2=0.05,
        depth=depth,
        location=(0.0, 0.0, z_base + depth * 0.5),
        rotation=(0.0, 0.0, yaw),
    )
    ob = ctx.object
    ob.name = name
    if zigzag > 0.0:
        base_z = -depth * 0.5
        ring = [v for v in ob.data.vertices if v.co.z < base_z + 1e-4]
        ring.sort(key=lambda v: math.atan2(v.co.y, v.co.x))
        for i, v in enumerate(ring):
            if i % 2 == 0:
                v.co.x *= 1.07
                v.co.y *= 1.07
                v.co.z -= zigzag
    ob.data.materials.append(mat)
    return ob


parts = []

# Trunk: from the ground to the top spire.
parts.append(cone("trunk", 0.0, 10.6, 0.180, M_BARK, sides=10))

# Eight tiers: two needle layers (the inner one offset by half a step) and a
# snow cap sitting on the upper half of each tier.
TIERS = 8
TOP_RADIUS = 1.80
for i in range(TIERS):
    t = i / (TIERS - 1.0)
    z_base = 1.15 + i * 1.05
    depth = 1.85
    radius = TOP_RADIUS * (1.0 - 0.70 * t)

    parts.append(cone("tier_%d_a" % i, z_base, depth, radius,
                      M_NEEDLES, sides=14, yaw=0.0, zigzag=0.26))
    parts.append(cone("tier_%d_b" % i, z_base + 0.16, depth - 0.10, radius * 0.80,
                      M_NEEDLES, sides=14, yaw=math.radians(90.0 / 7.0), zigzag=0.22))
    parts.append(cone("tier_%d_snow" % i, z_base + 0.78, depth * 0.62,
                      radius * 0.74, M_SNOW, sides=14, yaw=0.0))

# Spire above the last tier.
parts.append(cone("spire", 8.55, 2.45, 0.62, M_NEEDLES, sides=12, zigzag=0.18))
parts.append(cone("spire_snow", 9.55, 1.45, 0.34, M_SNOW, sides=12))

bpy.ops.object.select_all(action="DESELECT")
for ob in parts:
    ob.select_set(True)
ctx.view_layer.objects.active = parts[0]
bpy.ops.object.join()
tree = ctx.view_layer.objects.active
tree.name = ASSET
tree.data.name = ASSET + "_mesh"

ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")

dedupe_preserving_materials(tree)
assert_material_slots(tree, {"Mat_SpruceNeedles", "Mat_WeatheredWood", "Mat_Snow"})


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
    bpy.ops.object.shade_auto_smooth(angle=math.radians(40))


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


finalize(tree)
fit_bbox(tree, 3.60, 3.60, 11.0)
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
tree.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

xs = [v.co.x for v in tree.data.vertices]
ys = [v.co.y for v in tree.data.vertices]
zs = [v.co.z for v in tree.data.vertices]
print(
    "BBOX %.4f %.4f %.4f  minZ %.4f  tris %d"
    % (
        max(xs) - min(xs),
        max(ys) - min(ys),
        max(zs) - min(zs),
        min(zs),
        len(tree.data.polygons),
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

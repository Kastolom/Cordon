# -*- coding: utf-8 -*-
# SM_Mittens_01 - pair of leather mittens with fur trim, 0.24 x 0.08 x 0.26 m
# Origin at the centre of the base (0,0,0). Front faces -Y.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_Mittens_01"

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


M_LEATHER = mat_pbr("Mat_WornLeather", (0.36, 0.29, 0.22), 0.0, 0.70)
M_FUR = mat_pbr("Mat_Fur", (0.58, 0.54, 0.49), 0.0, 0.85)
M_WOOL = mat_pbr("Mat_WoolCloth", (0.47, 0.46, 0.44), 0.0, 0.92)


def box(name, center, size, mat, bevel=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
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
    ob.data.materials.append(mat)
    return ob


def torus(name, center, major, minor, mat, scale=(1.0, 1.0, 1.0), major_seg=16, minor_seg=6, rot=(0.0, 0.0, 0.0)):
    bpy.ops.mesh.primitive_torus_add(
        major_radius=major,
        minor_radius=minor,
        major_segments=major_seg,
        minor_segments=minor_seg,
        location=center,
        rotation=rot,
    )
    ob = ctx.object
    ob.name = name
    ob.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.materials.append(mat)
    return ob


def cyl(name, center, radius, depth, mat, verts=12):
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=verts, radius=radius, depth=depth, location=center
    )
    ob = ctx.object
    ob.name = name
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    ob.data.materials.append(mat)
    return ob


def ellipsoid(name, center, size, mat, rot=(0.0, 0.0, 0.0), segments=14, rings=10):
    bpy.ops.mesh.primitive_uv_sphere_add(
        segments=segments, ring_count=rings, radius=0.5, location=center
    )
    ob = ctx.object
    ob.name = name
    ob.scale = size
    ob.rotation_euler = rot
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.materials.append(mat)
    return ob


parts = []

MIT_Y = 0.030
for sx, side in ((-1, "left"), (1, "right")):
    x = sx * 0.060

    # Cuff, wool lining and fur trim.
    parts.append(box("cuff_" + side, (x, 0.0, 0.028), (0.092, 0.054, 0.056), M_LEATHER, bevel=0.016))
    parts.append(cyl("lining_" + side, (x, 0.0, 0.056), 0.036, 0.006, M_WOOL, verts=16))
    parts.append(torus(
        "fur_" + side,
        (x, 0.0, 0.053),
        0.041,
        0.0080,
        M_FUR,
        scale=(1.10, 0.62, 1.0),
        major_seg=16,
        minor_seg=5,
    ))

    # Rounded hand body with a narrower fingertip.
    parts.append(ellipsoid("hand_" + side, (x, 0.0, 0.150), (0.092, 0.052, 0.185), M_LEATHER))
    parts.append(ellipsoid(
        "tip_" + side, (x, 0.0, 0.232), (0.080, 0.044, 0.052), M_LEATHER,
        segments=12, rings=8,
    ))

    # Thumb angled out from the palm.
    parts.append(ellipsoid(
        "thumb_" + side,
        (x + sx * 0.042, -0.006, 0.125),
        (0.032, 0.034, 0.080),
        M_LEATHER,
        rot=(0.0, math.radians(sx * 22.0), 0.0),
        segments=10,
        rings=6,
    ))

# Wool cord between the mittens, sagging slightly.
bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.004, depth=0.070,
                                    location=(0.0, 0.0, 0.030))
cord = ctx.object
cord.name = "cord"
cord.rotation_euler = (0.0, math.radians(90), 0.0)
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
cord.data.materials.append(M_WOOL)
parts.append(cord)

bpy.ops.object.select_all(action="DESELECT")
for ob in parts:
    ob.select_set(True)
ctx.view_layer.objects.active = parts[0]
bpy.ops.object.join()
pair = ctx.view_layer.objects.active
pair.name = ASSET
pair.data.name = ASSET + "_mesh"

ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")

dedupe_preserving_materials(pair)
assert_material_slots(pair, {"Mat_WornLeather", "Mat_Fur", "Mat_WoolCloth"})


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
    bpy.ops.object.shade_auto_smooth(angle=math.radians(35))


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


finalize(pair)
print("PRE", min(v.co.z for v in pair.data.vertices), max(v.co.z for v in pair.data.vertices))
fit_bbox(pair, 0.24, 0.08, 0.26)
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
pair.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

xs = [v.co.x for v in pair.data.vertices]
ys = [v.co.y for v in pair.data.vertices]
zs = [v.co.z for v in pair.data.vertices]
print(
    "BBOX %.4f %.4f %.4f  minZ %.4f  tris %d"
    % (
        max(xs) - min(xs),
        max(ys) - min(ys),
        max(zs) - min(zs),
        min(zs),
        len(pair.data.polygons),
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

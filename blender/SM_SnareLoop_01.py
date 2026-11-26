# -*- coding: utf-8 -*-
# SM_SnareLoop_01 - galvanized wire snare with a peg, 0.14 x 0.14 x 0.05 m
# Origin at the centre of the base (0,0,0). Front faces -Y.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_SnareLoop_01"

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


M_WIRE = mat_pbr("Mat_GalvanizedMetal", (0.58, 0.60, 0.62), 0.85, 0.40)
M_WOOD = mat_pbr("Mat_RoughWood", (0.45, 0.36, 0.24), 0.0, 0.85)


def box(name, center, size, mat, rot_z=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
    ob = ctx.object
    ob.name = name
    ob.dimensions = size
    if rot_z:
        ob.rotation_euler = (0.0, 0.0, math.radians(rot_z))
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.materials.append(mat)
    return ob


def torus(name, center, major, minor, mat, major_seg=28, minor_seg=6, rot=(0.0, 0.0, 0.0), scale=(1.0, 1.0, 1.0)):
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


parts = []

# Main loop: 14 cm across, 1.4 mm wire, lying flat.
parts.append(torus("loop", (0.0, 0.0, 0.004), 0.0673, 0.0007, M_WIRE, major_seg=32, minor_seg=6))

# Sliding knot on the side of the loop.
parts.append(torus(
    "knot", (0.0, -0.0685, 0.0065), 0.0055, 0.0016, M_WIRE,
    major_seg=10, minor_seg=5, rot=(math.radians(90), 0.0, 0.0),
))
parts.append(torus(
    "knot_lock", (0.0, -0.0685, 0.0100), 0.0032, 0.0013, M_WIRE,
    major_seg=8, minor_seg=4, rot=(math.radians(90), 0.0, 0.0),
))

# Leader coiled inside the loop.
for i, z in enumerate((0.0055, 0.0068, 0.0081)):
    parts.append(torus(
        "leader_%d" % i, (0.0, 0.0, z), 0.026 - i * 0.002, 0.0007, M_WIRE,
        major_seg=22, minor_seg=5,
    ))

# Wooden peg laid diagonally over the coil.
parts.append(box("peg", (0.012, 0.012, 0.0170), (0.118, 0.016, 0.016), M_WOOD, rot_z=34.0))
# Thin trigger twig across the peg.
parts.append(box("twig", (-0.008, -0.026, 0.0265), (0.078, 0.009, 0.009), M_WOOD, rot_z=-22.0))

bpy.ops.object.select_all(action="DESELECT")
for ob in parts:
    ob.select_set(True)
ctx.view_layer.objects.active = parts[0]
bpy.ops.object.join()
snare = ctx.view_layer.objects.active
snare.name = ASSET
snare.data.name = ASSET + "_mesh"

ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")

dedupe_preserving_materials(snare)
assert_material_slots(snare, {"Mat_GalvanizedMetal", "Mat_RoughWood"})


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


finalize(snare)
print("PRE", max(v.co.z for v in snare.data.vertices) - min(v.co.z for v in snare.data.vertices))
fit_bbox(snare, 0.14, 0.14, 0.05)
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
snare.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

xs = [v.co.x for v in snare.data.vertices]
ys = [v.co.y for v in snare.data.vertices]
zs = [v.co.z for v in snare.data.vertices]
print(
    "BBOX %.4f %.4f %.4f  minZ %.4f  tris %d"
    % (
        max(xs) - min(xs),
        max(ys) - min(ys),
        max(zs) - min(zs),
        min(zs),
        len(snare.data.polygons),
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

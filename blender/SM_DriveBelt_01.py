# -*- coding: utf-8 -*-
# SM_DriveBelt_01 - coiled V-belt for the generator drive, 0.30 x 0.30 x 0.04 m
# Origin at the centre of the base (0,0,0). Front faces -Y.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_DriveBelt_01"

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


M_RUBBER = mat_pbr("Mat_Rubber", (0.075, 0.075, 0.080), 0.0, 0.90)
M_CANVAS = mat_pbr("Mat_Canvas", (0.62, 0.55, 0.40), 0.0, 0.90)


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


def coil(name, radius, z0, height, width, seg, mat, angle=0.0):
    """Sweep a V-belt profile around Z."""
    profile = [
        (-width * 0.5, -height * 0.5),
        (width * 0.5, -height * 0.5),
        (width * 0.5, height * 0.15),
        (width * 0.22, height * 0.5),
        (-width * 0.22, height * 0.5),
        (-width * 0.5, height * 0.15),
    ]
    n = len(profile)
    verts = []
    for i in range(seg):
        a = angle + 2.0 * math.pi * i / seg
        ca, sa = math.cos(a), math.sin(a)
        for px, pz in profile:
            r = radius + px
            verts.append((ca * r, sa * r, z0 + pz + height * 0.5))

    faces = []
    for i in range(seg):
        for j in range(n):
            a0 = i * n + j
            a1 = i * n + (j + 1) % n
            b0 = ((i + 1) % seg) * n + j
            b1 = ((i + 1) % seg) * n + (j + 1) % n
            faces.append((a0, a1, b1, b0))

    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    ob = bpy.data.objects.new(name, mesh)
    ctx.collection.objects.link(ob)
    ob.data.materials.append(mat)
    return ob


parts = [
    coil("coil_1", 0.1430, 0.0000, 0.0092, 0.0130, 24, M_RUBBER, angle=0.0),
    coil("coil_2", 0.1415, 0.0090, 0.0092, 0.0130, 24, M_RUBBER, angle=0.21),
    coil("coil_3", 0.1400, 0.0180, 0.0092, 0.0130, 24, M_RUBBER, angle=-0.17),
]

# Canvas strap across the coil top plus a small numbered tag.
parts.append(box("strap", (0.0, 0.0, 0.0288), (0.026, 0.286, 0.0022), M_CANVAS))
parts.append(box("strap_lip", (0.0, 0.1425, 0.0255), (0.026, 0.0022, 0.0090), M_CANVAS))
parts.append(box("tag", (0.070, 0.030, 0.0300), (0.052, 0.062, 0.0018), M_CANVAS, rot_z=18.0))

belt = None
bpy.ops.object.select_all(action="DESELECT")
for ob in parts:
    ob.select_set(True)
ctx.view_layer.objects.active = parts[0]
bpy.ops.object.join()
belt = ctx.view_layer.objects.active
belt.name = ASSET
belt.data.name = ASSET + "_mesh"

ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")

dedupe_preserving_materials(belt)
assert_material_slots(belt, {"Mat_Rubber", "Mat_Canvas"})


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


finalize(belt)
fit_bbox(belt, 0.30, 0.30, 0.04)
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
belt.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

xs = [v.co.x for v in belt.data.vertices]
ys = [v.co.y for v in belt.data.vertices]
zs = [v.co.z for v in belt.data.vertices]
print(
    "BBOX %.4f %.4f %.4f  minZ %.4f  tris %d"
    % (
        max(xs) - min(xs),
        max(ys) - min(ys),
        max(zs) - min(zs),
        min(zs),
        len(belt.data.polygons),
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

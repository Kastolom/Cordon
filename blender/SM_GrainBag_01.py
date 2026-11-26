# -*- coding: utf-8 -*-
# SM_GrainBag_01 - burlap sack of grain with a rope tie, 0.18 x 0.10 x 0.26 m
# Origin at the centre of the base (0,0,0). Front faces -Y.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_GrainBag_01"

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


M_BURLAP = mat_pbr("Mat_Burlap", (0.47, 0.40, 0.27), 0.0, 0.90)
M_ROPE = mat_pbr("Mat_Rope", (0.55, 0.48, 0.34), 0.0, 0.90)


def lathe(name, profile, seg, mat):
    verts = []
    faces = []
    for r, z in profile:
        for i in range(seg):
            a = 2.0 * math.pi * i / seg
            verts.append((math.cos(a) * r, math.sin(a) * r, z))

    rings = len(profile)
    for k in range(rings - 1):
        for i in range(seg):
            a = k * seg + i
            b = k * seg + (i + 1) % seg
            c = (k + 1) * seg + (i + 1) % seg
            d = (k + 1) * seg + i
            faces.append((a, b, c, d))

    bottom = len(verts)
    verts.append((0.0, 0.0, profile[0][1]))
    for i in range(seg):
        faces.append((bottom, (i + 1) % seg, i))

    top = len(verts)
    verts.append((0.0, 0.0, profile[-1][1]))
    base = (rings - 1) * seg
    for i in range(seg):
        faces.append((top, base + i, base + (i + 1) % seg))

    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    ob = bpy.data.objects.new(name, mesh)
    ctx.collection.objects.link(ob)
    ob.data.materials.append(mat)
    return ob


def torus(name, center, major, minor, mat, major_seg=14, minor_seg=5, rot=(0.0, 0.0, 0.0)):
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
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.materials.append(mat)
    return ob


def cyl(name, center, radius, depth, mat, verts=8, rot=(0.0, 0.0, 0.0)):
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=verts, radius=radius, depth=depth, location=center, rotation=rot
    )
    ob = ctx.object
    ob.name = name
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.materials.append(mat)
    return ob


def box(name, center, size, mat, rot_x=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
    ob = ctx.object
    ob.name = name
    ob.dimensions = size
    if rot_x:
        ob.rotation_euler = (math.radians(rot_x), 0.0, 0.0)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.materials.append(mat)
    return ob


profile = [
    (0.020, 0.000),
    (0.052, 0.014),
    (0.072, 0.040),
    (0.082, 0.078),
    (0.076, 0.115),
    (0.060, 0.150),
    (0.042, 0.178),
    (0.026, 0.196),
    (0.023, 0.214),
    (0.032, 0.232),
    (0.026, 0.246),
    (0.012, 0.258),
]

parts = [
    lathe("bag", profile, 14, M_BURLAP),
    # Rope tie, knot and two loose ends.
    torus("tie", (0.0, 0.0, 0.205), 0.027, 0.0042, M_ROPE, major_seg=14, minor_seg=5),
    torus("knot", (0.030, 0.0, 0.205), 0.009, 0.0038, M_ROPE, major_seg=8, minor_seg=4,
          rot=(math.radians(90), 0.0, 0.0)),
    cyl("rope_end_a", (0.040, -0.004, 0.185), 0.0035, 0.042, M_ROPE,
        rot=(0.0, math.radians(18), 0.0)),
    cyl("rope_end_b", (0.036, 0.006, 0.176), 0.0035, 0.050, M_ROPE,
        rot=(math.radians(12), math.radians(-14), 0.0)),
    # Patch on the belly.
    box("patch", (0.010, -0.0805, 0.090), (0.046, 0.0020, 0.038), M_BURLAP),
]

bpy.ops.object.select_all(action="DESELECT")
for ob in parts:
    ob.select_set(True)
ctx.view_layer.objects.active = parts[0]
bpy.ops.object.join()
bag = ctx.view_layer.objects.active
bag.name = ASSET
bag.data.name = ASSET + "_mesh"

ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")

dedupe_preserving_materials(bag)
assert_material_slots(bag, {"Mat_Burlap", "Mat_Rope"})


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


finalize(bag)
fit_bbox(bag, 0.18, 0.10, 0.26)
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
bag.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

xs = [v.co.x for v in bag.data.vertices]
ys = [v.co.y for v in bag.data.vertices]
zs = [v.co.z for v in bag.data.vertices]
print(
    "BBOX %.4f %.4f %.4f  minZ %.4f  tris %d"
    % (
        max(xs) - min(xs),
        max(ys) - min(ys),
        max(zs) - min(zs),
        min(zs),
        len(bag.data.polygons),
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

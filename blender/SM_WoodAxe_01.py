# -*- coding: utf-8 -*-
# SM_WoodAxe_01 - heavy splitting axe, 0.18 x 0.75 x 0.05 m
# Origin at the bottom of the handle (grip point). Front faces -Y.
# The axe lies flat: handle along +Y, blade width along X, thickness along Z.
import bpy, bmesh, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_WoodAxe_01"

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


M_HANDLE = mat_pbr("Mat_BirchHandle", (0.68, 0.58, 0.42), 0.0, 0.60)
M_STEEL = mat_pbr("Mat_ForgedSteel", (0.23, 0.23, 0.24), 0.85, 0.45)


def box(name, center, size, mat):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
    ob = ctx.object
    ob.name = name
    ob.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    ob.data.materials.append(mat)
    return ob


def handle_loft(name, sections, z_center, mat):
    """One continuous handle: rectangular cross-sections lofted along Y."""
    verts = []
    faces = []
    for y, width, thick, xc in sections:
        verts.extend([
            (xc - width * 0.5, y, z_center - thick * 0.5),
            (xc + width * 0.5, y, z_center - thick * 0.5),
            (xc + width * 0.5, y, z_center + thick * 0.5),
            (xc - width * 0.5, y, z_center + thick * 0.5),
        ])

    n = 4
    rings = len(sections)
    for k in range(rings - 1):
        for i in range(n):
            a = k * n + i
            b = k * n + (i + 1) % n
            c = (k + 1) * n + (i + 1) % n
            d = (k + 1) * n + i
            faces.append((a, b, c, d))

    faces.append((0, 3, 2, 1))
    top = (rings - 1) * n
    faces.append((top, top + 1, top + 2, top + 3))

    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    ob = bpy.data.objects.new(name, mesh)
    ctx.collection.objects.link(ob)
    ob.data.materials.append(mat)
    return ob


parts = [
    handle_loft("handle", [
        (0.000, 0.032, 0.028, 0.000),
        (0.050, 0.037, 0.032, 0.000),
        (0.110, 0.030, 0.026, 0.000),
        (0.300, 0.029, 0.025, 0.001),
        (0.500, 0.030, 0.026, 0.003),
        (0.640, 0.032, 0.029, 0.004),
        (0.700, 0.034, 0.031, 0.004),
    ], 0.015, M_HANDLE),
    # Head: poll block, eye and the wooden wedge.
    box("poll", (-0.050, 0.700, 0.025), (0.055, 0.062, 0.046), M_STEEL),
    box("eye", (0.0, 0.700, 0.025), (0.045, 0.080, 0.050), M_STEEL),
    box("wedge", (0.0, 0.700, 0.048), (0.030, 0.055, 0.006), M_HANDLE),
]


def blade(name, x0, x1, y0a, y1a, y0b, y1b, z0a, z1a, z0b, z1b, mat):
    verts = [
        (x0, y0a, z0a), (x0, y1a, z0a), (x0, y1a, z1a), (x0, y0a, z1a),
        (x1, y0b, z0b), (x1, y1b, z0b), (x1, y1b, z1b), (x1, y0b, z1b),
    ]
    faces = [
        (0, 1, 2, 3),
        (4, 7, 6, 5),
        (0, 4, 5, 1),
        (1, 5, 6, 2),
        (2, 6, 7, 3),
        (3, 7, 4, 0),
    ]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    ob = bpy.data.objects.new(name, mesh)
    ctx.collection.objects.link(ob)
    ob.data.materials.append(mat)
    return ob


# Blade flares towards the cutting edge and thins down.
parts.append(blade(
    "blade",
    0.0225, 0.1000,
    0.672, 0.728,
    0.658, 0.742,
    0.004, 0.046,
    0.022, 0.028,
    M_STEEL,
))

bpy.ops.object.select_all(action="DESELECT")
for ob in parts:
    ob.select_set(True)
ctx.view_layer.objects.active = parts[0]
bpy.ops.object.join()
axe = ctx.view_layer.objects.active
axe.name = ASSET
axe.data.name = ASSET + "_mesh"

ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")

dedupe_preserving_materials(axe)
assert_material_slots(axe, {"Mat_BirchHandle", "Mat_ForgedSteel"})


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
    """Fit the envelope and keep the origin at the handle axis and bottom."""
    xs = [v.co.x for v in ob.data.vertices]
    ys = [v.co.y for v in ob.data.vertices]
    zs = [v.co.z for v in ob.data.vertices]
    sx = size_x / max(max(xs) - min(xs), 1e-6)
    sy = size_y / max(max(ys) - min(ys), 1e-6)
    sz = size_z / max(max(zs) - min(zs), 1e-6)
    y_min = min(ys)
    z_min = min(zs)
    for v in ob.data.vertices:
        v.co.x = v.co.x * sx          # handle axis stays at x = 0
        v.co.y = (v.co.y - y_min) * sy
        v.co.z = (v.co.z - z_min) * sz


finalize(axe)
fit_bbox(axe, 0.18, 0.75, 0.05)
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
axe.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

xs = [v.co.x for v in axe.data.vertices]
ys = [v.co.y for v in axe.data.vertices]
zs = [v.co.z for v in axe.data.vertices]
print(
    "BBOX %.4f %.4f %.4f  minZ %.4f  minY %.4f  tris %d"
    % (
        max(xs) - min(xs),
        max(ys) - min(ys),
        max(zs) - min(zs),
        min(zs),
        min(ys),
        len(axe.data.polygons),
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

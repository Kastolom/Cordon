# -*- coding: utf-8 -*-
# SM_QuarterPost_01 - forest quarter post with four chamfered faces and a snow cap.
# 0.22 x 0.22 x 1.65 m. Origin at the centre of the base (0,0,0). Front faces -Y.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_QuarterPost_01"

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


M_WOOD = mat_pbr("Mat_WeatheredWood", (0.30, 0.24, 0.18), 0.0, 0.85)
M_SNOW = mat_pbr("Mat_Snow", (0.90, 0.93, 0.96), 0.0, 0.55)

parts = []

# Hewn beam: an octagonal frustum, the four corners planed at 45 degrees.
bpy.ops.mesh.primitive_cone_add(
    vertices=8,
    radius1=0.129,
    radius2=0.112,
    depth=1.58,
    location=(0.0, 0.0, 0.79),
    rotation=(0.0, 0.0, math.radians(22.5)),
)
post = ctx.object
post.name = "post"
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
post.data.materials.append(M_WOOD)
parts.append(post)

# Lump of snow on the flat top, wider than the beam, with a drooping edge.
bpy.ops.mesh.primitive_cone_add(
    vertices=8,
    radius1=0.165,
    radius2=0.050,
    depth=0.085,
    location=(0.0, 0.0, 1.600),
    rotation=(0.0, 0.0, math.radians(22.5)),
)
snow = ctx.object
snow.name = "snow_cap"
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
# Drop alternate rim vertices so the snow edge is not perfectly regular.
ring = [v for v in snow.data.vertices if v.co.z < 0.0]
for i, v in enumerate(ring):
    if i % 2 == 0:
        v.co.z -= 0.028
        v.co.x *= 1.08
        v.co.y *= 1.08
snow.data.materials.append(M_SNOW)
parts.append(snow)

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
assert_material_slots(obj, {"Mat_WeatheredWood", "Mat_Snow"})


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
fit_bbox(obj, 0.22, 0.22, 1.65)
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

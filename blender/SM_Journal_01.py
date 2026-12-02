# -*- coding: utf-8 -*-
# SM_Journal_01 - ranger's forest logbook with a cloth cover and bookmark.
# 0.20 x 0.26 x 0.04 m, origin at the centre of the base, front towards -Y.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_Journal_01"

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
    bs = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bs.inputs["Base Color"].default_value = (rgb[0], rgb[1], rgb[2], 1.0)
    bs.inputs["Metallic"].default_value = metallic
    bs.inputs["Roughness"].default_value = rough
    mat.diffuse_color = (rgb[0], rgb[1], rgb[2], 1.0)
    mat.roughness = rough
    return mat


M_CANVAS = mat_pbr("Mat_Canvas", (0.24, 0.20, 0.15), 0.0, 0.82)
M_PAPER = mat_pbr("Mat_Paper", (0.86, 0.82, 0.68), 0.0, 0.88)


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


parts = []

# Bottom cover and the cloth spine.
parts.append(box("bottom_cover", (0.0, 0.0, 0.002), (0.200, 0.260, 0.004), M_CANVAS, 0.002))
parts.append(box("spine", (-0.096, 0.0, 0.021), (0.014, 0.260, 0.042), M_CANVAS, 0.003))

# Paper block with a few visible page layers.
parts.append(box("pages", (0.0, 0.0, 0.021), (0.182, 0.246, 0.033), M_PAPER, 0.002))
for i, z in enumerate((0.008, 0.016, 0.024, 0.032)):
    parts.append(box("page_edge_%d" % i, (0.0, 0.126, z),
                      (0.178, 0.002, 0.0012), M_PAPER, 0.0004))

# Bookmark ribbon hanging over the pages.
parts.append(box("bookmark", (0.055, 0.075, 0.042), (0.022, 0.100, 0.0025), M_CANVAS, 0.001))
parts.append(box("bookmark_tip", (0.055, 0.128, 0.042), (0.022, 0.004, 0.0025), M_PAPER, 0.001))

root = join(parts, ASSET)

# Top cover is separate so it can be opened around the cloth spine.
HINGE = (-0.096, 0.0, 0.040)
cover_parts = []
cover_parts.append(box("top_cover", (0.0, 0.0, 0.041), (0.194, 0.258, 0.0045), M_CANVAS, 0.002))
cover_parts.append(box("cover_mark", (0.020, -0.070, 0.0445), (0.075, 0.018, 0.0015), M_PAPER, 0.001))
cover = join(cover_parts, "Journal_Cover")
bpy.ops.object.select_all(action="DESELECT")
cover.select_set(True)
ctx.view_layer.objects.active = cover
ctx.scene.cursor.location = HINGE
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
cover.parent = root
cover.matrix_parent_inverse = root.matrix_world.inverted()

# Root origin at the base centre.
bpy.ops.object.select_all(action="DESELECT")
root.select_set(True)
ctx.view_layer.objects.active = root
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
root.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

finalize(root)
finalize(cover)

dedupe_preserving_materials(root)
dedupe_preserving_materials(cover)
assert_material_slots(root, {"Mat_Canvas", "Mat_Paper"})

bpy.context.view_layer.update()
xs = []
ys = []
zs = []
tris = 0
for ob in (root, cover):
    for v in ob.data.vertices:
        w = ob.matrix_world @ v.co
        xs.append(w.x)
        ys.append(w.y)
        zs.append(w.z)
    tris += len(ob.data.polygons)
print(
    "BBOX %.3f %.3f %.3f  minZ %.3f  tris %d  coverLocal %s"
    % (
        max(xs) - min(xs),
        max(ys) - min(ys),
        max(zs) - min(zs),
        min(zs),
        tris,
        tuple(round(v, 3) for v in cover.location),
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

# -*- coding: utf-8 -*-
# SM_GlowPlug_01 - diesel glow plug with terminal, 0.03 x 0.03 x 0.10 m
# Origin at the centre of the base (0,0,0). Rod points down to Z=0.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_GlowPlug_01"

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


M_STEEL = mat_pbr("Mat_Steel", (0.42, 0.44, 0.46), 0.90, 0.35)
M_PORCELAIN = mat_pbr("Mat_Porcelain", (0.90, 0.88, 0.83), 0.0, 0.15)
M_BRASS = mat_pbr("Mat_Brass", (0.62, 0.48, 0.20), 0.90, 0.35)


def cyl(name, center, radius, depth, mat, verts=12, axis="Z"):
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=verts, radius=radius, depth=depth, location=center
    )
    ob = ctx.object
    ob.name = name
    if axis == "Y":
        ob.rotation_euler = (math.radians(90), 0.0, 0.0)
    elif axis == "X":
        ob.rotation_euler = (0.0, math.radians(90), 0.0)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.materials.append(mat)
    return ob


parts = []

# Threaded shank with three raised thread rings.
parts.append(cyl("shank", (0.0, 0.0, 0.026), 0.0070, 0.028, M_STEEL, verts=12))
for i, z in enumerate((0.017, 0.025, 0.033)):
    parts.append(cyl("thread_%d" % i, (0.0, 0.0, z), 0.0082, 0.0022, M_STEEL, verts=12))

# Lower sheath and the glow rod (1.6 mm so it survives low-poly export).
parts.append(cyl("sheath", (0.0, 0.0, 0.008), 0.0045, 0.010, M_STEEL, verts=10))
parts.append(cyl("glow_rod", (0.0, 0.0, 0.0035), 0.0008, 0.007, M_BRASS, verts=8))

# Hex body for the wrench.
parts.append(cyl("hex_body", (0.0, 0.0, 0.048), 0.0139, 0.018, M_STEEL, verts=6))

# Ceramic insulator with a collar and a rib.
parts.append(cyl("ceramic_collar", (0.0, 0.0, 0.060), 0.0092, 0.006, M_PORCELAIN, verts=12))
parts.append(cyl("ceramic", (0.0, 0.0, 0.072), 0.0068, 0.020, M_PORCELAIN, verts=12))
parts.append(cyl("ceramic_rib", (0.0, 0.0, 0.0795), 0.0078, 0.0035, M_PORCELAIN, verts=12))

# Brass terminal stud and nut.
parts.append(cyl("terminal_stud", (0.0, 0.0, 0.0885), 0.0032, 0.014, M_BRASS, verts=8))
parts.append(cyl("terminal_nut", (0.0, 0.0, 0.0925), 0.0052, 0.005, M_BRASS, verts=6))

bpy.ops.object.select_all(action="DESELECT")
for ob in parts:
    ob.select_set(True)
ctx.view_layer.objects.active = parts[0]
bpy.ops.object.join()
plug = ctx.view_layer.objects.active
plug.name = ASSET
plug.data.name = ASSET + "_mesh"

ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")

dedupe_preserving_materials(plug)
assert_material_slots(plug, {"Mat_Steel", "Mat_Porcelain", "Mat_Brass"})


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


finalize(plug)
fit_bbox(plug, 0.03, 0.03, 0.10)
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
plug.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

xs = [v.co.x for v in plug.data.vertices]
ys = [v.co.y for v in plug.data.vertices]
zs = [v.co.z for v in plug.data.vertices]
print(
    "BBOX %.4f %.4f %.4f  minZ %.4f  tris %d"
    % (
        max(xs) - min(xs),
        max(ys) - min(ys),
        max(zs) - min(zs),
        min(zs),
        len(plug.data.polygons),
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

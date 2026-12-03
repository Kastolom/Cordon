# -*- coding: utf-8 -*-
# SM_LogStack_01 - pyramid of freshly cut logs on the logging site.
# 4.0 x 1.5 x 1.2 m, origin at the centre of the base.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_LogStack_01"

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


M_BARK = mat_pbr("Mat_LogBark", (0.16, 0.11, 0.07), 0.0, 0.85)
M_CUT = mat_pbr("Mat_SplitWood", (0.55, 0.40, 0.22), 0.0, 0.75)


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


def cyl(name, center, radius, depth, mat, rot=(0.0, 0.0, 0.0), verts=16):
    bpy.ops.mesh.primitive_cylinder_add(
        radius=radius, depth=depth, location=center, rotation=rot, vertices=verts)
    ob = ctx.object
    ob.name = name
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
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


def log(prefix, y, z, radius, length, mat_bark, mat_cut):
    parts = []
    parts.append(cyl(prefix + "_bark", (0.0, y, z), radius, length,
                     mat_bark, (0.0, math.radians(90.0), 0.0), 16))
    for side in (-1.0, 1.0):
        parts.append(cyl(
            "%s_cut_%s" % (prefix, "l" if side < 0 else "r"),
            (side * (length * 0.5 - 0.004), y, z),
            radius * 0.94, 0.012, mat_cut,
            (0.0, math.radians(90.0), 0.0), 16))
    return parts


parts = []
# Bottom row, middle row and two top logs: a stable pyramid.
for i, y in enumerate((-0.56, 0.0, 0.56)):
    parts += log("bottom_%d" % i, y, 0.19, 0.19, 4.0, M_BARK, M_CUT)
for i, y in enumerate((-0.38, 0.0, 0.38)):
    parts += log("middle_%d" % i, y, 0.56, 0.18, 3.98, M_BARK, M_CUT)
for i, y in enumerate((-0.19, 0.19)):
    parts += log("top_%d" % i, y, 0.93, 0.18, 3.96, M_BARK, M_CUT)

# Chocks at the ends keep the pile from rolling.
for sx in (-1.0, 1.0):
    for sy in (-1.0, 1.0):
        parts.append(box(
            "chock_%d_%d" % (sx, sy),
            (sx * 1.72, sy * 0.66, 0.10),
            (0.16, 0.32, 0.20), M_CUT, 0.02))

# A few sawn branch stubs.
for i, (x, y, z, ang) in enumerate((
    (-1.2, -0.72, 0.30, 22.0),
    (0.6, 0.74, 0.28, -18.0),
    (1.4, -0.32, 0.30, 30.0),
    (-0.5, 0.62, 0.68, -25.0),
)):
    parts.append(cyl(
        "stub_%d" % i, (x, y, z), 0.035, 0.16, M_BARK,
        (0.0, math.radians(90.0), math.radians(ang)), 8))

obj = join(parts, ASSET)

bpy.ops.object.select_all(action="DESELECT")
obj.select_set(True)
ctx.view_layer.objects.active = obj
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
obj.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

finalize(obj)
dedupe_preserving_materials(obj)
assert_material_slots(obj, {"Mat_LogBark", "Mat_SplitWood"})

xs = [v.co.x for v in obj.data.vertices]
ys = [v.co.y for v in obj.data.vertices]
zs = [v.co.z for v in obj.data.vertices]
print(
    "BBOX %.3f %.3f %.3f  minZ %.3f  tris %d"
    % (max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs),
       min(zs), len(obj.data.polygons))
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

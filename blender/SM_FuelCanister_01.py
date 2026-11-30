# -*- coding: utf-8 -*-
# SM_FuelCanister_01 - 20 L soviet fuel canister, 0.35 x 0.18 x 0.48 m
# Origin at the centre of the base (0,0,0), front faces -Y.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_FuelCanister_01"

for obj in list(bpy.data.objects):
    bpy.data.objects.remove(obj, do_unlink=True)
for block in (bpy.data.meshes, bpy.data.materials, bpy.data.cameras, bpy.data.lights, bpy.data.images):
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


M_OLIVE = mat_pbr("Mat_OliveMetal_Worn", (0.28, 0.31, 0.20), 0.65, 0.58)
M_RUBBER = mat_pbr("Mat_RubberSeal", (0.07, 0.07, 0.075), 0.0, 0.85)


def select_only(ob):
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    ctx.view_layer.objects.active = ob


def box(name, center, size, mat, bevel=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
    ob = ctx.object
    ob.name = name
    ob.dimensions = size
    select_only(ob)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0.0:
        mod = ob.modifiers.new("bevel", "BEVEL")
        mod.width = bevel
        mod.segments = 2
        mod.limit_method = "ANGLE"
        bpy.ops.object.modifier_apply(modifier=mod.name)
    ob.data.materials.append(mat)
    return ob


def cyl(name, center, radius, depth, mat, verts=24, axis="Z"):
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=verts, radius=radius, depth=depth, location=center)
    ob = ctx.object
    ob.name = name
    if axis == "Y":
        ob.rotation_euler = (math.radians(90), 0.0, 0.0)
    elif axis == "X":
        ob.rotation_euler = (0.0, math.radians(90), 0.0)
    select_only(ob)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.materials.append(mat)
    return ob


def join(name, objs):
    objs = [o for o in objs if o is not None]
    bpy.ops.object.select_all(action="DESELECT")
    for ob in objs:
        ob.select_set(True)
    ctx.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    ob = ctx.view_layer.objects.active
    ob.name = name
    ob.data.name = name + "_mesh"
    return ob


parts = []

# Body: a flattened 20 L can with bevelled edges.
parts.append(box("body", (0.0, 0.0, 0.210), (0.320, 0.160, 0.340), M_OLIVE, 0.018))
parts.append(box("shoulder", (0.0, 0.0, 0.396), (0.290, 0.140, 0.036), M_OLIVE, 0.012))

# Two stamped ribs around the body.
parts.append(box("rib_low", (0.0, 0.0, 0.140), (0.326, 0.166, 0.012), M_OLIVE, 0.004))
parts.append(box("rib_high", (0.0, 0.0, 0.286), (0.326, 0.166, 0.012), M_OLIVE, 0.004))

# Neck and rubber cap on one side, carry handle on the top.
parts.append(cyl("neck", (0.092, 0.0, 0.430), 0.030, 0.050, M_OLIVE, 20))
parts.append(cyl("cap", (0.092, 0.0, 0.462), 0.036, 0.030, M_RUBBER, 20))

for sx in (-1, 1):
    parts.append(box("handle_post_%d" % sx, (sx * 0.090, 0.0, 0.420),
                     (0.018, 0.028, 0.060), M_OLIVE, 0.004))
parts.append(box("handle_bar", (0.0, 0.0, 0.452), (0.200, 0.026, 0.018), M_OLIVE, 0.006))

root = join(ASSET, parts)
# Bake the transform so local coordinates equal world ones, then drop the can
# onto Z=0 (the bevel raised the body off the number I planned).
select_only(root)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
min_z = min(v.co.z for v in root.data.vertices)
for v in root.data.vertices:
    v.co.z -= min_z
root.data.update()
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
root.name = ASSET
root.data.name = ASSET + "_mesh"

dedupe_preserving_materials(root)
assert_material_slots(root, {"Mat_OliveMetal_Worn", "Mat_RubberSeal"})

select_only(root)
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.mesh.normals_make_consistent(inside=False)
bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.01)
bpy.ops.object.mode_set(mode="OBJECT")
bpy.ops.object.shade_auto_smooth(angle=math.radians(35))

zs = [v.co.z for v in root.data.vertices]
xs = [v.co.x for v in root.data.vertices]
ys = [v.co.y for v in root.data.vertices]
print("BBOX %.3f x %.3f x %.3f  minZ %.3f" % (
    max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs), min(zs)))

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

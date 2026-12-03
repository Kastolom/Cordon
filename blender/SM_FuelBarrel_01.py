# -*- coding: utf-8 -*-
# SM_FuelBarrel_01 - 200 litre steel fuel drum with a screw cap.
# 0.6 x 0.6 x 0.88 m, origin at the centre of the base. Cap is a child mesh.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_FuelBarrel_01"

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


M_RUST = mat_pbr("Mat_RustedSteel", (0.30, 0.15, 0.075), 0.60, 0.70)
M_IRON = mat_pbr("Mat_GreasyIron", (0.075, 0.075, 0.07), 0.80, 0.65)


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


def cyl(name, center, radius, depth, mat, verts=20, rot=(0.0, 0.0, 0.0)):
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


parts = []
parts.append(cyl("body", (0.0, 0.0, 0.44), 0.29, 0.88, M_RUST, 20))
for i, z in enumerate((0.01, 0.28, 0.60, 0.87)):
    parts.append(cyl("rim_%d" % i, (0.0, 0.0, z), 0.302, 0.026, M_IRON, 20))
parts.append(cyl("neck", (0.0, 0.0, 0.89), 0.075, 0.03, M_IRON, 14))
parts.append(cyl("bung", (0.13, 0.13, 0.885), 0.035, 0.02, M_IRON, 10))
parts.append(box("seam", (0.0, -0.292, 0.44), (0.012, 0.012, 0.76), M_IRON, 0.002))

root = join(parts, ASSET)

# Screw cap: separate child, pivot at the neck.
cap_parts = []
cap_parts.append(cyl("cap_body", (0.0, 0.0, 0.905), 0.085, 0.032, M_IRON, 14))
cap_parts.append(box("cap_bar", (0.0, 0.0, 0.925), (0.22, 0.025, 0.012), M_IRON, 0.003))
cap = join(cap_parts, "Barrel_Cap")

bpy.ops.object.select_all(action="DESELECT")
cap.select_set(True)
ctx.view_layer.objects.active = cap
ctx.scene.cursor.location = (0.0, 0.0, 0.89)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")

cap.parent = root
cap.matrix_parent_inverse = root.matrix_world.inverted()

bpy.ops.object.select_all(action="DESELECT")
root.select_set(True)
ctx.view_layer.objects.active = root
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
root.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

finalize(root)
finalize(cap)
dedupe_preserving_materials(root)
dedupe_preserving_materials(cap)
assert_material_slots(root, {"Mat_RustedSteel", "Mat_GreasyIron"})
assert_material_slots(cap, {"Mat_GreasyIron"})

bpy.context.view_layer.update()
for ob in (root, cap):
    xs = [v.co.x for v in ob.data.vertices]
    ys = [v.co.y for v in ob.data.vertices]
    zs = [v.co.z for v in ob.data.vertices]
    print(
        "BBOX %s %.3f %.3f %.3f  minZ %.3f  tris %d  loc %.3f %.3f %.3f"
        % (ob.name, max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs),
           min(zs), len(ob.data.polygons),
           ob.location.x, ob.location.y, ob.location.z)
    )

print("CHILDREN", [c.name for c in root.children])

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

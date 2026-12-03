# -*- coding: utf-8 -*-
# SM_Binoculars_01 - service binoculars on the lookout table.
# Natural proportions, origin at the centre of the base.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_Binoculars_01"

for obj in list(bpy.data.objects):
    bpy.data.objects.remove(obj, do_unlink=True)
for block in (bpy.data.meshes, bpy.data.materials, bpy.data.cameras,
              bpy.data.lights, bpy.data.images, bpy.data.curves):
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


M_BLACK = mat_pbr("Mat_BlackMetal", (0.045, 0.045, 0.05), 0.55, 0.50)
M_RUBBER = mat_pbr("Mat_Rubber", (0.035, 0.035, 0.035), 0.0, 0.90)
M_GLASS = mat_pbr("Mat_Glass", (0.55, 0.65, 0.70), 0.0, 0.10)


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


def cyl(name, center, radius, depth, mat, verts=16, rot=(0.0, 0.0, 0.0)):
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
for sx in (-1.0, 1.0):
    x = sx * 0.046
    parts.append(cyl("tube_%.1f" % sx, (x, 0.0, 0.065), 0.034, 0.140,
                     M_BLACK, 20, (math.radians(90.0), 0.0, 0.0)))
    parts.append(cyl("lens_%.1f" % sx, (x, -0.072, 0.065), 0.030, 0.008,
                     M_GLASS, 20, (math.radians(90.0), 0.0, 0.0)))
    parts.append(cyl("eyecup_%.1f" % sx, (x, 0.074, 0.065), 0.031, 0.018,
                     M_RUBBER, 16, (math.radians(90.0), 0.0, 0.0)))
    parts.append(box("arm_%.1f" % sx, (x * 0.55, 0.02, 0.065),
                     (0.055, 0.06, 0.022), M_BLACK, 0.006))
parts.append(box("bridge", (0.0, 0.0, 0.065), (0.045, 0.075, 0.035), M_BLACK, 0.008))
parts.append(cyl("focus", (0.0, 0.0, 0.115), 0.020, 0.022, M_BLACK, 14))
parts.append(box("strap", (0.0, 0.085, 0.035), (0.20, 0.012, 0.012), M_RUBBER, 0.004,
                 (math.radians(-8.0), 0.0, 0.0)))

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
assert_material_slots(obj, {"Mat_BlackMetal", "Mat_Rubber", "Mat_Glass"})

xs = [v.co.x for v in obj.data.vertices]
ys = [v.co.y for v in obj.data.vertices]
zs = [v.co.z for v in obj.data.vertices]
print("BBOX %.3f %.3f %.3f  minZ %.3f  tris %d"
      % (max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs),
         min(zs), len(obj.data.polygons)))

try:
    bpy.ops.file.pack_all()
except Exception as e:
    print("pack_all failed:", e)

os.makedirs("blender", exist_ok=True)
os.makedirs("Models/fbx", exist_ok=True)
os.makedirs("Models/glb", exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(f"blender/{ASSET}.blend"))
bpy.ops.export_scene.fbx(
    filepath=os.path.abspath(f"Models/fbx/{ASSET}.fbx"), use_selection=False,
    apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
    path_mode="COPY", embed_textures=True)
bpy.ops.export_scene.gltf(
    filepath=os.path.abspath(f"Models/glb/{ASSET}.glb"),
    export_format="GLB", use_selection=False, export_apply=True)
print("MATERIALS", ", ".join(m.name for m in bpy.data.materials))
print("BUILD OK", ASSET)

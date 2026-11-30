# -*- coding: utf-8 -*-
# SM_Gate_01 - rail gate, 1.20 x 0.15 x 1.20 m
# Origin at the hinge axis (left edge, bottom). The leaf swings around it.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_Gate_01"
WIDTH = 1.16
HEIGHT = 1.15
THICK = 0.06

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


M_WOOD = mat_pbr("Mat_WeatheredWood", (0.42, 0.34, 0.24), 0.0, 0.85)
M_STEEL = mat_pbr("Mat_ForgedSteel", (0.22, 0.22, 0.23), 0.9, 0.55)


def select_only(ob):
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    ctx.view_layer.objects.active = ob


def box(name, center, size, mat, rot_y=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
    ob = ctx.object
    ob.name = name
    ob.dimensions = size
    if rot_y:
        ob.rotation_euler = (0.0, math.radians(rot_y), 0.0)
    select_only(ob)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.materials.append(mat)
    return ob


def cyl(name, center, radius, depth, mat, verts=10, axis="Z"):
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
parts.append(box("stile_l", (0.06, 0.0, HEIGHT * 0.5), (0.08, THICK, HEIGHT), M_WOOD))
parts.append(box("stile_r", (WIDTH - 0.06, 0.0, HEIGHT * 0.5), (0.08, THICK, HEIGHT), M_WOOD))
parts.append(box("rail_top", (WIDTH * 0.5, 0.0, 1.04), (WIDTH - 0.08, THICK, 0.08), M_WOOD))
parts.append(box("rail_mid", (WIDTH * 0.5, 0.0, 0.56), (WIDTH - 0.08, THICK, 0.08), M_WOOD))
parts.append(box("rail_low", (WIDTH * 0.5, 0.0, 0.14), (WIDTH - 0.08, THICK, 0.08), M_WOOD))
parts.append(box("brace", (WIDTH * 0.5, 0.0, HEIGHT * 0.5),
                 (math.hypot(WIDTH - 0.16, 0.88), THICK - 0.01, 0.07),
                 M_WOOD, rot_y=-math.degrees(math.atan2(0.88, WIDTH - 0.16))))

for i, z in enumerate((0.22, HEIGHT - 0.22)):
    parts.append(box("hinge_%d" % i, (0.07, 0.0, z), (0.14, THICK + 0.02, 0.035), M_STEEL))
    parts.append(cyl("pin_%d" % i, (0.012, 0.0, z), 0.010, 0.10, M_STEEL, 8))

parts.append(box("latch", (WIDTH - 0.02, 0.0, 0.62), (0.10, THICK + 0.03, 0.035), M_STEEL))
parts.append(cyl("latch_pin", (WIDTH + 0.02, 0.0, 0.62), 0.008, 0.09, M_STEEL, 8))

root = join(ASSET, parts)
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
root.name = ASSET
root.data.name = ASSET + "_mesh"

dedupe_preserving_materials(root)
assert_material_slots(root, {"Mat_WeatheredWood", "Mat_ForgedSteel"})

select_only(root)
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.mesh.normals_make_consistent(inside=False)
bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.01)
bpy.ops.object.mode_set(mode="OBJECT")
bpy.ops.object.shade_auto_smooth(angle=math.radians(40))

xs = [v.co.x for v in root.data.vertices]
zs = [v.co.z for v in root.data.vertices]
print("BBOX x %.3f  z %.3f  minZ %.3f  minX %.3f" % (
    max(xs) - min(xs), max(zs) - min(zs), min(zs), min(xs)))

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
print("BUILD OK", ASSET)

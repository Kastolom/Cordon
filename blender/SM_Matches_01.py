# -*- coding: utf-8 -*-
# SM_Matches_01 - matchbox with sliding sleeve, 0.05 x 0.035 x 0.015 m
# Origin at the centre of the base (0,0,0), front faces -Y.
import bpy, bmesh, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_Matches_01"

for obj in list(bpy.data.objects):
    bpy.data.objects.remove(obj, do_unlink=True)
for block in (bpy.data.meshes, bpy.data.materials, bpy.data.cameras, bpy.data.lights, bpy.data.images):
    for item in list(block):
        block.remove(item)

ctx = bpy.context
scene = ctx.scene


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


M_PAPER = mat_pbr("Mat_Paper", (0.72, 0.68, 0.55), 0.0, 0.85)
M_WOOD = mat_pbr("Mat_RoughWood", (0.45, 0.36, 0.24), 0.0, 0.80)


def box(name, center, size, mat):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
    ob = ctx.object
    ob.name = name
    ob.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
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


def finalize(ob):
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    ctx.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.01)
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.ops.object.shade_auto_smooth(angle=math.radians(35))


# Sleeve: five thin walls, open on -X so the tray is exposed when it slides +X.
sleeve_parts = [
    box("sl_top", (0.0, 0.0, 0.014), (0.050, 0.035, 0.002), M_PAPER),
    box("sl_bottom", (0.0, 0.0, 0.001), (0.050, 0.035, 0.002), M_PAPER),
    box("sl_front", (0.0, -0.0165, 0.0075), (0.050, 0.002, 0.015), M_PAPER),
    box("sl_back", (0.0, 0.0165, 0.0075), (0.050, 0.002, 0.015), M_PAPER),
    box("sl_closed", (0.024, 0.0, 0.0075), (0.002, 0.035, 0.015), M_PAPER),
]
sleeve = join("Matches_Sleeve", sleeve_parts)
bpy.context.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
sleeve.name = "Matches_Sleeve"
sleeve.data.name = "Matches_Sleeve_mesh"

# Tray + eight matches; heads sit on the -X side so they are visible when open.
root_parts = [box("tray", (0.0, 0.0, 0.0075), (0.046, 0.032, 0.013), M_PAPER)]
for i in range(8):
    y = -0.012 + i * 0.0034
    root_parts.append(box(f"match_{i}", (-0.001, y, 0.0112), (0.036, 0.0022, 0.0022), M_WOOD))
    root_parts.append(box(f"head_{i}", (-0.019, y, 0.0112), (0.0035, 0.0034, 0.0034), M_WOOD))
root = join(ASSET, root_parts)
bpy.context.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
root.name = ASSET
root.data.name = ASSET + "_mesh"

sleeve.parent = root
sleeve.matrix_parent_inverse = root.matrix_world.inverted()

dedupe_preserving_materials(root)
dedupe_preserving_materials(sleeve)
assert_material_slots(root, {"Mat_Paper", "Mat_RoughWood"})
assert_material_slots(sleeve, {"Mat_Paper"})
finalize(root)
finalize(sleeve)

# Exact bbox: 0.05 x 0.035 x 0.015, base on Z=0.
xs = [v.co.x for v in root.data.vertices]
ys = [v.co.y for v in root.data.vertices]
zs = [v.co.z for v in root.data.vertices]
print("ROOT BBOX", max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs), "minZ", min(zs))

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

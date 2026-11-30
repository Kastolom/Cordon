# -*- coding: utf-8 -*-
# SM_WoodChunk_01 - short round buck (unsplit log) for the wood cycle
# 0.16 x 0.30 x 0.16 m, cylinder lies along Y, origin at bottom centre (0,0,0)
import bpy, bmesh, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_WoodChunk_01"
LENGTH = 0.30
RADIUS = 0.080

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


M_BARK = mat_pbr("Mat_BirchBark", (0.62, 0.60, 0.54), 0.0, 0.85)
M_WOOD = mat_pbr("Mat_SplitWood", (0.78, 0.68, 0.52), 0.0, 0.80)

# Buck lying along Y: the axe splits the visible end faces.
bpy.ops.mesh.primitive_cylinder_add(
    vertices=20, radius=RADIUS, depth=LENGTH,
    location=(0.0, 0.0, RADIUS))
body = ctx.object
body.name = ASSET
body.rotation_euler = (math.radians(90), 0.0, 0.0)
bpy.ops.object.select_all(action="DESELECT")
body.select_set(True)
ctx.view_layer.objects.active = body
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

# Slightly oval cross-section, as a real trunk is never round.
body.scale = (1.03, 1.0, 0.94)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

# The oval squeezed the bottom below the floor: drop the mesh back onto Z=0.
min_z = min(v.co.z for v in body.data.vertices)
for v in body.data.vertices:
    v.co.z -= min_z
body.data.update()
body.data.name = ASSET + "_mesh"

body.data.materials.append(M_BARK)   # slot 0: bark on the sides
body.data.materials.append(M_WOOD)   # slot 1: sawn end faces

bm = bmesh.new()
bm.from_mesh(body.data)
for f in bm.faces:
    if abs(f.normal.y) > 0.85:
        f.material_index = 1
    else:
        f.material_index = 0
bm.to_mesh(body.data)
bm.free()

ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")

dedupe_preserving_materials(body)
assert_material_slots(body, {"Mat_BirchBark", "Mat_SplitWood"})

bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.mesh.normals_make_consistent(inside=False)
bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.01)
bpy.ops.object.mode_set(mode="OBJECT")
bpy.ops.object.shade_auto_smooth(angle=math.radians(40))

xs = [v.co.x for v in body.data.vertices]
ys = [v.co.y for v in body.data.vertices]
zs = [v.co.z for v in body.data.vertices]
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

# -*- coding: utf-8 -*-
# SM_BurzhuykaStove_01 - welded iron stove with a top plate and stove pipe.
# 0.45 x 0.65 x 0.60 m, origin at the centre of the base, door towards -Y.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_BurzhuykaStove_01"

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


M_IRON = mat_pbr("Mat_CastIron", (0.10, 0.10, 0.105), 0.70, 0.62)
M_STEEL = mat_pbr("Mat_Steel_Handle", (0.22, 0.23, 0.24), 0.85, 0.40)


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


parts = []

# --------------------------------------------------------------- body
parts.append(box("body", (0.0, 0.0, 0.300), (0.400, 0.480, 0.400), M_IRON, 0.012))
parts.append(box("top_plate", (0.0, 0.0, 0.505), (0.440, 0.520, 0.030), M_IRON, 0.008))
parts.append(cyl("hotplate", (0.0, 0.0, 0.526), 0.145, 0.020, M_IRON, (0.0, 0.0, 0.0), 18))

# Legs.
for sx, sy in ((-1, -1), (-1, 1), (1, -1), (1, 1)):
    parts.append(box("leg_%.0f_%.0f" % (sx, sy),
                     (sx * 0.160, sy * 0.190, 0.050),
                     (0.050, 0.050, 0.100), M_IRON, 0.004))

# Door frame, ashpit and flue collar.
parts.append(box("door_frame", (0.0, -0.248, 0.340), (0.300, 0.030, 0.300), M_IRON, 0.006))
parts.append(box("ash_frame", (0.0, -0.248, 0.160), (0.300, 0.030, 0.080), M_IRON, 0.005))
parts.append(box("ash_plate", (0.0, -0.266, 0.160), (0.240, 0.014, 0.060), M_IRON, 0.003))
parts.append(cyl("flue_collar", (0.0, 0.080, 0.560), 0.062, 0.040, M_IRON, (0.0, 0.0, 0.0), 14))
parts.append(cyl("stove_pipe", (0.0, 0.080, 0.585), 0.050, 0.090, M_IRON, (0.0, 0.0, 0.0), 14))

# Handles and damper.
parts.append(box("handle", (0.0, -0.282, 0.370), (0.180, 0.030, 0.018), M_STEEL, 0.004))
parts.append(cyl("damper", (0.185, -0.245, 0.200), 0.022, 0.018, M_STEEL,
                 (math.radians(90.0), 0.0, 0.0), 10))
parts.append(box("damper_lever", (0.185, -0.262, 0.200), (0.070, 0.012, 0.010),
                 M_STEEL, 0.002, (math.radians(20.0), 0.0, 0.0)))

root = join(parts, ASSET)

# --------------------------------------------------------------- door child
HINGE = (-0.150, -0.266, 0.190)
door_parts = []
door_parts.append(box("door", (0.150, -0.266, 0.340), (0.300, 0.020, 0.280), M_IRON, 0.006))
door_parts.append(box("door_window", (0.150, -0.279, 0.365), (0.140, 0.010, 0.120), M_STEEL, 0.002))
door_parts.append(box("door_handle", (0.280, -0.286, 0.300), (0.030, 0.020, 0.060), M_STEEL, 0.002))
door = join(door_parts, "Burzhuyka_Door")
bpy.ops.object.select_all(action="DESELECT")
door.select_set(True)
ctx.view_layer.objects.active = door
ctx.scene.cursor.location = HINGE
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
door.parent = root
door.matrix_parent_inverse = root.matrix_world.inverted()

# Root origin at the base centre.
bpy.ops.object.select_all(action="DESELECT")
root.select_set(True)
ctx.view_layer.objects.active = root
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
root.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

finalize(root)
finalize(door)

dedupe_preserving_materials(root)
dedupe_preserving_materials(door)
assert_material_slots(root, {"Mat_CastIron", "Mat_Steel_Handle"})

bpy.context.view_layer.update()
xs = []
ys = []
zs = []
tris = 0
for ob in (root, door):
    for v in ob.data.vertices:
        w = ob.matrix_world @ v.co
        xs.append(w.x)
        ys.append(w.y)
        zs.append(w.z)
    tris += len(ob.data.polygons)
print(
    "BBOX %.3f %.3f %.3f  minY %.3f maxY %.3f minZ %.3f  tris %d  doorLocal %s"
    % (
        max(xs) - min(xs),
        max(ys) - min(ys),
        max(zs) - min(zs),
        min(ys),
        max(ys),
        min(zs),
        tris,
        tuple(round(v, 3) for v in door.location),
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

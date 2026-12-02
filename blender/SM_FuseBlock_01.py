# -*- coding: utf-8 -*-
# SM_FuseBlock_01 - sealed high-voltage fuse box with a hinged lid.
# 0.30 x 0.15 x 0.20 m, origin at the centre of the base, front towards -Y.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_FuseBlock_01"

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


M_METAL = mat_pbr("Mat_GalvanizedMetal", (0.58, 0.60, 0.62), 0.85, 0.40)
M_PORC = mat_pbr("Mat_Porcelain", (0.90, 0.86, 0.77), 0.0, 0.15)


def box(name, center, size, mat, bevel=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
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


# --------------------------------------------------------------- body tray
root_parts = []
root_parts.append(box("bottom", (0.0, 0.0, 0.010), (0.300, 0.150, 0.020), M_METAL, 0.004))
root_parts.append(box("wall_front", (0.0, -0.070, 0.095), (0.300, 0.012, 0.160), M_METAL, 0.004))
root_parts.append(box("wall_back", (0.0, 0.070, 0.095), (0.300, 0.012, 0.160), M_METAL, 0.004))
root_parts.append(box("wall_left", (-0.144, 0.0, 0.095), (0.012, 0.140, 0.160), M_METAL, 0.004))
root_parts.append(box("wall_right", (0.144, 0.0, 0.095), (0.012, 0.140, 0.160), M_METAL, 0.004))

# Three porcelain fuses with metal caps.
for i, x in enumerate((-0.080, 0.0, 0.080)):
    root_parts.append(cyl("fuse_%d" % i, (x, 0.0, 0.090), 0.022, 0.115, M_PORC,
                          (0.0, 0.0, 0.0), 14))
    root_parts.append(cyl("fuse_%d_cap_top" % i, (x, 0.0, 0.148), 0.023, 0.012, M_METAL,
                          (0.0, 0.0, 0.0), 12))
    root_parts.append(cyl("fuse_%d_cap_bottom" % i, (x, 0.0, 0.032), 0.023, 0.012, M_METAL,
                          (0.0, 0.0, 0.0), 12))

# Terminals and bus bars on the front wall.
for i, x in enumerate((-0.095, -0.032, 0.032, 0.095)):
    root_parts.append(box("terminal_%d" % i, (x, -0.079, 0.060),
                          (0.026, 0.012, 0.030), M_METAL, 0.002))
root_parts.append(box("bus", (0.0, -0.081, 0.105), (0.240, 0.010, 0.018), M_METAL, 0.002))

# Soot hints at the corners.
for side in (-1, 1):
    root_parts.append(box("soot_%d" % side, (side * 0.128, -0.078, 0.168),
                          (0.035, 0.006, 0.018), M_PORC, 0.002))

root = join(root_parts, ASSET)

# --------------------------------------------------------------- lid
LID_PIVOT = (0.0, 0.075, 0.188)
lid_parts = []
lid_parts.append(box("lid_plate", (0.0, 0.005, 0.190), (0.310, 0.160, 0.020),
                     M_METAL, 0.004))
lid_parts.append(box("lid_lip", (0.0, -0.075, 0.190), (0.310, 0.016, 0.024),
                     M_METAL, 0.002))
lid = join(lid_parts, "FuseBlock_Lid")
bpy.ops.object.select_all(action="DESELECT")
lid.select_set(True)
ctx.view_layer.objects.active = lid
ctx.scene.cursor.location = LID_PIVOT
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
lid.parent = root
lid.matrix_parent_inverse = root.matrix_world.inverted()

# Root origin at the base centre.
bpy.ops.object.select_all(action="DESELECT")
root.select_set(True)
ctx.view_layer.objects.active = root
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
root.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

finalize(root)
finalize(lid)

dedupe_preserving_materials(root)
dedupe_preserving_materials(lid)
assert_material_slots(root, {"Mat_GalvanizedMetal", "Mat_Porcelain"})

bpy.context.view_layer.update()
xs = []
ys = []
zs = []
tris = 0
for ob in (root, lid):
    for v in ob.data.vertices:
        w = ob.matrix_world @ v.co
        xs.append(w.x)
        ys.append(w.y)
        zs.append(w.z)
    tris += len(ob.data.polygons)
print(
    "BBOX %.3f %.3f %.3f  minY %.3f maxY %.3f minZ %.3f  tris %d  lidLocal %s"
    % (
        max(xs) - min(xs),
        max(ys) - min(ys),
        max(zs) - min(zs),
        min(ys),
        max(ys),
        min(zs),
        tris,
        tuple(round(v, 3) for v in lid.location),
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

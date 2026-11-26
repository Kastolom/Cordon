# -*- coding: utf-8 -*-
# SM_HandSaw_01 - bow saw lying flat, 0.18 x 0.70 x 0.12 m
# Origin at the centre of the base (0,0,0). Blade edge faces -X, length along Y.
import bpy, bmesh, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_HandSaw_01"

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


M_STEEL = mat_pbr("Mat_BluedSteel", (0.16, 0.18, 0.21), 0.85, 0.32)
M_WOOD = mat_pbr("Mat_RoughWood", (0.45, 0.36, 0.24), 0.0, 0.85)
M_NAIL = mat_pbr("Mat_RustyNail", (0.33, 0.22, 0.14), 0.80, 0.50)


def box(name, center, size, mat):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
    ob = ctx.object
    ob.name = name
    ob.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    ob.data.materials.append(mat)
    return ob


def cyl(name, center, radius, depth, mat, axis="Z", verts=12):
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


def saw_blade(name, x_back, x_edge, y0, y1, teeth, tooth_depth, thickness, z_center, mat):
    """Flat blade with a saw-tooth cutting edge, solidified along Z."""
    step = (y1 - y0) / teeth
    outline = [(x_back, y0), (x_edge, y0)]
    for i in range(teeth):
        outline.append((x_edge - tooth_depth, y0 + step * (i + 0.5)))
        outline.append((x_edge, y0 + step * (i + 1)))
    outline.append((x_back, y1))

    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    verts = [bm.verts.new((x, y, z_center)) for x, y in outline]
    bm.faces.new(verts)
    bm.to_mesh(mesh)
    bm.free()

    ob = bpy.data.objects.new(name, mesh)
    ctx.collection.objects.link(ob)
    ctx.view_layer.objects.active = ob

    bpy.ops.object.modifier_add(type="SOLIDIFY")
    mod = ob.modifiers[-1]
    mod.thickness = thickness
    mod.offset = 0.0
    bpy.ops.object.modifier_apply(modifier=mod.name)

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
    bpy.ops.mesh.quads_convert_to_tris(quad_method="BEAUTY", ngon_method="BEAUTY")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.01)
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.ops.object.shade_auto_smooth(angle=math.radians(35))


def fit_bbox(ob, size_x, size_y, size_z):
    """Scale about the base centre so the mesh hits the exact spec envelope."""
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


# --- Bow frame -------------------------------------------------------------
ARM_Y = 0.33
parts = [
    box("arm_front", (-0.005, -ARM_Y, 0.007), (0.160, 0.018, 0.014), M_STEEL),
    box("arm_back", (-0.005, ARM_Y, 0.007), (0.160, 0.018, 0.014), M_STEEL),
]

# Blade between the arm tips, teeth toward -X.
parts.append(
    saw_blade(
        "blade",
        x_back=-0.030,
        x_edge=-0.078,
        y0=-0.321,
        y1=0.321,
        teeth=36,
        tooth_depth=0.005,
        thickness=0.0016,
        z_center=0.0068,
        mat=M_STEEL,
    )
)

# Blade pins through each arm.
for side, y in (("front", -ARM_Y), ("back", ARM_Y)):
    parts.append(cyl("pin_" + side, (-0.060, y, 0.010), 0.006, 0.022, M_NAIL, verts=10))

# Tension rod in the frame plane, with turnbuckle and wing nut on it.
parts.append(cyl("tension_rod", (0.075, 0.0, 0.007), 0.0045, 0.642, M_NAIL, axis="Y", verts=10))
parts.append(box("turnbuckle", (0.075, 0.0, 0.007), (0.018, 0.030, 0.014), M_NAIL))
parts.append(box("wing_nut", (0.075, 0.0, 0.007), (0.026, 0.008, 0.026), M_NAIL))

# Wooden grip standing on the front arm (ends up at the top when the saw leans).
parts.append(cyl("grip", (-0.005, -ARM_Y, 0.064), 0.0165, 0.100, M_WOOD, verts=14))
parts.append(cyl("grip_ferrule", (-0.005, -ARM_Y, 0.020), 0.0190, 0.012, M_STEEL, verts=14))
parts.append(cyl("grip_cap", (-0.005, -ARM_Y, 0.111), 0.0180, 0.010, M_WOOD, verts=14))

saw = join(ASSET, parts)
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
saw.name = ASSET
saw.data.name = ASSET + "_mesh"

dedupe_preserving_materials(saw)
assert_material_slots(saw, {"Mat_BluedSteel", "Mat_RoughWood", "Mat_RustyNail"})
finalize(saw)

# Spec envelope: 0.18 x 0.70 x 0.12 (X thickness, Y length, Z height).
fit_bbox(saw, 0.18, 0.70, 0.12)
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
saw.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

xs = [v.co.x for v in saw.data.vertices]
ys = [v.co.y for v in saw.data.vertices]
zs = [v.co.z for v in saw.data.vertices]
print(
    "BBOX %.4f %.4f %.4f  minZ %.4f  tris %d"
    % (
        max(xs) - min(xs),
        max(ys) - min(ys),
        max(zs) - min(zs),
        min(zs),
        len(saw.data.polygons),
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

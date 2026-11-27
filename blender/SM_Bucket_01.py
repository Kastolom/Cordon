# -*- coding: utf-8 -*-
# SM_Bucket_01 - galvanized bucket with a folded bail handle, 0.28 x 0.28 x 0.29 m
# Origin at the centre of the base (0,0,0), front faces -Y.
# Children: Bucket_Handle (pivot on the rim), Bucket_Snow (pivot at its base,
# scale along local Z to show how much snow is left).
import bpy, bmesh, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_Bucket_01"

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


M_GALV = mat_pbr("Mat_GalvanizedMetal", (0.66, 0.68, 0.69), 0.85, 0.42)
M_SNOW = mat_pbr("Mat_Snow", (0.93, 0.95, 0.97), 0.0, 0.65)
M_WATER = mat_pbr("Mat_Water", (0.16, 0.27, 0.30), 0.0, 0.06)


def select_only(ob):
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    ctx.view_layer.objects.active = ob


def box(name, center, size, mat):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
    ob = ctx.object
    ob.name = name
    ob.dimensions = size
    select_only(ob)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    ob.data.materials.append(mat)
    return ob


def cyl(name, center, radius, depth, mat, verts=32, axis="Z"):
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


def torus(name, center, major, minor, mat, seg=48, ring=12):
    bpy.ops.mesh.primitive_torus_add(
        major_radius=major, minor_radius=minor,
        major_segments=seg, minor_segments=ring, location=center)
    ob = ctx.object
    ob.name = name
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
    select_only(ob)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.01)
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.ops.object.shade_auto_smooth(angle=math.radians(40))


# ---------------- BODY ----------------
BODY_H = 0.28
R_BOTTOM = 0.115
R_TOP = 0.140
WALL = 0.005

bpy.ops.mesh.primitive_cone_add(
    vertices=48, radius1=R_BOTTOM, radius2=R_TOP, depth=BODY_H,
    location=(0.0, 0.0, BODY_H * 0.5), end_fill_type="NGON")
body = ctx.object
body.name = "bucket_body"

# Open the mouth: drop the top cap, then give the shell a wall thickness.
# The cone mesh is local, so find the highest +Z face instead of using BODY_H.
bm = bmesh.new()
bm.from_mesh(body.data)
top_z = max(f.calc_center_median().z for f in bm.faces if f.normal.z > 0.7)
cap = [f for f in bm.faces
       if f.normal.z > 0.7 and abs(f.calc_center_median().z - top_z) < 0.005]
print("MOUTH CAP REMOVED", len(cap), "at local z", round(top_z, 4))
bmesh.ops.delete(bm, geom=cap, context="FACES")
bm.to_mesh(body.data)
bm.free()

select_only(body)
mod = body.modifiers.new("wall", "SOLIDIFY")
mod.thickness = WALL
mod.offset = -1.0
mod.use_rim = True
bpy.ops.object.modifier_apply(modifier=mod.name)
body.data.materials.append(M_GALV)

rim = torus("bucket_rim", (0.0, 0.0, BODY_H), R_TOP, 0.005, M_GALV, 48, 10)
rim.scale = (1.0, 1.0, 0.9)
select_only(rim)
bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)

root = join(ASSET, [body, rim])
scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
root.name = ASSET
root.data.name = ASSET + "_mesh"

# ---------------- EARS (lugs the bail passes through) ----------------
EAR_X = 0.1435
EAR_Z = BODY_H + 0.008
ear_parts = []
for sx in (-1, 1):
    ear_parts.append(box("ear_tab_%d" % sx,
                         (sx * EAR_X, 0.0, 0.264),
                         (0.012, 0.026, 0.038), M_GALV))
    ring = torus("ear_ring_%d" % sx,
                 (sx * (EAR_X + 0.006), 0.0, EAR_Z),
                 0.011, 0.0028, M_GALV, 20, 8)
    # Hole axis along X: the bail slides through the eye.
    ring.rotation_euler = (0.0, math.radians(90), 0.0)
    select_only(ring)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ear_parts.append(ring)

ears = join("Bucket_Ears", ear_parts)
scene.cursor.location = (0.0, 0.0, EAR_Z)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
ears.name = "Bucket_Ears"
ears.data.name = "Bucket_Ears_mesh"

# ---------------- HANDLE (bail folded flat on the rim) ----------------
HANDLE_Z = EAR_Z
HANDLE_R = 0.150
HANDLE_TUBE = 0.005
segments = 12
handle_parts = []
for i in range(segments):
    a0 = math.pi * i / segments
    a1 = math.pi * (i + 1) / segments
    p0 = (math.cos(a0) * HANDLE_R, math.sin(a0) * HANDLE_R, HANDLE_Z)
    p1 = (math.cos(a1) * HANDLE_R, math.sin(a1) * HANDLE_R, HANDLE_Z)
    mid = ((p0[0] + p1[0]) * 0.5, (p0[1] + p1[1]) * 0.5, HANDLE_Z)
    length = math.sqrt((p1[0] - p0[0]) ** 2 + (p1[1] - p0[1]) ** 2)
    seg = cyl("handle_%d" % i, mid, HANDLE_TUBE, length, M_GALV, 10)
    angle = math.atan2(p1[1] - p0[1], p1[0] - p0[0])
    seg.rotation_euler = (0.0, math.radians(90), angle)
    select_only(seg)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    handle_parts.append(seg)

# Straight legs thread the bail ends through the ear eyes (hole axis X).
for sx in (-1, 1):
    leg = cyl("handle_leg_%d" % sx, (sx * 0.1445, 0.0, HANDLE_Z),
              0.0048, 0.015, M_GALV, 10, axis="X")
    handle_parts.append(leg)

handle = join("Bucket_Handle", handle_parts)
scene.cursor.location = (0.0, 0.0, HANDLE_Z)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
handle.name = "Bucket_Handle"
handle.data.name = "Bucket_Handle_mesh"

# ---------------- SNOW ----------------
SNOW_Z0 = 0.020
SNOW_TOP = 0.250
snow = cyl("snow_body", (0.0, 0.0, (SNOW_Z0 + SNOW_TOP) * 0.5),
           0.112, SNOW_TOP - SNOW_Z0, M_SNOW, 32)
bpy.ops.mesh.primitive_uv_sphere_add(
    segments=32, ring_count=12, radius=0.112,
    location=(0.0, 0.0, SNOW_TOP))
dome = ctx.object
dome.name = "snow_dome"
dome.scale = (1.0, 1.0, 0.22)
select_only(dome)
bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
dome.data.materials.append(M_SNOW)
snow = join("Bucket_Snow", [snow, dome])
scene.cursor.location = (0.0, 0.0, SNOW_Z0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
snow.name = "Bucket_Snow"
snow.data.name = "Bucket_Snow_mesh"

# ---------------- WATER (hidden until the snow melts) ----------------
WATER_Z0 = 0.020
WATER_TOP = 0.245
water = cyl("water_body", (0.0, 0.0, (WATER_Z0 + WATER_TOP) * 0.5),
            0.106, WATER_TOP - WATER_Z0, M_WATER, 32)
water.name = "Bucket_Water"
water.data.name = "Bucket_Water_mesh"
scene.cursor.location = (0.0, 0.0, WATER_Z0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
water.name = "Bucket_Water"
water.data.name = "Bucket_Water_mesh"

handle.parent = root
handle.matrix_parent_inverse = root.matrix_world.inverted()
snow.parent = root
snow.matrix_parent_inverse = root.matrix_world.inverted()
water.parent = root
water.matrix_parent_inverse = root.matrix_world.inverted()
ears.parent = root
ears.matrix_parent_inverse = root.matrix_world.inverted()

dedupe_preserving_materials(root)
dedupe_preserving_materials(handle)
dedupe_preserving_materials(snow)
dedupe_preserving_materials(water)
dedupe_preserving_materials(ears)
assert_material_slots(root, {"Mat_GalvanizedMetal"})
assert_material_slots(handle, {"Mat_GalvanizedMetal"})
assert_material_slots(snow, {"Mat_Snow"})
assert_material_slots(water, {"Mat_Water"})
assert_material_slots(ears, {"Mat_GalvanizedMetal"})
finalize(root)
finalize(handle)
finalize(snow)
finalize(water)
finalize(ears)

xs = [v.co.x for v in root.data.vertices]
ys = [v.co.y for v in root.data.vertices]
zs = [v.co.z for v in root.data.vertices]
print("ROOT BBOX %.3f x %.3f x %.3f" % (
    max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs)))
print("SNOW BBOX z %.3f..%.3f" % (
    min(v.co.z for v in snow.data.vertices) + SNOW_Z0,
    max(v.co.z for v in snow.data.vertices) + SNOW_Z0))
print("WATER BBOX z %.3f..%.3f" % (
    min(v.co.z for v in water.data.vertices) + WATER_Z0,
    max(v.co.z for v in water.data.vertices) + WATER_Z0))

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

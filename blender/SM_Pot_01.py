# -*- coding: utf-8 -*-
# SM_Pot_01 - sooty cast-iron cauldron with a hinged lid.
# Body ~0.22 x 0.20 x 0.17 m, origin at the centre of the base (0,0,0).
# The lid is a separate child object "Pot_Lid" with its pivot on the hinge.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_Pot_01"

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


M_IRON = mat_pbr("Mat_CastIron", (0.055, 0.055, 0.058), 0.0, 0.75)
M_STEEL = mat_pbr("Mat_Steel_Handle", (0.42, 0.42, 0.44), 0.85, 0.35)


def frustum(name, z_base, depth, r1, r2, mat, sides=16):
    bpy.ops.mesh.primitive_cone_add(
        vertices=sides,
        radius1=r1,
        radius2=r2,
        depth=depth,
        location=(0.0, 0.0, z_base + depth * 0.5),
    )
    ob = ctx.object
    ob.name = name
    ob.data.materials.append(mat)
    return ob


body_parts = []

# Belly and shoulder: a squat cauldron.
body_parts.append(frustum("belly", 0.0, 0.058, 0.074, 0.094, M_IRON))
body_parts.append(frustum("shoulder", 0.058, 0.070, 0.094, 0.081, M_IRON))

# Rim.
bpy.ops.mesh.primitive_torus_add(
    major_radius=0.086, minor_radius=0.006,
    major_segments=18, minor_segments=8,
    location=(0.0, 0.0, 0.128),
)
rim = ctx.object
rim.name = "rim"
rim.data.materials.append(M_IRON)
body_parts.append(rim)

# Two lug ears.
for side, x in (("l", -0.086), ("r", 0.086)):
    bpy.ops.mesh.primitive_torus_add(
        major_radius=0.016, minor_radius=0.005,
        major_segments=10, minor_segments=6,
        location=(x, 0.0, 0.112),
        rotation=(0.0, math.radians(90.0), 0.0),
    )
    ear = ctx.object
    ear.name = "ear_" + side
    ear.data.materials.append(M_STEEL)
    body_parts.append(ear)

# Wire bail folded low over the pot.
curve_data = bpy.data.curves.new("bail_curve", type="CURVE")
curve_data.dimensions = "3D"
curve_data.bevel_depth = 0.0055
curve_data.bevel_resolution = 1
spline = curve_data.splines.new("POLY")
steps = 12
points = []
for i in range(steps + 1):
    t = -1.0 + 2.0 * i / steps
    points.append((0.086 * t, 0.0, 0.116 + 0.052 * (1.0 - t * t)))
spline.points.add(len(points) - 1)
for point, co in zip(spline.points, points):
    point.co = (co[0], co[1], co[2], 1.0)

bail = bpy.data.objects.new("bail", curve_data)
ctx.collection.objects.link(bail)
bpy.ops.object.select_all(action="DESELECT")
bail.select_set(True)
ctx.view_layer.objects.active = bail
bpy.ops.object.convert(target="MESH")
bail = ctx.object
bail.data.materials.append(M_STEEL)
body_parts.append(bail)

bpy.ops.object.select_all(action="DESELECT")
for ob in body_parts:
    ob.select_set(True)
ctx.view_layer.objects.active = body_parts[0]
bpy.ops.object.join()
body = ctx.view_layer.objects.active
body.name = ASSET
body.data.name = ASSET + "_mesh"

ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")

# Lid: a shallow disc with a knob, kept as a separate object.
bpy.ops.mesh.primitive_cylinder_add(
    vertices=18, radius=0.090, depth=0.014, location=(0.0, 0.0, 0.138))
lid_disc = ctx.object
lid_disc.name = "lid_disc"
lid_disc.data.materials.append(M_IRON)

bpy.ops.mesh.primitive_cylinder_add(
    vertices=10, radius=0.017, depth=0.022, location=(0.0, 0.0, 0.154))
knob = ctx.object
knob.name = "lid_knob"
knob.data.materials.append(M_STEEL)

bpy.ops.object.select_all(action="DESELECT")
lid_disc.select_set(True)
knob.select_set(True)
ctx.view_layer.objects.active = lid_disc
bpy.ops.object.join()
lid = ctx.view_layer.objects.active
lid.name = "Pot_Lid"
lid.data.name = "Pot_Lid_mesh"

# Pivot on the hinge at the back rim.
ctx.scene.cursor.location = (0.0, 0.086, 0.132)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")

lid.parent = body
lid.matrix_parent_inverse = body.matrix_world.inverted()

dedupe_preserving_materials(body)
assert_material_slots(body, {"Mat_CastIron", "Mat_Steel_Handle"})
dedupe_preserving_materials(lid)
assert_material_slots(lid, {"Mat_CastIron", "Mat_Steel_Handle"})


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


finalize(body)
finalize(lid)

body.location = (0.0, 0.0, 0.0)
body.rotation_euler = (0.0, 0.0, 0.0)
body.scale = (1.0, 1.0, 1.0)

xs = [v.co.x for v in body.data.vertices]
ys = [v.co.y for v in body.data.vertices]
zs = [v.co.z for v in body.data.vertices]
print(
    "BODY BBOX %.4f %.4f %.4f  minZ %.4f  tris %d"
    % (
        max(xs) - min(xs),
        max(ys) - min(ys),
        max(zs) - min(zs),
        min(zs),
        len(body.data.polygons),
    )
)
print("LID %s tris %d" % (lid.name, len(lid.data.polygons)))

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

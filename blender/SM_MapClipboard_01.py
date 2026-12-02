# -*- coding: utf-8 -*-
# SM_MapClipboard_01 - plywood clipboard with a topographic map and an Adrianov compass.
# 0.32 x 0.24 x 0.02 m, origin at the centre of the base, face towards -Y.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_MapClipboard_01"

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


M_PLYWOOD = mat_pbr("Mat_Plywood", (0.60, 0.44, 0.27), 0.0, 0.70)
M_PAPER = mat_pbr("Mat_PaperMap", (0.82, 0.78, 0.62), 0.0, 0.80)
M_BAKELITE = mat_pbr("Mat_Bakelite", (0.075, 0.070, 0.065), 0.0, 0.35)
M_BRASS = mat_pbr("Mat_Brass", (0.70, 0.53, 0.24), 0.90, 0.35)


def box(name, center, size, mat, bevel=0.0, rot=(0.0, 0.0, 0.0), segs=2):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center, rotation=rot)
    ob = ctx.object
    ob.name = name
    ob.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0.0:
        bpy.ops.object.modifier_add(type="BEVEL")
        mod = ob.modifiers[-1]
        mod.width = bevel
        mod.segments = segs
        bpy.ops.object.modifier_apply(modifier=mod.name)
    if any(abs(a) > 1e-6 for a in rot):
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    ob.data.materials.append(mat)
    return ob


def cyl(name, center, radius, depth, mat, verts=20, rot=(0.0, 0.0, 0.0)):
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=verts, radius=radius, depth=depth, location=center, rotation=rot
    )
    ob = ctx.object
    ob.name = name
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.materials.append(mat)
    return ob


def torus(name, center, major, minor, mat, maj_seg=24, min_seg=6):
    bpy.ops.mesh.primitive_torus_add(
        major_radius=major, minor_radius=minor,
        major_segments=maj_seg, minor_segments=min_seg,
        location=center,
    )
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


# --- board, map sheet and printed ink -------------------------------------
parts = []
parts.append(box("board", (0.0, 0.0, 0.002), (0.320, 0.240, 0.004), M_PLYWOOD, 0.003, segs=3))
parts.append(box("map_sheet", (0.0, 0.0, 0.00435), (0.288, 0.202, 0.0007), M_PAPER, 0.0012, segs=2))

INK_Z = 0.00495
INK_T = 0.0004


def ink(name, x0, y0, x1, y1, width):
    dx = x1 - x0
    dy = y1 - y0
    length = math.hypot(dx, dy)
    angle = math.atan2(dy, dx)
    return box(name, ((x0 + x1) * 0.5, (y0 + y1) * 0.5, INK_Z),
               (length, width, INK_T), M_BAKELITE, 0.0,
               rot=(0.0, 0.0, angle))


def polyline(prefix, points, width):
    out = []
    for i in range(len(points) - 1):
        (x0, y0), (x1, y1) = points[i], points[i + 1]
        out.append(ink("%s_%d" % (prefix, i), x0, y0, x1, y1, width))
    return out


# Three contour lines, wavy as on an old survey map.
for row, base in enumerate((0.062, 0.030, -0.004)):
    points = []
    for step in range(6):
        x = -0.132 + step * 0.0415
        y = base + 0.0075 * math.sin(step * 1.25 + row * 1.9)
        points.append((x, y))
    parts += polyline("contour_%d" % row, points, 0.0014)

# The stream crossing the lower half.
stream = [(-0.132, -0.038), (-0.100, -0.048), (-0.065, -0.044),
          (-0.030, -0.058), (0.005, -0.054), (0.038, -0.066), (0.070, -0.062)]
parts += polyline("stream", stream, 0.0032)

# Two dashed trails.
for row, (start, end) in enumerate(((( -0.120, 0.078), (0.000, 0.050)),
                                    ((-0.060, -0.082), (0.045, -0.030)))):
    for seg in range(4):
        t0 = seg / 4.0
        t1 = t0 + 0.14
        x0 = start[0] + (end[0] - start[0]) * t0
        y0 = start[1] + (end[1] - start[1]) * t0
        x1 = start[0] + (end[0] - start[0]) * t1
        y1 = start[1] + (end[1] - start[1]) * t1
        parts.append(ink("trail_%d_%d" % (row, seg), x0, y0, x1, y1, 0.0016))

# North arrow in the top-left corner of the sheet.
arrow = [
    (-0.124, 0.052), (-0.116, 0.074), (-0.108, 0.052), (-0.116, 0.058),
]
arrow_obj = None
mesh = bpy.data.meshes.new("north_arrow_mesh")
verts = [(x, y, INK_Z + 0.0005) for x, y in arrow]
faces = [(0, 1, 2)]
mesh.from_pydata(verts, [], faces)
mesh.update()
arrow_obj = bpy.data.objects.new("north_arrow", mesh)
ctx.collection.objects.link(arrow_obj)
arrow_obj.data.materials.append(M_BRASS)
parts.append(arrow_obj)

# --- metal clip at the top edge -------------------------------------------
parts.append(box("clip_base", (0.0, 0.100, 0.0062), (0.115, 0.032, 0.0035), M_BRASS, 0.0012))
parts.append(box("clip_lip", (0.0, 0.107, 0.0092), (0.115, 0.010, 0.0035), M_BRASS, 0.0012))
parts.append(box("clip_tab", (0.0, 0.116, 0.0105), (0.040, 0.010, 0.0060), M_BRASS, 0.0015))
parts.append(cyl("clip_rivet", (0.0, 0.100, 0.0086), 0.0045, 0.0030, M_BRASS, 16))

root = join(parts, ASSET)

# --- compass body, dial and lug (separate child, pivots on the lanyard lug) -
CX, CY = 0.112, -0.068
LUG = (CX - 0.004, CY + 0.0275, 0.0155)
compass_parts = []
compass_parts.append(cyl("compass_body", (CX, CY, 0.0100), 0.0210, 0.0100, M_BAKELITE, 24))
compass_parts.append(cyl("compass_dial", (CX, CY, 0.0156), 0.0196, 0.0008, M_PAPER, 24))
compass_parts.append(torus("compass_bezel", (CX, CY, 0.0155), 0.0205, 0.0020, M_BRASS))
compass_parts.append(box("compass_lug", (CX - 0.004, CY + 0.0225, 0.0155),
                         (0.013, 0.011, 0.0022), M_BRASS, 0.0010))
compass_parts.append(cyl("compass_pin", (CX - 0.004, CY + 0.0245, 0.0155),
                         0.0024, 0.0034, M_BRASS, 12))
compass = join(compass_parts, "Clipboard_Compass")
ctx.scene.cursor.location = LUG
bpy.ops.object.select_all(action="DESELECT")
compass.select_set(True)
ctx.view_layer.objects.active = compass
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
compass.location = LUG
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

# --- magnetic needle (separate child, pivots at the compass centre) --------
needle_mesh = bpy.data.meshes.new("needle_mesh")
needle_verts = [
    (CX, CY + 0.0165, 0.0170), (CX + 0.0028, CY, 0.0170),
    (CX, CY - 0.0110, 0.0170), (CX - 0.0028, CY, 0.0170),
    (CX, CY + 0.0165, 0.0162), (CX + 0.0028, CY, 0.0162),
    (CX, CY - 0.0110, 0.0162), (CX - 0.0028, CY, 0.0162),
]
needle_faces = [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1),
                (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]
needle_mesh.from_pydata(needle_verts, [], needle_faces)
needle_mesh.update()
needle = bpy.data.objects.new("Clipboard_CompassNeedle", needle_mesh)
ctx.collection.objects.link(needle)
needle.data.materials.append(M_BRASS)

hub_parts = [needle, cyl("needle_hub", (CX, CY, 0.0166), 0.0035, 0.0016, M_BAKELITE, 12)]
needle = join(hub_parts, "Clipboard_CompassNeedle")
ctx.scene.cursor.location = (CX, CY, 0.0168)
bpy.ops.object.select_all(action="DESELECT")
needle.select_set(True)
ctx.view_layer.objects.active = needle
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
needle.location = (CX, CY, 0.0168)
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

# --- hierarchy ------------------------------------------------------------
for child, parent in ((compass, root), (needle, compass)):
    child.parent = parent
    child.matrix_parent_inverse = parent.matrix_world.inverted()

finalize(root)
finalize(compass)
finalize(needle)

dedupe_preserving_materials(root)
dedupe_preserving_materials(compass)
dedupe_preserving_materials(needle)
assert_material_slots(root, {"Mat_Plywood", "Mat_PaperMap", "Mat_Bakelite", "Mat_Brass"})
assert_material_slots(compass, {"Mat_Bakelite", "Mat_PaperMap", "Mat_Brass"})
assert_material_slots(needle, {"Mat_Bakelite", "Mat_Brass"})

bpy.context.view_layer.update()
xs = []
ys = []
zs = []
tris = 0
for ob in (root, compass, needle):
    for v in ob.data.vertices:
        w = ob.matrix_world @ v.co
        xs.append(w.x)
        ys.append(w.y)
        zs.append(w.z)
    tris += len(ob.data.polygons)
print(
    "BBOX %.3f %.3f %.3f  minZ %.4f  tris %d  compassLocal %s  needleLocal %s"
    % (
        max(xs) - min(xs),
        max(ys) - min(ys),
        max(zs) - min(zs),
        min(zs),
        tris,
        tuple(round(v, 3) for v in compass.location),
        tuple(round(v, 3) for v in needle.location),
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

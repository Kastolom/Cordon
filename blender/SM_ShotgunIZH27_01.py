# -*- coding: utf-8 -*-
# SM_ShotgunIZH27_01 - side-by-side IZH-27 break-action shotgun.
# 0.066 x 1.15 x 0.145 m. Origin at the grip base (0,0,0).
# Muzzle points -Y. The barrel block is a child with its pivot at the hinge.
import bpy, math, os, sys

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = "SM_ShotgunIZH27_01"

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


M_WOOD = mat_pbr("Mat_WalnutStock", (0.13, 0.06, 0.025), 0.0, 0.45)
M_STEEL = mat_pbr("Mat_GunSteel", (0.048, 0.056, 0.070), 0.88, 0.30)
M_BRASS = mat_pbr("Mat_Brass", (0.70, 0.53, 0.24), 0.90, 0.35)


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


def cone(name, center, r1, r2, depth, mat, rot=(0.0, 0.0, 0.0), verts=16):
    bpy.ops.mesh.primitive_cone_add(
        radius1=r1, radius2=r2, depth=depth, location=center,
        rotation=rot, vertices=verts)
    ob = ctx.object
    ob.name = name
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.materials.append(mat)
    return ob


def sphere(name, center, radius, mat, segments=12, rings=8):
    bpy.ops.mesh.primitive_uv_sphere_add(
        segments=segments, ring_count=rings, radius=radius, location=center)
    ob = ctx.object
    ob.name = name
    ob.data.materials.append(mat)
    return ob


def torus(name, center, major, minor, mat, rot=(0.0, 0.0, 0.0),
          maj_seg=24, min_seg=6):
    bpy.ops.mesh.primitive_torus_add(
        major_radius=major, minor_radius=minor,
        major_segments=maj_seg, minor_segments=min_seg,
        location=center, rotation=rot)
    ob = ctx.object
    ob.name = name
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.materials.append(mat)
    return ob


def loft(name, sections, mat):
    """Closed loft through (y, width, bottom_z, top_z) sections."""
    n = 14
    verts = []
    for (y, w, b, t) in sections:
        h = max(t - b, 0.001)
        ring = [
            (0.0, y, t),
            (w * 0.22, y, t - h * 0.05),
            (w * 0.38, y, t - h * 0.14),
            (w * 0.47, y, b + h * 0.68),
            (w * 0.50, y, b + h * 0.42),
            (w * 0.44, y, b + h * 0.14),
            (w * 0.24, y, b + h * 0.03),
            (0.0, y, b),
            (-w * 0.24, y, b + h * 0.03),
            (-w * 0.44, y, b + h * 0.14),
            (-w * 0.50, y, b + h * 0.42),
            (-w * 0.47, y, b + h * 0.68),
            (-w * 0.38, y, t - h * 0.14),
            (-w * 0.22, y, t - h * 0.05),
        ]
        verts.extend(ring)

    faces = []
    for i in range(len(sections) - 1):
        for j in range(n):
            a = i * n + j
            b = i * n + (j + 1) % n
            c = (i + 1) * n + (j + 1) % n
            d = (i + 1) * n + j
            faces.append((a, b, c, d))

    front_center = len(verts)
    verts.append((0.0, sections[0][0], (sections[0][2] + sections[0][3]) * 0.5))
    for j in range(n):
        faces.append((front_center, (j + 1) % n, j))

    back_center = len(verts)
    verts.append((0.0, sections[-1][0],
                  (sections[-1][2] + sections[-1][3]) * 0.5))
    base = (len(sections) - 1) * n
    for j in range(n):
        faces.append((back_center, base + j, base + (j + 1) % n))

    mesh = bpy.data.meshes.new(name + "_mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    ob = bpy.data.objects.new(name, mesh)
    ctx.collection.objects.link(ob)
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


# ---------------------------------------------------------------- receiver
root_parts = []

# Walnut butt stock: slim wrist, semi-pistol grip, straight comb.
root_parts.append(loft("stock", [
    (0.035, 0.052, 0.055, 0.123),
    (0.055, 0.048, 0.045, 0.120),
    (0.080, 0.046, 0.035, 0.118),
    (0.115, 0.046, 0.030, 0.119),
    (0.160, 0.048, 0.026, 0.123),
    (0.230, 0.047, 0.022, 0.126),
    (0.300, 0.044, 0.018, 0.122),
    (0.345, 0.041, 0.015, 0.117),
], M_WOOD))

root_parts.append(box("butt_plate", (0.0, 0.349, 0.066),
                      (0.044, 0.008, 0.105), M_STEEL, 0.003))

# Boxlock action body with raised side plates and a top strap.
root_parts.append(box("receiver", (0.0, -0.005, 0.095),
                      (0.062, 0.090, 0.080), M_STEEL, 0.006))
root_parts.append(box("side_plate_l", (-0.0315, -0.005, 0.095),
                      (0.003, 0.070, 0.052), M_STEEL, 0.0012))
root_parts.append(box("side_plate_r", (0.0315, -0.005, 0.095),
                      (0.003, 0.070, 0.052), M_STEEL, 0.0012))
root_parts.append(box("top_strap", (0.0, 0.005, 0.136),
                      (0.030, 0.060, 0.006), M_STEEL, 0.002))

# Hinge pin and its side caps.
root_parts.append(cyl("hinge_pin", (0.0, -0.055, 0.106), 0.0085, 0.068,
                      M_STEEL, (0.0, math.radians(90.0), 0.0), 12))
for sx, name in ((-0.0345, "hinge_cap_l"), (0.0345, "hinge_cap_r")):
    root_parts.append(cyl(name, (sx, -0.055, 0.106), 0.011, 0.003,
                          M_STEEL, (0.0, math.radians(90.0), 0.0), 14))

# Top lever with a rounded thumb piece and the safety slide behind it.
root_parts.append(box("top_lever", (0.0, 0.000, 0.139),
                      (0.016, 0.070, 0.006), M_STEEL, 0.0015))
root_parts.append(box("lever_thumb", (0.0, 0.040, 0.139),
                      (0.030, 0.026, 0.008), M_STEEL, 0.003))
root_parts.append(cyl("lever_pin", (0.0, -0.015, 0.138), 0.005, 0.006,
                      M_STEEL, (0.0, 0.0, 0.0), 12))
root_parts.append(box("tang", (0.0, 0.055, 0.122),
                      (0.024, 0.045, 0.008), M_STEEL, 0.002))
root_parts.append(box("safety", (0.0, 0.065, 0.129),
                      (0.012, 0.018, 0.006), M_STEEL, 0.002))

# Trigger guard bow, tangs and two triggers.
root_parts.append(torus("trigger_guard", (0.0, 0.000, 0.060),
                        0.032, 0.0035, M_STEEL,
                        (0.0, math.radians(90.0), 0.0), 24, 6))
root_parts.append(box("guard_front", (0.0, -0.042, 0.056),
                      (0.014, 0.022, 0.008), M_STEEL, 0.002))
root_parts.append(box("guard_rear", (0.0, 0.042, 0.052),
                      (0.014, 0.022, 0.008), M_STEEL, 0.002))
for i, y in enumerate((-0.010, 0.014)):
    root_parts.append(box("trigger_%d" % i, (0.0, y, 0.070),
                          (0.007, 0.013, 0.028), M_STEEL, 0.0015,
                          (math.radians(12.0), 0.0, 0.0)))

# Rear sling swivel under the butt.
root_parts.append(box("butt_stud", (0.0, 0.265, 0.016),
                      (0.012, 0.020, 0.012), M_STEEL, 0.001))
root_parts.append(torus("butt_swivel", (0.0, 0.265, 0.006),
                        0.007, 0.0018, M_STEEL,
                        (0.0, math.radians(90.0), 0.0), 16, 6))

root = join(root_parts, ASSET)

# ------------------------------------------------------------ barrel block
HINGE = (0.0, -0.055, 0.106)
BORE_Z = 0.115
barrel_parts = []

# Side-by-side barrels, slightly tapered towards the muzzle.
for sx, name in ((-0.0145, "barrel_l"), (0.0145, "barrel_r")):
    barrel_parts.append(cone(name, (sx, -0.4275, BORE_Z),
                             0.0165, 0.0125, 0.755, M_STEEL,
                             (math.radians(90.0), 0.0, 0.0), 16))
    barrel_parts.append(cyl("chamber_%s" % name[-1], (sx, -0.045, BORE_Z),
                            0.0185, 0.040, M_STEEL,
                            (math.radians(90.0), 0.0, 0.0), 18))

# Monoblock, ribs, muzzle band and the brass bead.
barrel_parts.append(box("barrel_flats", (0.0, -0.085, BORE_Z),
                        (0.060, 0.075, 0.052), M_STEEL, 0.003))
barrel_parts.append(box("top_rib", (0.0, -0.425, 0.1325),
                        (0.010, 0.755, 0.006), M_STEEL, 0.001))
barrel_parts.append(box("bottom_rib", (0.0, -0.425, 0.0985),
                        (0.016, 0.755, 0.004), M_STEEL, 0.001))
barrel_parts.append(box("muzzle_band", (0.0, -0.795, BORE_Z),
                        (0.058, 0.014, 0.042), M_STEEL, 0.003))
barrel_parts.append(cyl("bead_base", (0.0, -0.800, 0.1375), 0.003, 0.004,
                        M_STEEL, (0.0, 0.0, 0.0), 10))
barrel_parts.append(sphere("bead", (0.0, -0.800, 0.1410), 0.0035, M_BRASS, 10, 6))

# Barrel band with the front sling swivel.
barrel_parts.append(box("barrel_band", (0.0, -0.300, 0.113),
                        (0.060, 0.016, 0.046), M_STEEL, 0.003))
barrel_parts.append(box("front_stud", (0.0, -0.300, 0.088),
                        (0.010, 0.012, 0.012), M_STEEL, 0.001))
barrel_parts.append(torus("front_swivel", (0.0, -0.300, 0.082),
                          0.007, 0.0018, M_STEEL,
                          (0.0, math.radians(90.0), 0.0), 16, 6))

# Splinter fore-end, its latch and the horn tip.
barrel_parts.append(loft("forend", [
    (-0.030, 0.050, 0.070, 0.100),
    (-0.080, 0.050, 0.068, 0.100),
    (-0.150, 0.044, 0.072, 0.099),
    (-0.210, 0.034, 0.079, 0.097),
    (-0.250, 0.018, 0.085, 0.094),
], M_WOOD))
barrel_parts.append(box("forend_tip", (0.0, -0.252, 0.089),
                        (0.018, 0.006, 0.012), M_STEEL, 0.002))
barrel_parts.append(box("forend_latch", (0.0, -0.045, 0.078),
                        (0.022, 0.028, 0.008), M_STEEL, 0.002))
barrel_parts.append(box("extractor", (0.0, -0.052, 0.128),
                        (0.050, 0.008, 0.010), M_STEEL, 0.0015))

barrels = join(barrel_parts, "Shotgun_Barrels")

# Pivot of the barrel block sits exactly on the hinge pin.
bpy.ops.object.select_all(action="DESELECT")
barrels.select_set(True)
ctx.view_layer.objects.active = barrels
ctx.scene.cursor.location = HINGE
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")

barrels.parent = root
barrels.matrix_parent_inverse = root.matrix_world.inverted()

# Root origin at the grip base.
bpy.ops.object.select_all(action="DESELECT")
root.select_set(True)
ctx.view_layer.objects.active = root
ctx.scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
root.location = (0.0, 0.0, 0.0)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

finalize(root)
finalize(barrels)

dedupe_preserving_materials(root)
dedupe_preserving_materials(barrels)
assert_material_slots(root, {"Mat_WalnutStock", "Mat_GunSteel"})
assert_material_slots(barrels, {"Mat_WalnutStock", "Mat_GunSteel", "Mat_Brass"})

bpy.context.view_layer.update()
for ob in (root, barrels):
    xs = [v.co.x for v in ob.data.vertices]
    ys = [v.co.y for v in ob.data.vertices]
    zs = [v.co.z for v in ob.data.vertices]
    print(
        "BBOX %s %.3f %.3f %.3f  minY %.3f minZ %.3f  tris %d  loc %.3f %.3f %.3f"
        % (
            ob.name,
            max(xs) - min(xs),
            max(ys) - min(ys),
            max(zs) - min(zs),
            min(ys),
            min(zs),
            len(ob.data.polygons),
            ob.location.x,
            ob.location.y,
            ob.location.z,
        )
    )

print("HINGE LOCAL", barrels.matrix_world.translation)
print("CHILDREN", [c.name for c in root.children])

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

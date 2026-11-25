# -*- coding: utf-8 -*-
# CH_Player_Body_01 - body blockout of the ranger (prototype, no rig)
# 0.62 x 0.36 x 1.82 m, origin at the floor centre, face along -Y.
import bpy, bmesh, math, os, sys
from mathutils import Vector, Euler

ASSET = 'CH_Player_Body_01'

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.join(os.getcwd(), 'blender')
ROOT = os.path.abspath(os.path.join(_HERE, '..'))
os.chdir(ROOT)

sys.path.insert(0, os.path.join(ROOT, 'blender'))
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

# ---------------- CLEAN ----------------
for obj in list(bpy.data.objects):
    bpy.data.objects.remove(obj, do_unlink=True)
for block in (bpy.data.meshes, bpy.data.materials, bpy.data.cameras,
              bpy.data.lights, bpy.data.images, bpy.data.curves):
    for item in list(block):
        block.remove(item)

os.makedirs('blender', exist_ok=True)
os.makedirs('Models/fbx', exist_ok=True)
os.makedirs('Models/glb', exist_ok=True)
os.makedirs('CordonUnity/Assets/_Project/Art/Models', exist_ok=True)

scene = bpy.context.scene
ctx = bpy.context
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1.0

# ---------------- MATERIALS ----------------
def mat(name, rgb, metallic, rough):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    b.inputs['Base Color'].default_value = (rgb[0], rgb[1], rgb[2], 1.0)
    b.inputs['Metallic'].default_value = metallic
    b.inputs['Roughness'].default_value = rough
    m.diffuse_color = (rgb[0], rgb[1], rgb[2], 1.0)
    m.metallic = metallic
    m.roughness = rough
    return m

M_WOOL = mat('Mat_WoolCloth', (0.19, 0.18, 0.16), 0.0, 0.90)
M_LEATHER = mat('Mat_WornLeather', (0.13, 0.09, 0.06), 0.0, 0.70)
M_SKIN = mat('Mat_Skin', (0.52, 0.34, 0.27), 0.0, 0.55)
M_FUR = mat('Mat_Fur', (0.30, 0.25, 0.20), 0.0, 0.85)

# ---------------- HELPERS ----------------
def raw(name, verts, faces, material, smooth=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.validate(verbose=False)
    me.update()
    ob = bpy.data.objects.new(name, me)
    scene.collection.objects.link(ob)
    if material is not None:
        me.materials.append(material)
    if smooth:
        for i in smooth:
            if i < len(me.polygons):
                me.polygons[i].use_smooth = True
    return ob

def bevel(ob, off, segs=2):
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    try:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=off, offset_type='OFFSET',
                        segments=segs, profile=0.5, affect='EDGES', clamp_overlap=True)
        bm.to_mesh(ob.data)
        ob.data.update()
    except Exception:
        pass
    bm.free()

def box(name, center, size, material, bevel_off=0.0, rot=None):
    sx, sy, sz = size
    base = [(-0.5, -0.5, -0.5), (0.5, -0.5, -0.5), (0.5, 0.5, -0.5), (-0.5, 0.5, -0.5),
            (-0.5, -0.5, 0.5), (0.5, -0.5, 0.5), (0.5, 0.5, 0.5), (-0.5, 0.5, 0.5)]
    R = rot.to_matrix() if rot is not None else None
    verts = []
    for v in base:
        p = Vector((v[0] * sx, v[1] * sy, v[2] * sz))
        if R is not None:
            p = R @ p
        verts.append(tuple(p + Vector(center)))
    faces = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4),
             (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    ob = raw(name, verts, faces, material)
    if bevel_off > 0:
        bevel(ob, bevel_off, 2)
    return ob

def tube(name, p0, p1, r0, r1, material, segs=18):
    a = Vector(p0)
    b = Vector(p1)
    d = b - a
    length = d.length
    if length < 1e-6:
        return None
    R = d.to_track_quat('Z', 'Y').to_matrix()
    center = (a + b) * 0.5
    verts = []
    faces = []
    smooth = []
    for i in range(segs):
        t = 2.0 * math.pi * i / segs
        verts.append((r0 * math.cos(t), r0 * math.sin(t), -length * 0.5))
    for i in range(segs):
        t = 2.0 * math.pi * i / segs
        verts.append((r1 * math.cos(t), r1 * math.sin(t), length * 0.5))
    for i in range(segs):
        j = (i + 1) % segs
        faces.append((i, j, j + segs, i + segs))
        smooth.append(len(faces) - 1)
    cb = len(verts)
    verts.append((0.0, 0.0, -length * 0.5))
    ct = len(verts)
    verts.append((0.0, 0.0, length * 0.5))
    for i in range(segs):
        j = (i + 1) % segs
        faces.append((cb, j, i))
        faces.append((ct, i + segs, j + segs))
    out = [tuple(R @ Vector(v) + center) for v in verts]
    return raw(name, out, faces, material, smooth)

def sphere(name, center, radius, material, segs=20, rings=12, scale=(1.0, 1.0, 1.0)):
    verts = [(0.0, 0.0, -radius)]
    for i in range(1, rings):
        phi = math.pi * i / rings - math.pi * 0.5
        z = radius * math.sin(phi)
        rr = radius * math.cos(phi)
        for k in range(segs):
            a = 2.0 * math.pi * k / segs
            verts.append((rr * math.cos(a), rr * math.sin(a), z))
    verts.append((0.0, 0.0, radius))
    top = len(verts) - 1
    faces = []
    for k in range(segs):
        k2 = (k + 1) % segs
        faces.append((0, 1 + k2, 1 + k))
    for i in range(rings - 2):
        b0 = 1 + i * segs
        b1 = 1 + (i + 1) * segs
        for k in range(segs):
            k2 = (k + 1) % segs
            faces.append((b0 + k, b0 + k2, b1 + k2, b1 + k))
    b0 = 1 + (rings - 2) * segs
    for k in range(segs):
        k2 = (k + 1) % segs
        faces.append((top, b0 + k, b0 + k2))
    out = [(v[0] * scale[0] + center[0], v[1] * scale[1] + center[1],
            v[2] * scale[2] + center[2]) for v in verts]
    return raw(name, out, faces, material, list(range(len(faces))))

def torus(name, center, R, r, material, rot=None, seg_major=24, seg_minor=10):
    verts = []
    faces = []
    for i in range(seg_major):
        a = 2.0 * math.pi * i / seg_major
        ca, sa = math.cos(a), math.sin(a)
        for k in range(seg_minor):
            b = 2.0 * math.pi * k / seg_minor
            verts.append(((R + r * math.cos(b)) * ca,
                          (R + r * math.cos(b)) * sa,
                          r * math.sin(b)))
    for i in range(seg_major):
        i2 = (i + 1) % seg_major
        for k in range(seg_minor):
            k2 = (k + 1) % seg_minor
            faces.append((i * seg_minor + k, i2 * seg_minor + k,
                          i2 * seg_minor + k2, i * seg_minor + k2))
    M = rot.to_matrix() if rot is not None else None
    out = []
    for v in verts:
        p = Vector(v)
        if M is not None:
            p = M @ p
        out.append(tuple(p + Vector(center)))
    return raw(name, out, faces, material, list(range(len(faces))))

# ---------------- BODY ----------------
parts = []
for side in (1, -1):
    x = 0.105 * side
    # valenki
    parts.append(box('valenok_%d' % side, (x, -0.030, 0.085), (0.145, 0.300, 0.170),
                     M_LEATHER, bevel_off=0.030))
    parts.append(box('valenok_top_%d' % side, (x, -0.010, 0.185), (0.150, 0.190, 0.070),
                     M_FUR, bevel_off=0.025))
    # legs
    parts.append(tube('leg_%d' % side, (x, 0.000, 0.200), (x, 0.000, 0.930),
                      0.098, 0.086, M_WOOL, segs=16))
    # arms
    parts.append(sphere('shoulder_%d' % side, (0.225 * side, 0.0, 1.455), 0.092,
                        M_WOOL, segs=16, rings=10))
    parts.append(tube('arm_%d' % side, (0.235 * side, 0.0, 1.440),
                      (0.245 * side, -0.035, 0.930), 0.080, 0.060, M_WOOL, segs=16))
    parts.append(box('mitten_%d' % side, (0.248 * side, -0.050, 0.880),
                     (0.095, 0.135, 0.110), M_FUR, bevel_off=0.030))

# pelvis / belt
parts.append(box('pelvis', (0.0, 0.0, 0.960), (0.380, 0.230, 0.170), M_WOOL, bevel_off=0.045))
parts.append(box('belt', (0.0, 0.0, 1.035), (0.400, 0.245, 0.045), M_LEATHER, bevel_off=0.012))
parts.append(box('buckle', (0.0, -0.128, 1.035), (0.075, 0.020, 0.055), M_LEATHER, bevel_off=0.006))
# jacket
parts.append(box('jacket_low', (0.0, 0.0, 1.150), (0.420, 0.265, 0.230), M_WOOL, bevel_off=0.055))
parts.append(box('jacket_top', (0.0, 0.0, 1.375), (0.460, 0.280, 0.270), M_WOOL, bevel_off=0.065))
parts.append(box('flap', (0.0, -0.145, 1.330), (0.180, 0.030, 0.380), M_LEATHER, bevel_off=0.010))
parts.append(box('pocket_l', (-0.140, -0.140, 1.150), (0.120, 0.030, 0.130), M_LEATHER, bevel_off=0.010))
parts.append(box('pocket_r', (0.140, -0.140, 1.150), (0.120, 0.030, 0.130), M_LEATHER, bevel_off=0.010))
# neck / head
parts.append(tube('neck', (0.0, 0.0, 1.480), (0.0, 0.0, 1.590), 0.060, 0.055, M_SKIN, segs=14))
parts.append(torus('collar', (0.0, 0.0, 1.505), 0.105, 0.038, M_FUR, seg_major=22, seg_minor=10))
parts.append(sphere('head', (0.0, 0.005, 1.665), 0.115, M_SKIN, segs=22, rings=14,
                    scale=(0.88, 0.98, 1.12)))
parts.append(box('nose', (0.0, -0.118, 1.665), (0.034, 0.050, 0.045), M_SKIN, bevel_off=0.010))
# ushanka
parts.append(sphere('hat', (0.0, 0.005, 1.735), 0.125, M_FUR, segs=22, rings=12,
                    scale=(1.02, 1.05, 0.72)))
parts.append(box('earflap_l', (-0.115, 0.010, 1.640), (0.040, 0.120, 0.170), M_FUR, bevel_off=0.018))
parts.append(box('earflap_r', (0.115, 0.010, 1.640), (0.040, 0.120, 0.170), M_FUR, bevel_off=0.018))
parts.append(box('hat_front', (0.0, -0.100, 1.712), (0.180, 0.040, 0.055), M_FUR, bevel_off=0.014))

# ---------------- JOIN ----------------
bpy.ops.object.select_all(action='DESELECT')
for ob in parts:
    ob.select_set(True)
ctx.view_layer.objects.active = parts[0]
bpy.ops.object.join()
body = ctx.view_layer.objects.active
body.name = ASSET
body.data.name = ASSET + '_mesh'

dedupe_preserving_materials(body)

# ---------------- FIT 0.62 x 0.36 x 1.82 ----------------
TARGET = (0.620, 0.360, 1.820)
me = body.data
xs = [v.co.x for v in me.vertices]
ys = [v.co.y for v in me.vertices]
zs = [v.co.z for v in me.vertices]
kx = TARGET[0] / (max(xs) - min(xs))
ky = TARGET[1] / (max(ys) - min(ys))
kz = TARGET[2] / (max(zs) - min(zs))
cx = (max(xs) + min(xs)) * 0.5
cy = (max(ys) + min(ys)) * 0.5
mnz = min(zs)
for v in me.vertices:
    v.co.x = (v.co.x - cx) * kx
    v.co.y = (v.co.y - cy) * ky
    v.co.z = (v.co.z - mnz) * kz
me.update()

# ---------------- FINALIZE ----------------
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.normals_make_consistent(inside=False)
try:
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.01,
                             correct_aspect=True, scale_to_bounds=False)
except Exception:
    bpy.ops.uv.smart_project()
bpy.ops.object.mode_set(mode='OBJECT')
try:
    bpy.ops.object.shade_auto_smooth(angle=math.radians(40))
except Exception:
    bpy.ops.object.shade_smooth()

scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.select_all(action='DESELECT')
body.select_set(True)
ctx.view_layer.objects.active = body
bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

assert_material_slots(body, {'Mat_WoolCloth', 'Mat_WornLeather', 'Mat_Skin', 'Mat_Fur'})
body['asset'] = ASSET
body['kind'] = 'player body blockout (no rig)'
body['materials'] = 'Mat_WoolCloth, Mat_WornLeather, Mat_Skin, Mat_Fur'

# ---------------- SAVE + EXPORT ----------------
try:
    bpy.ops.file.pack_all()
except Exception as e:
    print('pack_all:', e)
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath('blender/%s.blend' % ASSET))

fbx_path = os.path.abspath('Models/fbx/%s.fbx' % ASSET)
bpy.ops.export_scene.fbx(filepath=fbx_path, use_selection=False,
                         apply_scale_options='FBX_SCALE_UNITS',
                         axis_forward='-Z', axis_up='Y',
                         path_mode='COPY', embed_textures=True)

glb_path = os.path.abspath('Models/glb/%s.glb' % ASSET)
bpy.ops.export_scene.gltf(filepath=glb_path, export_format='GLB',
                          use_selection=False, export_apply=True)

import shutil
unity_fbx = os.path.abspath('CordonUnity/Assets/_Project/Art/Models/%s.fbx' % ASSET)
shutil.copyfile(fbx_path, unity_fbx)

# ---------------- REPORT ----------------
mw = body.matrix_world
pts = [mw @ v.co for v in body.data.vertices]
mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
print('BUILD OK %s | tris=%d | size X%.3f Y%.3f Z%.3f | min Z %.4f | loc %s'
      % (ASSET, sum(len(p.vertices) - 2 for p in body.data.polygons),
         mx.x - mn.x, mx.y - mn.y, mx.z - mn.z, mn.z,
         tuple(round(c, 4) for c in body.location)))
print('materials:', [m.name for m in body.data.materials if m])
for f in (os.path.abspath('blender/%s.blend' % ASSET), fbx_path, glb_path, unity_fbx):
    print('FILE %s | %s bytes' % (f, os.path.getsize(f) if os.path.exists(f) else 'MISSING'))

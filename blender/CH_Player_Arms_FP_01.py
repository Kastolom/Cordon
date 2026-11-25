# -*- coding: utf-8 -*-
# CH_Player_Arms_FP_01 - first-person arms prototype (ranger, rolled wool sleeves)
# Origin (0,0,0) at the camera root, arms reach forward along -Y.
import bpy, bmesh, math, os, sys
from mathutils import Vector, Euler

ASSET = 'CH_Player_Arms_FP_01'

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

M_SKIN = mat('Mat_Skin', (0.52, 0.34, 0.27), 0.0, 0.55)
M_WOOL = mat('Mat_WoolCloth', (0.19, 0.18, 0.16), 0.0, 0.90)
M_LEATHER = mat('Mat_WornLeather', (0.13, 0.09, 0.06), 0.0, 0.70)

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

def tube(name, p0, p1, r0, r1, material, segs=20):
    a = Vector(p0)
    b = Vector(p1)
    d = b - a
    length = d.length
    if length < 1e-6:
        return None
    quat = d.to_track_quat('Z', 'Y')
    R = quat.to_matrix()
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
    out = []
    for v in verts:
        out.append((v[0] * scale[0] + center[0],
                    v[1] * scale[1] + center[1],
                    v[2] * scale[2] + center[2]))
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

def mirror(ob, side):
    if side > 0:
        return ob
    for v in ob.data.vertices:
        v.co.x = -v.co.x
    ob.data.update()
    return ob

# ---------------- ARM ----------------
def build_arm(side):
    """side=+1 right, -1 left. Canonical arm extends along -Y from the elbow."""
    s = side
    parts = []
    parts.append(sphere('elbow', (0.0, 0.015, 0.0), 0.050, M_WOOL,
                        segs=18, rings=10, scale=(1.0, 1.0, 0.95)))
    parts.append(tube('forearm', (0.0, 0.005, 0.0), (0.0, -0.250, -0.022),
                      0.047, 0.035, M_SKIN, segs=20))
    parts.append(tube('sleeve', (0.0, 0.020, 0.003), (0.0, -0.175, -0.014),
                      0.064, 0.053, M_WOOL, segs=20))
    parts.append(torus('cuff', (0.0, -0.175, -0.014), 0.053, 0.008, M_LEATHER,
                       rot=Euler((math.radians(90), 0.0, 0.0), 'XYZ')))
    # palm
    parts.append(box('palm', (0.0, -0.300, -0.030), (0.086, 0.105, 0.033),
                     M_SKIN, bevel_off=0.011))
    # fingers: two phalanges each
    xs = [-0.0305, -0.0102, 0.0102, 0.0305]
    lens = [0.044, 0.048, 0.046, 0.040]
    for i, (fx, fl) in enumerate(zip(xs, lens)):
        parts.append(box('finger_%d_a' % i, (fx, -0.3525 - fl * 0.5, -0.031),
                         (0.0175, fl, 0.024), M_SKIN, bevel_off=0.005,
                         rot=Euler((math.radians(-8), 0.0, 0.0), 'XYZ')))
        parts.append(box('finger_%d_b' % i, (fx, -0.3525 - fl - 0.020, -0.040),
                         (0.016, 0.040, 0.021), M_SKIN, bevel_off=0.005,
                         rot=Euler((math.radians(-24), 0.0, 0.0), 'XYZ')))
    # thumb (right hand: inner side is -X)
    parts.append(box('thumb_a', (-0.048, -0.296, -0.028), (0.030, 0.058, 0.026),
                     M_SKIN, bevel_off=0.007,
                     rot=Euler((0.0, 0.0, math.radians(38)), 'XYZ')))
    parts.append(box('thumb_b', (-0.070, -0.330, -0.030), (0.026, 0.044, 0.023),
                     M_SKIN, bevel_off=0.006,
                     rot=Euler((0.0, 0.0, math.radians(52)), 'XYZ')))
    for ob in parts:
        mirror(ob, s)
    return parts

parts = []
for side in (1, -1):
    arm = build_arm(side)
    rot = (Euler((0.0, 0.0, math.radians(-10.0 * side)), 'XYZ').to_matrix()
           @ Euler((math.radians(-18.0), 0.0, 0.0), 'XYZ').to_matrix())
    origin = Vector((0.155 * side, -0.090, -0.400))
    for ob in arm:
        for v in ob.data.vertices:
            v.co = rot @ v.co + origin
        ob.data.update()
    parts.extend(arm)

# ---------------- JOIN + FINALIZE ----------------
bpy.ops.object.select_all(action='DESELECT')
for ob in parts:
    ob.select_set(True)
ctx.view_layer.objects.active = parts[0]
bpy.ops.object.join()
body = ctx.view_layer.objects.active
body.name = ASSET
body.data.name = ASSET + '_mesh'

dedupe_preserving_materials(body)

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
    bpy.ops.object.shade_auto_smooth(angle=math.radians(38))
except Exception:
    bpy.ops.object.shade_smooth()

scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.select_all(action='DESELECT')
body.select_set(True)
ctx.view_layer.objects.active = body
bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

assert_material_slots(body, {'Mat_Skin', 'Mat_WoolCloth', 'Mat_WornLeather'})
body['asset'] = ASSET
body['kind'] = 'first-person arms prototype'
body['materials'] = 'Mat_Skin, Mat_WoolCloth, Mat_WornLeather'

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
print('BUILD OK %s | tris=%d | size X%.3f Y%.3f Z%.3f | min(%.3f, %.3f, %.3f) | loc %s'
      % (ASSET, sum(len(p.vertices) - 2 for p in body.data.polygons),
         mx.x - mn.x, mx.y - mn.y, mx.z - mn.z, mn.x, mn.y, mn.z,
         tuple(round(c, 4) for c in body.location)))
print('materials:', [m.name for m in body.data.materials if m])
for f in (os.path.abspath('blender/%s.blend' % ASSET), fbx_path, glb_path, unity_fbx):
    print('FILE %s | %s bytes' % (f, os.path.getsize(f) if os.path.exists(f) else 'MISSING'))

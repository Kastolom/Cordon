# -*- coding: utf-8 -*-
# SM_BirchLog_01 - split birch log for the ranger stove prototype
# 0.14 x 0.45 x 0.12 m, quarter-cylinder sector, origin at bottom centre (0,0,0)
import bpy, bmesh, math, random, os, sys
import numpy as np
from mathutils import Vector, Euler

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import assert_material_slots

ASSET = 'SM_BirchLog_01'
random.seed(23)

# ---------------- CLEAN SCENE ----------------
for obj in list(bpy.data.objects):
    bpy.data.objects.remove(obj, do_unlink=True)
for block in (bpy.data.meshes, bpy.data.materials, bpy.data.cameras,
              bpy.data.lights, bpy.data.images, bpy.data.curves):
    for item in list(block):
        block.remove(item)

os.makedirs('blender', exist_ok=True)
os.makedirs('Models/fbx', exist_ok=True)
os.makedirs('Models/glb', exist_ok=True)
GEN = os.path.abspath('Textures/_generated')
os.makedirs(GEN, exist_ok=True)

scene = bpy.context.scene
ctx = bpy.context
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1.0

# ---------------- TEXTURES (procedural PNG, then plain Image Texture nodes) ----------------
def s2l(c):
    return np.array([v ** 2.2 for v in c], dtype=np.float32)

def save_img(arr, path):
    h, w, _ = arr.shape
    name = os.path.basename(path)
    if name in bpy.data.images:
        bpy.data.images.remove(bpy.data.images[name])
    im = bpy.data.images.new(name, width=w, height=h, alpha=False)
    im.colorspace_settings.name = 'sRGB'
    px = np.ones((h, w, 4), dtype=np.float32)
    px[..., :3] = np.clip(arr, 0.0, 1.0)
    im.pixels.foreach_set(px.ravel())
    im.filepath_raw = path
    im.file_format = 'PNG'
    im.save()
    return path

def make_bark(w=1024, h=512):
    rng = np.random.default_rng(7)
    img = np.zeros((h, w, 3), dtype=np.float32)
    base = s2l((0.86, 0.84, 0.77))
    img[:] = base
    low = rng.normal(0, 1, (h // 32 + 1, w // 32 + 1)).astype(np.float32)
    low = np.repeat(np.repeat(low, 32, axis=0), 32, axis=1)[:h, :w]
    img += low[..., None] * 0.018
    for i in range(26):
        cy = rng.integers(0, h); cx = rng.integers(0, w)
        ry = rng.integers(20, 80); rx = rng.integers(40, 170)
        y0, y1 = max(0, cy - ry), min(h, cy + ry)
        x0, x1 = max(0, cx - rx), min(w, cx + rx)
        if y1 - y0 < 3 or x1 - x0 < 3:
            continue
        yy, xx = np.mgrid[y0:y1, x0:x1]
        m = (((xx - (x0 + x1) / 2.0) / ((x1 - x0) / 2.0)) ** 2 +
             ((yy - (y0 + y1) / 2.0) / ((y1 - y0) / 2.0)) ** 2) <= 1.0
        img[y0:y1, x0:x1][m] += (s2l((0.58, 0.57, 0.53)) - base) * 0.5
    for i in range(320):
        cy = rng.integers(0, h); cx = rng.integers(0, w)
        L = rng.integers(10, 78); th = rng.integers(3, 10)
        dark = s2l((rng.uniform(0.07, 0.21), rng.uniform(0.06, 0.17), rng.uniform(0.05, 0.14)))
        y0, y1 = max(0, cy - th // 2), min(h, cy + th // 2 + 1)
        x0, x1 = max(0, cx - L // 2), min(w, cx + L // 2 + 1)
        if y1 - y0 < 2 or x1 - x0 < 3:
            continue
        yy, xx = np.mgrid[y0:y1, x0:x1]
        m = (((xx - (x0 + x1) / 2.0) / ((x1 - x0) / 2.0)) ** 2 +
             ((yy - (y0 + y1) / 2.0) / ((y1 - y0) / 2.0)) ** 2) <= 1.0
        img[y0:y1, x0:x1][m] = dark
    return img

def make_wood(w=512, h=512):
    rng = np.random.default_rng(3)
    img = np.zeros((h, w, 3), dtype=np.float32)
    base = s2l((0.82, 0.74, 0.57))
    img[:] = base
    xx = np.arange(w)[None, :].repeat(h, axis=0).astype(np.float32)
    img += (0.012 * np.sin(xx * 0.11) + 0.008 * np.sin(xx * 0.037 + 1.3)
            + 0.005 * np.sin(xx * 0.31))[..., None]
    for i in range(70):
        cx = rng.integers(0, w); wd = rng.integers(1, 4)
        img[:, cx:cx + wd] += (s2l((0.62, 0.50, 0.34)) - base) * rng.uniform(0.25, 0.7)
    img += rng.normal(0, 0.006, (h, w)).astype(np.float32)[..., None]
    return img

BARK_TEX = save_img(make_bark(), os.path.join(GEN, 'birch_bark.png'))
WOOD_TEX = save_img(make_wood(), os.path.join(GEN, 'birch_split_wood.png'))

# ---------------- MATERIALS ----------------
def mat_pbr(name, rgb, metallic, rough, tex=None):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    b.inputs['Base Color'].default_value = (rgb[0], rgb[1], rgb[2], 1.0)
    b.inputs['Metallic'].default_value = metallic
    b.inputs['Roughness'].default_value = rough
    if tex:
        im = bpy.data.images.load(tex, check_existing=True)
        n = nt.nodes.new('ShaderNodeTexImage')
        n.image = im
        n.location = (-720, 320)
        nt.links.new(n.outputs['Color'], b.inputs['Base Color'])
    m.diffuse_color = (rgb[0], rgb[1], rgb[2], 1.0)
    m.metallic = metallic
    m.roughness = rough
    return m

M_BARK = mat_pbr('Mat_BirchBark', (0.82, 0.80, 0.73), 0.0, 0.85, tex=BARK_TEX)
M_WOOD = mat_pbr('Mat_SplitWood', (0.82, 0.73, 0.56), 0.0, 0.75, tex=WOOD_TEX)

# ---------------- GEOMETRY: quarter log ----------------
R = 0.13          # nominal radius
NA = 22           # arc samples
NF = 4            # split face samples
prof = []
# bottom split face (radial edge along +X)
for i in range(NF):
    t = i / float(NF)
    prof.append((R * t, random.uniform(-0.0022, 0.0022)))
arc_start = len(prof)
# bark arc 0..90 deg
for i in range(NA + 1):
    a = math.radians(90.0) * i / float(NA)
    rr = R + random.uniform(-0.0030, 0.0030)
    prof.append((rr * math.cos(a), rr * math.sin(a)))
# vertical split face back down to the apex
for i in range(1, NF):
    t = 1.0 - i / float(NF)
    prof.append((random.uniform(-0.0022, 0.0022), R * t))

NPTS = len(prof)
NY = 9
YL = 0.45
verts = []
faces = []
for j in range(NY):
    y = -YL * 0.5 + YL * j / float(NY - 1)
    s = 1.0 + random.uniform(-0.012, 0.012)
    if j == 0 or j == NY - 1:
        s *= 0.99
    for (px, pz) in prof:
        verts.append((px * s + random.uniform(-0.0012, 0.0012), y,
                      pz * s + random.uniform(-0.0012, 0.0012)))
for j in range(NY - 1):
    for i in range(NPTS):
        i2 = (i + 1) % NPTS
        faces.append((j * NPTS + i, j * NPTS + i2,
                      (j + 1) * NPTS + i2, (j + 1) * NPTS + i))
c0 = len(verts); verts.append((0.0, -YL * 0.5, 0.05))
c1 = len(verts); verts.append((0.0, YL * 0.5, 0.05))
for i in range(NPTS):
    i2 = (i + 1) % NPTS
    faces.append((c0, i2, i))
    faces.append((c1, (NY - 1) * NPTS + i, (NY - 1) * NPTS + i2))

me = bpy.data.meshes.new(ASSET + '_mesh')
me.from_pydata(verts, [], faces)
me.validate(verbose=False)
me.update()
ob = bpy.data.objects.new(ASSET, me)
scene.collection.objects.link(ob)
me.materials.append(M_WOOD)
me.materials.append(M_BARK)

# chamfers: end rims + pith ridge
bm = bmesh.new(); bm.from_mesh(me)
ymin = min(v.co.y for v in bm.verts); ymax = max(v.co.y for v in bm.verts)
rim = [e for e in bm.edges
       if (abs(e.verts[0].co.y - ymin) < 1e-6 and abs(e.verts[1].co.y - ymin) < 1e-6)
       or (abs(e.verts[0].co.y - ymax) < 1e-6 and abs(e.verts[1].co.y - ymax) < 1e-6)]
apex_ids = set(j * NPTS for j in range(NY))
ridge = [e for e in bm.edges if e.verts[0].index in apex_ids and e.verts[1].index in apex_ids]
try:
    bmesh.ops.bevel(bm, geom=rim, offset=0.0040, offset_type='OFFSET', segments=2,
                    profile=0.5, affect='EDGES', clamp_overlap=True)
    bm.verts.ensure_lookup_table()
except Exception as e:
    print('rim bevel failed:', e)
bm.to_mesh(me); bm.free(); me.update()

bpy.ops.object.select_all(action='DESELECT')
ob.select_set(True)
ctx.view_layer.objects.active = ob
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.normals_make_consistent(inside=False)
bpy.ops.object.mode_set(mode='OBJECT')

# material split: bark on the curved surface, split wood on faces/caps
for p in me.polygons:
    n = p.normal; c = p.center
    r = math.hypot(c.x, c.z)
    p.material_index = 1 if (abs(n.y) < 0.55 and r > 0.90 * R) else 0

assert_material_slots(ob, {"Mat_BirchBark", "Mat_SplitWood"})

# exact size 0.14 x 0.45 x 0.12, resting on Z=0, centred in X/Y
xs = [v.co.x for v in me.vertices]; zs = [v.co.z for v in me.vertices]
sx = 0.14 / (max(xs) - min(xs)); sz = 0.12 / (max(zs) - min(zs))
for v in me.vertices:
    v.co.x *= sx; v.co.z *= sz
xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]; zs = [v.co.z for v in me.vertices]
dx = -(max(xs) + min(xs)) * 0.5
dy = -(max(ys) + min(ys)) * 0.5
dz = -min(zs)
for v in me.vertices:
    v.co.x += dx; v.co.y += dy; v.co.z += dz
me.update()

# ---------------- FINALIZE ----------------
bpy.ops.object.select_all(action='DESELECT')
ob.select_set(True)
ctx.view_layer.objects.active = ob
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
    bpy.ops.object.shade_auto_smooth(angle=math.radians(35))
except Exception:
    bpy.ops.object.shade_smooth()

scene.cursor.location = (0.0, 0.0, 0.0)
bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
ob['asset'] = ASSET
ob['size_m'] = '0.14 x 0.45 x 0.12'
ob['materials'] = 'Mat_BirchBark, Mat_SplitWood'

# ---------------- SAVE + EXPORT ----------------
try:
    bpy.ops.file.pack_all()
except Exception as e:
    print('pack_all failed:', e)
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath('blender/%s.blend' % ASSET))

fbx_path = os.path.abspath('Models/fbx/%s.fbx' % ASSET)
try:
    bpy.ops.export_scene.fbx(filepath=fbx_path, use_selection=False,
                             apply_scale_options='FBX_SCALE_UNITS',
                             axis_forward='-Z', axis_up='Y',
                             path_mode='COPY', embed_textures=True)
except Exception as e:
    print('FBX export failed:', e)

glb_path = os.path.abspath('Models/glb/%s.glb' % ASSET)
try:
    bpy.ops.export_scene.gltf(filepath=glb_path, export_format='GLB',
                              use_selection=False, export_apply=True)
except Exception as e:
    print('GLB export failed:', e)

# ---------------- REPORT ----------------
mw = ob.matrix_world
pts = [mw @ v.co for v in ob.data.vertices]
mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
print('BUILD OK %s | tris=%d | size X%.3f Y%.3f Z%.3f | min Z %.4f | loc %s | uv=%s | mats=%s'
      % (ASSET, sum(len(p.vertices) - 2 for p in ob.data.polygons),
         mx.x - mn.x, mx.y - mn.y, mx.z - mn.z, mn.z,
         tuple(round(c, 4) for c in ob.location),
         [l.name for l in ob.data.uv_layers],
         [m.name for m in ob.data.materials if m]))
for f in (os.path.abspath('blender/%s.blend' % ASSET), fbx_path, glb_path):
    print('FILE %s | %s bytes' % (f, os.path.getsize(f) if os.path.exists(f) else 'MISSING'))

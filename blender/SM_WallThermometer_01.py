# -*- coding: utf-8 -*-
# SM_WallThermometer_01 - spirit wall thermometer, 0.08 x 0.03 x 0.35 m
# Origin at the centre of the back wall, scale facing -Y.
# Child: Thermometer_Liquid - origin on the -50C mark, grows along +Z (scale Z in Unity)
import bpy, math, os
from mathutils import Vector, Euler

ASSET = 'SM_WallThermometer_01'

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

scene = bpy.context.scene
ctx = bpy.context
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1.0

# ---------------- MATERIALS ----------------
def mat_pbr(name, rgb, metallic, rough):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    b.inputs['Base Color'].default_value = (rgb[0], rgb[1], rgb[2], 1.0)
    b.inputs['Metallic'].default_value = metallic
    b.inputs['Roughness'].default_value = rough
    m.diffuse_color = (rgb[0], rgb[1], rgb[2], 1.0)
    m.metallic = metallic
    m.roughness = rough
    return m, b

M_TIN, _ = mat_pbr('Mat_TinCase', (0.56, 0.57, 0.59), 0.85, 0.40)
M_ENAMEL, _ = mat_pbr('Mat_WhiteEnamel', (0.86, 0.85, 0.79), 0.05, 0.30)
M_INK, _ = mat_pbr('Mat_ScaleInk', (0.045, 0.045, 0.05), 0.0, 0.45)
M_GLASS, bg = mat_pbr('Mat_ClearGlass', (0.90, 0.94, 0.94), 0.0, 0.05)
def setin(node, names, val):
    for nm in names:
        if nm in node.inputs:
            node.inputs[nm].default_value = val
            return
setin(bg, ['Transmission Weight', 'Transmission'], 1.0)
setin(bg, ['IOR'], 1.45)
setin(bg, ['Alpha'], 0.22)
try:
    M_GLASS.blend_method = 'BLEND'
except Exception:
    pass
try:
    M_GLASS.surface_render_method = 'BLENDED'
except Exception:
    pass
M_GLASS.use_backface_culling = False
M_ALCO, _ = mat_pbr('Mat_RedAlcohol', (0.42, 0.015, 0.02), 0.0, 0.10)

# ---------------- MESH HELPERS ----------------
def raw_obj(name, verts, faces, mat, smooth=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.validate(verbose=False)
    me.update()
    ob = bpy.data.objects.new(name, me)
    scene.collection.objects.link(ob)
    if mat is not None:
        me.materials.append(mat)
    if smooth:
        for i in smooth:
            if i < len(me.polygons):
                me.polygons[i].use_smooth = True
    return ob

def boxb(name, x0, x1, y0, y1, z0, z1, mat, bevel=0.0, segs=2):
    sx, sy, sz = (x1 - x0, y1 - y0, z1 - z0)
    cx, cy, cz = ((x0 + x1) * 0.5, (y0 + y1) * 0.5, (z0 + z1) * 0.5)
    base = [(-0.5,-0.5,-0.5),(0.5,-0.5,-0.5),(0.5,0.5,-0.5),(-0.5,0.5,-0.5),
            (-0.5,-0.5,0.5),(0.5,-0.5,0.5),(0.5,0.5,0.5),(-0.5,0.5,0.5)]
    verts = [(cx + v[0]*sx, cy + v[1]*sy, cz + v[2]*sz) for v in base]
    faces = [(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]
    ob = raw_obj(name, verts, faces, mat)
    if bevel > 0:
        import bmesh
        bm = bmesh.new(); bm.from_mesh(ob.data)
        try:
            bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, offset_type='OFFSET',
                            segments=segs, profile=0.5, affect='EDGES', clamp_overlap=True)
            bm.to_mesh(ob.data); ob.data.update()
        except Exception:
            pass
        bm.free()
    return ob

def cyl(name, center, r, h, mat, segs=24):
    verts = []; faces = []; sm = []
    for i in range(segs):
        a = 2.0*math.pi*i/segs
        verts.append((r*math.cos(a), r*math.sin(a), -h*0.5))
    for i in range(segs):
        a = 2.0*math.pi*i/segs
        verts.append((r*math.cos(a), r*math.sin(a), h*0.5))
    for i in range(segs):
        j = (i+1) % segs
        faces.append((i, j, j+segs, i+segs)); sm.append(len(faces)-1)
    cb = len(verts); verts.append((0.0, 0.0, -h*0.5))
    ct = len(verts); verts.append((0.0, 0.0, h*0.5))
    for i in range(segs):
        j = (i+1) % segs
        faces.append((cb, j, i)); faces.append((ct, i+segs, j+segs))
    out = [tuple(Vector(v) + Vector(center)) for v in verts]
    return raw_obj(name, out, faces, mat, sm)

def sphere(name, center, r, mat, segs=22, rings=12):
    verts = [(0.0, 0.0, -r)]
    for i in range(1, rings):
        phi = math.pi*i/rings - math.pi*0.5
        z = r*math.sin(phi); rr = r*math.cos(phi)
        for k in range(segs):
            a = 2.0*math.pi*k/segs
            verts.append((rr*math.cos(a), rr*math.sin(a), z))
    verts.append((0.0, 0.0, r))
    top = len(verts)-1
    faces = []
    for k in range(segs):
        k2 = (k+1) % segs
        faces.append((0, 1+k2, 1+k))
    for i in range(rings-2):
        b0 = 1+i*segs; b1 = 1+(i+1)*segs
        for k in range(segs):
            k2 = (k+1) % segs
            faces.append((b0+k, b0+k2, b1+k2, b1+k))
    b0 = 1+(rings-2)*segs
    for k in range(segs):
        k2 = (k+1) % segs
        faces.append((top, b0+k, b0+k2))
    out = [tuple(Vector(v) + Vector(center)) for v in verts]
    return raw_obj(name, out, faces, mat, list(range(len(faces))))

def torus(name, center, R, r, mat, seg_major=24, seg_minor=8, rot=None):
    verts = []; faces = []
    for i in range(seg_major):
        a = 2.0*math.pi*i/seg_major
        ca, sa = math.cos(a), math.sin(a)
        for k in range(seg_minor):
            b = 2.0*math.pi*k/seg_minor
            verts.append(((R+r*math.cos(b))*ca, (R+r*math.cos(b))*sa, r*math.sin(b)))
    for i in range(seg_major):
        i2 = (i+1) % seg_major
        for k in range(seg_minor):
            k2 = (k+1) % seg_minor
            faces.append((i*seg_minor+k, i2*seg_minor+k, i2*seg_minor+k2, i*seg_minor+k2))
    M = rot.to_matrix() if rot is not None else None
    out = []
    for v in verts:
        p = Vector(v)
        if M is not None:
            p = M @ p
        out.append(tuple(p + Vector(center)))
    return raw_obj(name, out, faces, mat, list(range(len(faces))))

def join(name, objs):
    objs = [o for o in objs if o is not None]
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    ctx.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    ob = ctx.view_layer.objects.active
    ob.name = name
    ob.data.name = name + '_mesh'
    return ob

def dedupe(ob):
    # Store the material each polygon wants before rebuilding the slot list.
    poly_mats = []
    for p in ob.data.polygons:
        if p.material_index < len(ob.material_slots):
            poly_mats.append(ob.material_slots[p.material_index].material)
        else:
            poly_mats.append(None)

    order = []
    seen = set()
    for m in poly_mats:
        if m is not None and m.name not in seen:
            seen.add(m.name)
            order.append(m)

    ob.data.materials.clear()
    for m in order:
        ob.data.materials.append(m)

    index = {m.name: i for i, m in enumerate(order)}
    for p, m in zip(ob.data.polygons, poly_mats):
        p.material_index = index.get(m.name, 0) if m is not None else 0

def finalize(ob):
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True); ctx.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    try:
        bpy.ops.mesh.normals_make_consistent(inside=False)
    except Exception:
        pass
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

def set_origin(ob, pivot):
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True); ctx.view_layer.objects.active = ob
    scene.cursor.location = Vector(pivot)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')

def add_text(txt, size, loc, mat):
    bpy.ops.object.text_add(location=(0, 0, 0))
    ob = ctx.view_layer.objects.active
    ob.data.body = txt
    ob.data.size = size
    ob.data.align_x = 'CENTER'
    ob.data.align_y = 'CENTER'
    ob.data.extrude = 0.0004
    ob.rotation_euler = Euler((math.radians(90), 0.0, 0.0), 'XYZ')
    ob.location = Vector(loc)
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True); ctx.view_layer.objects.active = ob
    bpy.ops.object.convert(target='MESH')
    ob = ctx.view_layer.objects.active
    ob.data.materials.append(mat)
    return ob

# ---------------- BODY ----------------
# X +-0.040 (0.08)   Y 0..-0.030 (0.03)   Z +-0.175 (0.35)
parts = []
parts.append(boxb('t_back', -0.040, 0.040, -0.004, 0.0, -0.175, 0.175, M_TIN, 0.004))
parts.append(boxb('t_rim_l', -0.040, -0.036, -0.030, -0.004, -0.175, 0.175, M_TIN, 0.0015))
parts.append(boxb('t_rim_r', 0.036, 0.040, -0.030, -0.004, -0.175, 0.175, M_TIN, 0.0015))
parts.append(boxb('t_rim_t', -0.036, 0.036, -0.030, -0.004, 0.167, 0.175, M_TIN, 0.0015))
parts.append(boxb('t_rim_b', -0.036, 0.036, -0.030, -0.004, -0.175, -0.167, M_TIN, 0.0015))
parts.append(boxb('t_plate', -0.034, 0.034, -0.012, -0.006, -0.166, 0.166, M_ENAMEL, 0.001))
# nail ears
parts.append(torus('t_ear_t', (0.0, -0.0145, 0.157), 0.007, 0.0025, M_TIN, 22, 8,
                   rot=Euler((math.radians(90), 0.0, 0.0), 'XYZ')))
parts.append(torus('t_ear_b', (0.0, -0.0145, -0.157), 0.007, 0.0025, M_TIN, 22, 8,
                   rot=Euler((math.radians(90), 0.0, 0.0), 'XYZ')))
# glass capillary + reservoir
TX, TY = 0.020, -0.020
parts.append(cyl('t_tube', (TX, TY, -0.001), 0.0042, 0.294, M_GLASS, 20))
parts.append(sphere('t_tube_top', (TX, TY, 0.146), 0.0042, M_GLASS, 18, 10))
parts.append(sphere('t_bulb', (TX, -0.0195, -0.140), 0.0095, M_GLASS, 22, 12))

# scale -50 .. +40
ZMIN, ZMAX = -0.125, 0.100
def tz(t):
    return ZMIN + (t + 50.0) / 90.0 * (ZMAX - ZMIN)

for t in range(-50, 41, 2):
    z = tz(t)
    major = (t % 10 == 0)
    x0 = -0.030 if major else -0.0255
    parts.append(boxb('t_tick_%d' % t, x0, -0.020, -0.0126, -0.0121,
                      z - 0.00035, z + 0.00035, M_INK))
for t in range(-50, 41, 10):
    parts.append(add_text(('+' if t > 0 else '') + str(t), 0.0105,
                          (-0.0075, -0.0130, tz(t)), M_INK))

thermo = join(ASSET, parts)
dedupe(thermo)
finalize(thermo)
set_origin(thermo, (0.0, 0.0, 0.0))

# ---------------- LIQUID ----------------
Z_BOT, Z_TOP = -0.125, -0.060
liq = cyl('Thermometer_Liquid', (TX, TY, (Z_BOT + Z_TOP) * 0.5), 0.0026,
          Z_TOP - Z_BOT, M_ALCO, 16)
liq.data.materials.clear()
liq.data.materials.append(M_ALCO)
finalize(liq)
set_origin(liq, (TX, TY, Z_BOT))

liq.parent = thermo
liq.matrix_parent_inverse = thermo.matrix_world.inverted()

bpy.ops.object.select_all(action='DESELECT')
for o in (thermo, liq):
    o.select_set(True)
ctx.view_layer.objects.active = thermo
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
scene.cursor.location = (0.0, 0.0, 0.0)

thermo['asset'] = ASSET
thermo['pivot'] = 'centre of back wall'
liq['pivot'] = '-50C mark, grows along +Z'
thermo['size_m'] = '0.08 x 0.03 x 0.35'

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
def info(o):
    mw = o.matrix_world
    pts = [mw @ v.co for v in o.data.vertices]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return ('%s | tris=%d | size X%.4f Y%.4f Z%.4f | min(%.4f, %.4f, %.4f) | loc %s | parent %s | mats %s'
            % (o.name, sum(len(p.vertices) - 2 for p in o.data.polygons),
               mx.x - mn.x, mx.y - mn.y, mx.z - mn.z, mn.x, mn.y, mn.z,
               tuple(round(c, 4) for c in o.location),
               o.parent.name if o.parent else 'None',
               [m.name for m in o.data.materials if m]))

print('BUILD OK')
print(info(thermo))
print(info(liq))
for f in (os.path.abspath('blender/%s.blend' % ASSET), fbx_path, glb_path):
    print('FILE %s | %s bytes' % (f, os.path.getsize(f) if os.path.exists(f) else 'MISSING'))

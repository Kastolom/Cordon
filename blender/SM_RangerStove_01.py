# -*- coding: utf-8 -*-
# SM_RangerStove_01 - brick + cast iron ranger stove, 0.65 x 0.85 x 2.10 m
# Origin (0,0,0) at the floor, front faces -Y.
# Children: Stove_FireDoor (left hinge axis), Stove_AshpitDrawer (front panel centre),
#           Stove_DamperValve (chimney damper at Z=1.65, ring handle in front)
import bpy, bmesh, math, random, os, sys
from mathutils import Vector, Matrix, Euler

try:
    _HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _HERE = os.path.abspath("blender")
sys.path.insert(0, _HERE)
from lib.material_utils import dedupe_preserving_materials, assert_material_slots

ASSET = 'SM_RangerStove_01'
random.seed(11)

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

TEX = 'E:/OpenCode_Workplaces/Cordon/Textures'
BRICK_DIFF = TEX + '/red_brick_03/diff.jpg'
BRICK_NOR = TEX + '/red_brick_03/nor_gl.jpg'
IRON_DIFF = TEX + '/rusty_metal_03/diff_dark.jpg'
if not os.path.exists(IRON_DIFF):
    IRON_DIFF = TEX + '/rusty_metal_03/diff.jpg'
IRON_NOR = TEX + '/rusty_metal_03/nor_gl.jpg'
for p in (BRICK_DIFF, BRICK_NOR, IRON_DIFF, IRON_NOR):
    if not os.path.exists(p):
        print('WARNING missing texture:', p)

# ---------------- MATERIALS ----------------
def base_mat(name, rgb, metallic, rough, emit=None, estr=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    b.inputs['Base Color'].default_value = (rgb[0], rgb[1], rgb[2], 1.0)
    b.inputs['Metallic'].default_value = metallic
    b.inputs['Roughness'].default_value = rough
    if emit is not None:
        if 'Emission Color' in b.inputs:
            b.inputs['Emission Color'].default_value = (emit[0], emit[1], emit[2], 1.0)
        if 'Emission Strength' in b.inputs:
            b.inputs['Emission Strength'].default_value = estr
    m.diffuse_color = (rgb[0], rgb[1], rgb[2], 1.0)
    m.metallic = metallic
    m.roughness = rough
    return m, nt, b

def tex_node(nt, path, cs='sRGB', loc=(-760, 320)):
    img = bpy.data.images.load(path, check_existing=True)
    try:
        img.colorspace_settings.name = cs
    except Exception:
        pass
    n = nt.nodes.new('ShaderNodeTexImage')
    n.image = img
    n.location = loc
    return n

def normal_node(nt, path, strength=1.0):
    t = tex_node(nt, path, 'Non-Color', (-760, -120))
    nm = nt.nodes.new('ShaderNodeNormalMap')
    nm.inputs['Strength'].default_value = strength
    nm.location = (-420, -120)
    nt.links.new(t.outputs['Color'], nm.inputs['Color'])
    return nm

M_BRICK, nt, bs = base_mat('Mat_RedBrick', (0.33, 0.11, 0.07), 0.0, 0.85)
if os.path.exists(BRICK_DIFF):
    t = tex_node(nt, BRICK_DIFF)
    nt.links.new(t.outputs['Color'], bs.inputs['Base Color'])
if os.path.exists(BRICK_NOR):
    nm = normal_node(nt, BRICK_NOR, 1.0)
    nt.links.new(nm.outputs['Normal'], bs.inputs['Normal'])

# Light fireclay lining for the firebox interior.
FIRECLAY_DIFF = TEX + '/pbr/_generated/T_Fireclay_BaseColor.png'
FIRECLAY_NOR = TEX + '/pbr/_generated/T_Fireclay_Normal.png'
M_FIRECLAY, nt, bs = base_mat('Mat_FireclayBrick', (0.62, 0.58, 0.48), 0.0, 0.85)
if os.path.exists(FIRECLAY_DIFF):
    t = tex_node(nt, FIRECLAY_DIFF)
    nt.links.new(t.outputs['Color'], bs.inputs['Base Color'])
if os.path.exists(FIRECLAY_NOR):
    nm = normal_node(nt, FIRECLAY_NOR, 1.0)
    nt.links.new(nm.outputs['Normal'], bs.inputs['Normal'])

M_IRON, nt, bs = base_mat('Mat_CastIron', (0.055, 0.05, 0.048), 0.85, 0.65)
if os.path.exists(IRON_DIFF):
    t = tex_node(nt, IRON_DIFF)
    nt.links.new(t.outputs['Color'], bs.inputs['Base Color'])
if os.path.exists(IRON_NOR):
    nm = normal_node(nt, IRON_NOR, 1.0)
    nt.links.new(nm.outputs['Normal'], bs.inputs['Normal'])

# Dark cast iron for the cooking plates: stands out against the rusty top.
M_IRON_DARK, _, _ = base_mat('Mat_CastIronDark', (0.030, 0.032, 0.036), 0.90, 0.55)

M_STEEL, _, _ = base_mat('Mat_Steel_Handle', (0.58, 0.58, 0.56), 0.9, 0.3)
M_EMBER, _, _ = base_mat('Mat_EmberBed', (0.06, 0.045, 0.04), 0.0, 0.9,
                         emit=(1.0, 0.36, 0.08), estr=0.2)

# ---------------- MESH HELPERS ----------------
def raw_obj(name, verts, faces, mat, smooth_faces=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.validate(verbose=False)
    me.update()
    ob = bpy.data.objects.new(name, me)
    scene.collection.objects.link(ob)
    if mat is not None:
        me.materials.append(mat)
    if smooth_faces:
        for i in smooth_faces:
            if i < len(me.polygons):
                me.polygons[i].use_smooth = True
    return ob

def bev(ob, offset, segs=2):
    bm = bmesh.new(); bm.from_mesh(ob.data)
    try:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=offset, offset_type='OFFSET',
                        segments=segs, profile=0.5, affect='EDGES', clamp_overlap=True)
        bm.to_mesh(ob.data); ob.data.update()
    except Exception:
        pass
    bm.free()

def box(name, center, size, mat, bevel=0.0, segs=2, rot=None):
    sx, sy, sz = size
    base = [(-0.5,-0.5,-0.5),(0.5,-0.5,-0.5),(0.5,0.5,-0.5),(-0.5,0.5,-0.5),
            (-0.5,-0.5,0.5),(0.5,-0.5,0.5),(0.5,0.5,0.5),(-0.5,0.5,0.5)]
    R = rot.to_matrix() if rot is not None else None
    verts = []
    for v in base:
        p = Vector((v[0]*sx, v[1]*sy, v[2]*sz))
        if R is not None:
            p = R @ p
        verts.append(tuple(p + Vector(center)))
    faces = [(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]
    ob = raw_obj(name, verts, faces, mat)
    if bevel > 0:
        bev(ob, bevel, segs)
    return ob

def boxb(name, x0, x1, y0, y1, z0, z1, mat, bevel=0.0):
    return box(name, ((x0+x1)*0.5, (y0+y1)*0.5, (z0+z1)*0.5),
               (x1-x0, y1-y0, z1-z0), mat, bevel=bevel)

def cyl(name, center, r, h, mat, segs=32, axis='Z', r2=None, rot=None):
    rt = r if r2 is None else r2
    verts = []; faces = []; sm = []
    for i in range(segs):
        a = 2.0*math.pi*i/segs
        verts.append((r*math.cos(a), r*math.sin(a), -h*0.5))
    for i in range(segs):
        a = 2.0*math.pi*i/segs
        verts.append((rt*math.cos(a), rt*math.sin(a), h*0.5))
    for i in range(segs):
        j = (i+1) % segs
        faces.append((i, j, j+segs, i+segs)); sm.append(len(faces)-1)
    cb = len(verts); verts.append((0.0, 0.0, -h*0.5))
    ct = len(verts); verts.append((0.0, 0.0, h*0.5))
    for i in range(segs):
        j = (i+1) % segs
        faces.append((cb, j, i)); faces.append((ct, i+segs, j+segs))
    if rot is not None:
        M = rot.to_matrix()
    elif axis == 'Y':
        M = Matrix.Rotation(math.radians(-90), 3, 'X')
    elif axis == 'X':
        M = Matrix.Rotation(math.radians(90), 3, 'Y')
    else:
        M = None
    out = []
    for v in verts:
        p = Vector(v)
        if M is not None:
            p = M @ p
        out.append(tuple(p + Vector(center)))
    return raw_obj(name, out, faces, mat, sm)

def ring(name, cx, cy, r_out, r_in, z0, z1, mat, segs=48):
    verts = []; faces = []; n = segs
    for i in range(n):
        a = 2.0*math.pi*i/n
        verts.append((cx+r_out*math.cos(a), cy+r_out*math.sin(a), z0))
    for i in range(n):
        a = 2.0*math.pi*i/n
        verts.append((cx+r_out*math.cos(a), cy+r_out*math.sin(a), z1))
    for i in range(n):
        a = 2.0*math.pi*i/n
        verts.append((cx+r_in*math.cos(a), cy+r_in*math.sin(a), z0))
    for i in range(n):
        a = 2.0*math.pi*i/n
        verts.append((cx+r_in*math.cos(a), cy+r_in*math.sin(a), z1))
    for i in range(n):
        j = (i+1) % n
        faces.append((i, j, j+n, i+n))
        faces.append((2*n+i, 3*n+i, 3*n+j, 2*n+j))
        faces.append((n+i, n+j, 3*n+j, 3*n+i))
        faces.append((i, 2*n+i, 2*n+j, j))
    return raw_obj(name, verts, faces, mat, list(range(0, 4*n)))

def torus(name, center, R, r, mat, seg_major=26, seg_minor=10, rot=None):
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

def finalize(ob, cube_uv=None):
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
    if cube_uv:
        try:
            bpy.ops.uv.cube_project(cube_size=cube_uv, correct_aspect=True, scale_to_bounds=False)
        except Exception:
            pass
    bpy.ops.object.mode_set(mode='OBJECT')
    try:
        bpy.ops.object.shade_auto_smooth(angle=math.radians(32))
    except Exception:
        bpy.ops.object.shade_smooth()

def set_origin(ob, pivot):
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True); ctx.view_layer.objects.active = ob
    scene.cursor.location = Vector(pivot)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')

# ---------------- DIMENSIONS (pre-fit) ----------------
CASE = 0.319
CDEP = 0.410
TOPZ = 0.900
WALL = 0.055
INX = CASE - WALL
INY = CDEP - WALL
FRONT = -CDEP
BACK = CDEP
PLATE_TOP = 0.945
HINGE = (-0.215, -0.420, 0.605)
DOOR_Y0 = -0.428
DOOR_Y1 = -0.412
DRAWER_ORIGIN = (0.0, -0.428, 0.210)
VALVE_ORIGIN = (0.0, 0.245, 1.648)
CHX, CHY, CHR = 0.0, 0.245, 0.070

# ---------------- BRICK BODY ----------------
brick = []
brick.append(boxb('plinth', -0.325, 0.325, -0.425, 0.425, 0.0, 0.055, M_BRICK, 0.008))
brick.append(boxb('back_wall', -CASE, CASE, INY, BACK, 0.055, 0.845, M_BRICK, 0.004))
brick.append(boxb('left_wall', -CASE, -INX, -INY, INY, 0.055, 0.845, M_BRICK, 0.004))
brick.append(boxb('right_wall', INX, CASE, -INY, INY, 0.055, 0.845, M_BRICK, 0.004))
brick.append(boxb('top_cap', -CASE, CASE, FRONT, BACK, 0.845, TOPZ, M_BRICK, 0.004))
brick.append(boxb('front_a', -CASE, CASE, FRONT, -INY, 0.055, 0.090, M_BRICK, 0.003))
brick.append(boxb('front_b', -CASE, CASE, FRONT, -INY, 0.330, 0.400, M_BRICK, 0.003))
brick.append(boxb('front_c', -CASE, CASE, FRONT, -INY, 0.815, 0.845, M_BRICK, 0.003))
brick.append(boxb('front_dl', -CASE, -0.205, FRONT, -INY, 0.400, 0.815, M_BRICK, 0.003))
brick.append(boxb('front_dr', 0.205, CASE, FRONT, -INY, 0.400, 0.815, M_BRICK, 0.003))
brick.append(boxb('front_al', -CASE, -0.180, FRONT, -INY, 0.090, 0.330, M_BRICK, 0.003))
brick.append(boxb('front_ar', 0.180, CASE, FRONT, -INY, 0.090, 0.330, M_BRICK, 0.003))
# Fireclay hearth: a frame with one through-cut exactly under the grate bars.
HEARTH_X = 0.190
HEARTH_Y0 = -0.100
HEARTH_Y1 = 0.190
brick.append(boxb('hearth_front', -INX, INX, -INY, HEARTH_Y0, 0.355, 0.400, M_FIRECLAY, 0.003))
brick.append(boxb('hearth_back', -INX, INX, HEARTH_Y1, INY, 0.355, 0.400, M_FIRECLAY, 0.003))
brick.append(boxb('hearth_left', -INX, -HEARTH_X, HEARTH_Y0, HEARTH_Y1, 0.355, 0.400, M_FIRECLAY, 0.003))
brick.append(boxb('hearth_right', HEARTH_X, INX, HEARTH_Y0, HEARTH_Y1, 0.355, 0.400, M_FIRECLAY, 0.003))

brick.append(boxb('lining_l', -INX, -INX + 0.010, -INY, INY, 0.400, 0.845, M_FIRECLAY, 0.002))
brick.append(boxb('lining_r', INX - 0.010, INX, -INY, INY, 0.400, 0.845, M_FIRECLAY, 0.002))
brick.append(boxb('lining_b', -INX, INX, INY - 0.010, INY, 0.400, 0.845, M_FIRECLAY, 0.002))
brick.append(boxb('lining_t', -INX, INX, -INY, INY, 0.835, 0.845, M_FIRECLAY, 0.002))

# ---------------- CAST IRON ----------------
iron = []
iron.append(boxb('cook_plate', -0.325, 0.325, -0.425, 0.425, TOPZ, PLATE_TOP, M_IRON, 0.006))
iron.append(boxb('front_lip', -0.325, 0.325, -0.425, -0.405, PLATE_TOP, 0.957, M_IRON, 0.003))
for i, cxx in enumerate((-0.148, 0.148)):
    iron.append(ring('burner_ring_%d' % (i+1), cxx, -0.095, 0.105, 0.072, PLATE_TOP, 0.958, M_IRON_DARK, 56))
    iron.append(cyl('burner_lid_%d' % (i+1), (cxx, -0.095, 0.9495), 0.0735, 0.011, M_IRON_DARK, 56))

# Square brick flue with masonry bands.
brick.append(boxb('chimney', CHX-0.120, CHX+0.120, CHY-0.120, CHY+0.120, 0.940, 2.100, M_BRICK, 0.004))
brick.append(boxb('flue_collar', CHX-0.140, CHX+0.140, CHY-0.140, CHY+0.140, 0.945, 1.005, M_BRICK, 0.003))
brick.append(boxb('damper_collar', CHX-0.140, CHX+0.140, CHY-0.140, CHY+0.140, 1.620, 1.680, M_BRICK, 0.003))
brick.append(boxb('chimney_rim', CHX-0.140, CHX+0.140, CHY-0.140, CHY+0.140, 2.060, 2.100, M_BRICK, 0.004))
for i in range(7):
    iron.append(cyl('grate_%d' % i, (-0.156 + i*0.052, 0.045, 0.390), 0.009, 0.360, M_IRON, 14, axis='Y'))

steel_body = [
    boxb('latch_keeper', 0.215, 0.250, -0.436, -0.410, 0.688, 0.722, M_STEEL, 0.003),
    boxb('hinge_plate_a', -0.238, -0.208, -0.420, -0.410, 0.425, 0.470, M_STEEL, 0.002),
    boxb('hinge_plate_b', -0.238, -0.208, -0.420, -0.410, 0.720, 0.770, M_STEEL, 0.002),
]
body = join(ASSET, brick + iron + steel_body)

# ---------------- FIRE DOOR ----------------
d = []
d.append(boxb('d_left', -0.215, -0.183, DOOR_Y0, DOOR_Y1, 0.395, 0.815, M_IRON, 0.003))
d.append(boxb('d_right', 0.183, 0.215, DOOR_Y0, DOOR_Y1, 0.395, 0.815, M_IRON, 0.003))
d.append(boxb('d_bottom', -0.183, 0.183, DOOR_Y0, DOOR_Y1, 0.395, 0.505, M_IRON, 0.003))
d.append(boxb('d_top', -0.183, 0.183, DOOR_Y0, DOOR_Y1, 0.780, 0.815, M_IRON, 0.003))
d.append(boxb('d_backing', -0.183, 0.183, -0.418, -0.414, 0.505, 0.780, M_IRON))
zv0, zv1, nsl, sh = 0.505, 0.780, 5, 0.026
gapp = ((zv1 - zv0) - nsl*sh) / (nsl + 1.0)
for k in range(nsl):
    zs = zv0 + gapp + k*(sh + gapp)
    d.append(boxb('d_slat_%d' % k, -0.183, 0.183, DOOR_Y0, DOOR_Y1, zs, zs+sh, M_IRON, 0.002))
d.append(boxb('d_mold_l', -0.222, -0.210, -0.432, -0.424, 0.395, 0.815, M_IRON, 0.002))
d.append(boxb('d_mold_r', 0.210, 0.222, -0.432, -0.424, 0.395, 0.815, M_IRON, 0.002))
d.append(boxb('d_mold_t', -0.222, 0.222, -0.432, -0.424, 0.803, 0.815, M_IRON, 0.002))
d.append(boxb('d_mold_b', -0.222, 0.222, -0.432, -0.424, 0.395, 0.407, M_IRON, 0.002))
d.append(cyl('hinge_a', (HINGE[0], HINGE[1], 0.4575), 0.014, 0.055, M_IRON, 20))
d.append(cyl('hinge_b', (HINGE[0], HINGE[1], 0.7525), 0.014, 0.055, M_IRON, 20))
d.append(boxb('strap_a', -0.208, -0.085, -0.434, -0.429, 0.445, 0.468, M_STEEL, 0.002))
d.append(boxb('strap_b', -0.208, -0.085, -0.434, -0.429, 0.742, 0.765, M_STEEL, 0.002))
d.append(cyl('latch_hub', (0.150, -0.429, 0.706), 0.017, 0.034, M_STEEL, 20, axis='Y'))
d.append(boxb('latch_lever', 0.140, 0.262, -0.452, -0.442, 0.696, 0.716, M_STEEL, 0.004))
d.append(cyl('latch_grip', (0.252, -0.447, 0.706), 0.009, 0.062, M_STEEL, 14))
door = join('Stove_FireDoor', d)

# ---------------- ASH PIT DRAWER ----------------
a = []
a.append(boxb('ap_face', -0.185, 0.185, -0.428, -0.412, 0.085, 0.335, M_IRON, 0.004))
a.append(boxb('ap_lip', -0.185, 0.185, -0.436, -0.428, 0.315, 0.335, M_IRON, 0.002))
a.append(boxb('ap_floor', -0.168, 0.168, -0.412, 0.300, 0.095, 0.110, M_IRON, 0.002))
a.append(boxb('ap_wl', -0.168, -0.152, -0.412, 0.300, 0.095, 0.290, M_IRON, 0.002))
a.append(boxb('ap_wr', 0.152, 0.168, -0.412, 0.300, 0.095, 0.290, M_IRON, 0.002))
a.append(boxb('ap_back', -0.168, 0.168, 0.284, 0.300, 0.095, 0.290, M_IRON, 0.002))
a.append(cyl('ap_stem_l', (-0.065, -0.444, 0.205), 0.007, 0.034, M_STEEL, 12, axis='Y'))
a.append(cyl('ap_stem_r', (0.065, -0.444, 0.205), 0.007, 0.034, M_STEEL, 12, axis='Y'))
a.append(cyl('ap_grip', (0.0, -0.461, 0.205), 0.0085, 0.150, M_STEEL, 14, axis='X'))
drawer = join('Stove_AshpitDrawer', a)

# ---------------- DAMPER ----------------
# Closed, the valve is pushed deep into the flue: only a thin metal edge
# peeks out of the brick band and the ring handle stays in front.
# The controller slides it out 16 cm, so the plate emerges in front of the bricks.
DM_PLATE_Y0 = 0.100
DM_PLATE_Y1 = 0.365
v = []
v.append(boxb('dm_plate', -0.078, 0.078, DM_PLATE_Y0, DM_PLATE_Y1, 1.641, 1.655, M_IRON, 0.002))
v.append(cyl('dm_stem', (0.0, DM_PLATE_Y0 - 0.0075, 1.648), 0.006, 0.015, M_STEEL, 12, axis='Y'))
v.append(torus('dm_ring', (0.0, DM_PLATE_Y0 - 0.045, 1.648), 0.030, 0.007, M_STEEL, 26, 10))
valve = join('Stove_DamperValve', v)

for o in (body, door, drawer, valve):
    dedupe_preserving_materials(o)

assert_material_slots(body, {"Mat_RedBrick", "Mat_CastIron", "Mat_CastIronDark", "Mat_FireclayBrick", "Mat_Steel_Handle"})
assert_material_slots(door, {"Mat_CastIron", "Mat_Steel_Handle"})
assert_material_slots(drawer, {"Mat_CastIron", "Mat_Steel_Handle"})
assert_material_slots(valve, {"Mat_CastIron", "Mat_Steel_Handle"})

# ---------------- EXACT FIT : 0.65 x 0.85 x 2.10 ----------------
TARGET = (0.650, 0.850, 2.100)
objs = [body, door, drawer, valve]
xs = []; ys = []; zs = []
for o in objs:
    for vv in o.data.vertices:
        xs.append(vv.co.x); ys.append(vv.co.y); zs.append(vv.co.z)
mnx, mxx = min(xs), max(xs)
mny, mxy = min(ys), max(ys)
mnz = min(zs)
kx = TARGET[0] / (mxx - mnx)
ky = TARGET[1] / (mxy - mny)
kz = TARGET[2] / (max(zs) - mnz)
cx = (mxx + mnx) * 0.5
cy = (mxy + mny) * 0.5
print('FIT k = %.4f %.4f %.4f' % (kx, ky, kz))
for o in objs:
    for vv in o.data.vertices:
        vv.co.x = (vv.co.x - cx) * kx
        vv.co.y = (vv.co.y - cy) * ky
        vv.co.z = (vv.co.z - mnz) * kz
    o.data.update()

def T(p):
    return ((p[0] - cx) * kx, (p[1] - cy) * ky, (p[2] - mnz) * kz)

# ---------------- FINALIZE ----------------
finalize(body, cube_uv=0.85)
finalize(door)
finalize(drawer)
finalize(valve)

# ---------------- ORIGINS + HIERARCHY ----------------
set_origin(body, (0.0, 0.0, 0.0))
set_origin(door, T(HINGE))
set_origin(drawer, T(DRAWER_ORIGIN))
set_origin(valve, T(VALVE_ORIGIN))

for ch in (door, drawer, valve):
    ch.parent = body
    ch.matrix_parent_inverse = body.matrix_world.inverted()

bpy.ops.object.select_all(action='DESELECT')
for o in objs:
    o.select_set(True)
ctx.view_layer.objects.active = body
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
scene.cursor.location = (0.0, 0.0, 0.0)

body['asset'] = ASSET
door['pivot'] = 'left hinge axis (rotate local Z)'
drawer['slide_axis'] = '-Y'
valve['slide_axis'] = 'Y (Z=1.65 damper)'
body['size_m'] = '0.65 x 0.85 x 2.10'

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
    pts = [mw @ vv.co for vv in o.data.vertices]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return ('%-22s tris=%5d | size X%.3f Y%.3f Z%.3f | min Z %.4f | loc (%.3f, %.3f, %.3f) | parent %s'
            % (o.name, sum(len(p.vertices)-2 for p in o.data.polygons),
               mx.x-mn.x, mx.y-mn.y, mx.z-mn.z, mn.z,
               o.location.x, o.location.y, o.location.z,
               o.parent.name if o.parent else 'None'))

print('BUILD OK')
allmn = [9, 9, 9]; allmx = [-9, -9, -9]
for o in objs:
    print(info(o))
    mw = o.matrix_world
    for vv in o.data.vertices:
        p = mw @ vv.co
        allmn[0] = min(allmn[0], p.x); allmx[0] = max(allmx[0], p.x)
        allmn[1] = min(allmn[1], p.y); allmx[1] = max(allmx[1], p.y)
        allmn[2] = min(allmn[2], p.z); allmx[2] = max(allmx[2], p.z)
print('TOTAL SIZE X%.3f Y%.3f Z%.3f | min Z %.4f'
      % (allmx[0]-allmn[0], allmx[1]-allmn[1], allmx[2]-allmn[2], allmn[2]))
print('materials: ' + ', '.join(m.name for m in bpy.data.materials))
for f in (os.path.abspath('blender/%s.blend' % ASSET), fbx_path, glb_path):
    print('FILE %s | %s bytes' % (f, os.path.getsize(f) if os.path.exists(f) else 'MISSING'))

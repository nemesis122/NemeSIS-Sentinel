# Three design ideas in the NemeSIS Mechanics style: Tesla Coil, Molten Crucible, Tourbillon.
# Same studio, camera angle and materials as mechanics.py, so they sit well next to the other 31.
#   python3 ideas3.py <tesla|crucible|tourbillon> <out.png> [samples] [size] [load 0..1] [temp 0..1] [phase 0..1]
import bpy as b, sys, os, random
from math import *
from mathutils import Vector as V
from pathlib import Path
A = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]
MODEL, OUT = A[0], A[1]
SPP = int(A[2]) if len(A) > 2 else 64; SIZE = int(A[3]) if len(A) > 3 else 432
LOAD = float(A[4]) if len(A) > 4 else .4; TEMP = float(A[5]) if len(A) > 5 else .4; PH = float(A[6]) if len(A) > 6 else 0
T = tau

def mat(name, color, metal=.85, rough=.24):
    m = b.data.materials.new(name); m.use_nodes = True; p = m.node_tree.nodes['Principled BSDF']
    p.inputs['Base Color'].default_value = (*color, 1); p.inputs['Metallic'].default_value = metal; p.inputs['Roughness'].default_value = rough
    return m
def P(m): return m.node_tree.nodes['Principled BSDF']

b.ops.wm.read_factory_settings(use_empty=True)
sc = b.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True
sc.cycles.max_bounces = 12; sc.cycles.transmission_bounces = 12; sc.cycles.transparent_max_bounces = 16
sc.cycles.caustics_reflective = False; sc.cycles.caustics_refractive = False; sc.cycles.sample_clamp_indirect = 6
sc.render.resolution_x = sc.render.resolution_y = SIZE; sc.render.film_transparent = True; sc.cycles.film_transparent_glass = True
sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'
sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'
world = b.data.worlds.new('Studio'); sc.world = world; world.use_nodes = True; nt = world.node_tree
env = nt.nodes.new('ShaderNodeTexEnvironment'); env.image = b.data.images.load(str(Path(__file__).parent / 'hdri' / 'studio.exr'))
bg = nt.nodes['Background']; nt.links.new(env.outputs[0], bg.inputs[0]); bg.inputs[1].default_value = .65
if os.environ.get('DEVICE', 'AUTO') != 'CPU':
    pr = b.context.preferences.addons['cycles'].preferences
    for kind in ('OPTIX', 'CUDA', 'HIP', 'ONEAPI', 'METAL'):
        try:
            pr.compute_device_type = kind; pr.refresh_devices()
            g = [d for d in pr.devices if d.type == kind]; g = [d for d in g if not any(w in d.name for w in ('(TM) Graphics', 'Intel', 'Vega'))] or g
            if g:
                for d in pr.devices: d.use = d in g
                sc.cycles.device = 'GPU'; break
        except Exception: pass

steel = mat('Nickel', (.59, .65, .71), .94, .21); black = mat('Blued steel', (.045, .055, .069), .8, .29); iron = mat('Machined steel', (.21, .25, .3), .92, .31)
gold = mat('Brass', (.82, .46, .135), .87, .25); copper = mat('Copper', (.72, .21, .076), .92, .2)
green = mat('Jade enamel', (.022, .215, .158), .32, .24); rubber = mat('Rubber', (.012, .014, .016), 0, .46)
chrome = mat('Chrome', (.86, .88, .9), 1, .06)
glass = mat('Glass', (1, 1, 1), 0, .0); P(glass).inputs['Transmission Weight'].default_value = 1; P(glass).inputs['IOR'].default_value = 1.5

def shadow_clear(m):
    nt = m.node_tree; out = next(n for n in nt.nodes if n.bl_idname == 'ShaderNodeOutputMaterial'); src = out.inputs['Surface'].links[0].from_socket
    lp = nt.nodes.new('ShaderNodeLightPath'); tr = nt.nodes.new('ShaderNodeBsdfTransparent'); mx = nt.nodes.new('ShaderNodeMixShader')
    nt.links.new(lp.outputs['Is Shadow Ray'], mx.inputs['Fac']); nt.links.new(src, mx.inputs[1]); nt.links.new(tr.outputs['BSDF'], mx.inputs[2]); nt.links.new(mx.outputs['Shader'], out.inputs['Surface'])
shadow_clear(glass)

def emit(name, col, strength):
    m = b.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    o = nt.nodes.new('ShaderNodeOutputMaterial'); e = nt.nodes.new('ShaderNodeEmission'); e.inputs['Color'].default_value = (*col, 1); e.inputs['Strength'].default_value = strength
    nt.links.new(e.outputs[0], o.inputs['Surface']); return m
def blackbody_emit(name, kelvin, strength):
    m = b.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    o = nt.nodes.new('ShaderNodeOutputMaterial'); e = nt.nodes.new('ShaderNodeEmission'); bb = nt.nodes.new('ShaderNodeBlackbody'); bb.inputs[0].default_value = kelvin
    nt.links.new(bb.outputs[0], e.inputs['Color']); e.inputs['Strength'].default_value = strength; nt.links.new(e.outputs[0], o.inputs['Surface']); return m

cam_o = None
def camera(size=4.9, x=3, z=2, center=0):
    global cam_o
    cd = b.data.cameras.new('cam'); cd.type = 'ORTHO'; cd.ortho_scale = size; cam_o = b.data.objects.new('cam', cd); sc.collection.objects.link(cam_o); sc.camera = cam_o
    cam_o.location = (x, -11, z); cam_o.rotation_euler = (V((0, 0, center)) - cam_o.location).to_track_quat('-Z', 'Y').to_euler()
for pos, power, size, color in [((-4, -5, 6), 620, 4, (1, .89, .75)), ((4, -3, 2), 360, 3, (.69, .84, 1)), ((-1, 3, 4), 720, 3, (.93, .97, 1))]:
    L = b.data.lights.new('studio', 'AREA'); L.energy = power; L.shape = 'RECTANGLE'; L.size = size; L.size_y = size * .52; L.color = color
    o = b.data.objects.new('studio', L); sc.collection.objects.link(o); o.location = pos; o.rotation_euler = (-V(pos)).to_track_quat('-Z', 'Y').to_euler()

def finish(m, bev=0, smooth=True):
    o = b.context.object; o.data.materials.append(m)
    if smooth:
        for p in o.data.polygons: p.use_smooth = True
    if bev:
        md = o.modifiers.new('bevel', 'BEVEL'); md.width = bev; md.segments = 3; md.harden_normals = True; o.modifiers.new('wn', 'WEIGHTED_NORMAL')
    return o
def box(pos, dim, m, bev=.035):
    b.ops.mesh.primitive_cube_add(size=1, location=pos); o = b.context.object; o.scale = dim; b.ops.object.transform_apply(scale=True); return finish(m, bev, False)
def cyl(pos, r, d, m, axis='z', n=96, bev=.012, rot=None):
    b.ops.mesh.primitive_cylinder_add(vertices=n, radius=r, depth=d, location=pos, rotation=rot or {'x': (0, pi / 2, 0), 'y': (pi / 2, 0, 0), 'z': (0, 0, 0)}[axis])
    o = finish(m, bev, False)
    for p in o.data.polygons: p.use_smooth = len(p.vertices) == 4
    return o
def torus(pos, R, r, m, axis='z', seg=(128, 24)):
    b.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=seg[0], minor_segments=seg[1], location=pos,
                                   rotation={'x': (0, pi / 2, 0), 'y': (pi / 2, 0, 0), 'z': (0, 0, 0)}[axis]); return finish(m)
def ball(pos, r, m):
    b.ops.mesh.primitive_uv_sphere_add(segments=48, ring_count=24, radius=r, location=pos); return finish(m)
def curve(points, r, m, name='wire', res=4):
    cd = b.data.curves.new(name, 'CURVE'); cd.dimensions = '3D'; cd.bevel_depth = r; cd.bevel_resolution = res; cd.use_fill_caps = True
    sp = cd.splines.new('POLY'); sp.points.add(len(points) - 1)
    for p, c in zip(sp.points, points): p.co = (*c, 1)
    o = b.data.objects.new(name, cd); sc.collection.objects.link(o); cd.materials.append(m); return o
def plinth(z, w, d):
    box((0, 0, z), (w, d, .22), green, .065); box((0, 0, z - .13), (w * .98, d * .95, .07), iron)
    for x in (-w * .41, w * .41):
        for y in (-d * .36, d * .36):
            cyl((x, y, z + .13), .08, .06, steel, n=6); cyl((x, y, z - .215), .13, .11, rubber)
rng = random.Random(11)

# ---------------------------------------------------------------- Tesla coil
def bolt(a, c, rough, depth, r2):
    """Lightning between two points: midpoint displacement, a little sideways at every split."""
    pts = [V(a), V(c)]
    for d in range(depth):
        new = [pts[0]]
        for p0, p1 in zip(pts, pts[1:]):
            m = (p0 + p1) / 2; L = (p1 - p0).length
            m += V((r2.uniform(-1, 1), r2.uniform(-1, 1), r2.uniform(-1, 1))) * L * rough
            new += [m, p1]
        pts = new
    return pts
def tesla():
    camera(4.75, 3, 2.1, .05)
    plinth(-1.95, 2.6, 1.7)
    cyl((0, 0, -1.74), .95, .16, black); cyl((0, 0, -1.63), .9, .05, gold)
    sp = []
    for k in range(500):
        a = k / 500 * 3.2 * T; r = .45 + .13 * a / T; sp.append((r * cos(a), r * sin(a), -1.5))
    curve(sp, .028, copper, 'primary', 6)
    porcelain = mat('Porcelain', (.92, .9, .86), 0, .18)
    for a in range(6): cyl((.72 * cos(a * T / 6), .72 * sin(a * T / 6), -1.56), .035, .14, porcelain, n=24)
    former = mat('Bakelite', (.05, .025, .012), 0, .35)
    cyl((0, 0, -.35), .24, 2.3, former, n=96)
    turns = 150; sp = []
    for k in range(turns * 40):
        a = k / 40 * T; z = -1.42 + 2.12 * k / (turns * 40); sp.append((.247 * cos(a), .247 * sin(a), z))
    curve(sp, .0065, copper, 'secondary', 2)
    cyl((0, 0, .82), .27, .05, gold); cyl((0, 0, -1.48), .29, .06, gold)
    cyl((0, 0, .93), .08, .22, steel, n=32)
    alu = mat('Spun aluminium', (.8, .82, .85), 1, .16)
    torus((0, 0, 1.1), .52, .19, alu); cyl((0, 0, 1.1), .5, .06, alu, bev=.02)
    # lightning: more and longer arcs with load, from violet (cool) to blue-white (hot)
    hue = V((.55, .3, 1.0)).lerp(V((.75, .88, 1.0)), TEMP)
    core = emit('Arc core', tuple(V((1, 1, 1)).lerp(hue, .7)), 3.2 + 4 * TEMP)
    halo = emit('Arc', tuple(hue), 1.6 + 2 * TEMP)
    n = int(4 + 8 * LOAD); r2 = random.Random(int(PH * 997) + 5)
    for i in range(n):
        a0 = (i + r2.uniform(-.3, .3)) / n * T
        start = V((.66 * cos(a0), .66 * sin(a0), 1.1 + r2.uniform(-.06, .06)))
        reach = .45 + 1.0 * LOAD * r2.uniform(.55, 1.0)
        end = start + V((cos(a0), sin(a0), r2.uniform(-.35, .45))).normalized() * reach
        main = bolt(start, end, .22, 6, r2)
        curve([tuple(p) for p in main], .0045, core, 'arc', 2); curve([tuple(p) for p in main], .011, halo, 'arcglow', 2)
        for k in r2.sample(range(8, len(main) - 8), 3):
            bp = main[k]; bend = bp + (end - start).normalized() * reach * .3 + V((r2.uniform(-.25, .25), r2.uniform(-.25, .25), r2.uniform(-.2, .2)))
            br = bolt(bp, bend, .25, 4, r2); curve([tuple(p) for p in br], .0028, core, 'branch', 1)
        L = b.data.lights.new('arcglow', 'POINT'); L.energy = 6 + 12 * LOAD; L.color = tuple(hue); L.shadow_soft_size = .25
        o = b.data.objects.new('arcglow', L); o.visible_glossy = False; sc.collection.objects.link(o); o.location = main[len(main) // 2]
    L = b.data.lights.new('corona', 'POINT'); L.energy = 20 + 45 * LOAD; L.color = tuple(hue); L.shadow_soft_size = .7
    o = b.data.objects.new('corona', L); o.visible_glossy = False; sc.collection.objects.link(o); o.location = (0, -.5, 1.15)

# ---------------------------------------------------------------- Molten crucible
def lathe(profile, m, n=96, pos=(0, 0, 0)):
    """A turned part from a (radius, height) profile, like a potter's wheel."""
    vs, fs = [], []
    for j in range(n):
        a = T * j / n
        for r, z in profile: vs.append((r * cos(a), r * sin(a), z))
    k = len(profile)
    for j in range(n):
        for i in range(k - 1):
            a0 = j * k + i; a1 = ((j + 1) % n) * k + i; fs.append((a0, a1, a1 + 1, a0 + 1))
    me = b.data.meshes.new('lathe'); me.from_pydata(vs, [], fs); me.update()
    import bmesh as bm_; bm = bm_.new(); bm.from_mesh(me); bm_.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bm_.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    o = b.data.objects.new('lathe', me); sc.collection.objects.link(o); me.materials.append(m); o.location = pos; return o
def graphite():
    m = mat('Graphite crucible', (.05, .047, .045), 0, .42); nt = m.node_tree; p = P(m); p.inputs['Specular IOR Level'].default_value = .3
    co = nt.nodes.new('ShaderNodeTexCoord'); n = nt.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = 7; n.inputs['Detail'].default_value = 10
    nt.links.new(co.outputs['Object'], n.inputs['Vector'])
    sx = nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(co.outputs['Object'], sx.inputs[0])
    # scorched towards the rim: rust brown and white ash
    ramp = nt.nodes.new('ShaderNodeValToRGB'); ramp.color_ramp.elements[0].color = (.035, .033, .032, 1); ramp.color_ramp.elements[1].position = .82
    ramp.color_ramp.elements[1].color = (.09, .045, .025, 1); e = ramp.color_ramp.elements.new(.985); e.color = (.1, .09, .085, 1)
    mr = nt.nodes.new('ShaderNodeMapRange'); mr.inputs['From Min'].default_value = -.5; mr.inputs['From Max'].default_value = .55
    nt.links.new(sx.outputs['Z'], mr.inputs['Value'])
    add = nt.nodes.new('ShaderNodeMath'); add.operation = 'ADD'; nt.links.new(mr.outputs['Result'], add.inputs[0])
    mul = nt.nodes.new('ShaderNodeMath'); mul.operation = 'MULTIPLY'; mul.inputs[1].default_value = .35; nt.links.new(n.outputs['Fac'], mul.inputs[0]); nt.links.new(mul.outputs['Value'], add.inputs[1])
    nt.links.new(add.outputs['Value'], ramp.inputs[0]); nt.links.new(ramp.outputs[0], p.inputs['Base Color'])
    bp = nt.nodes.new('ShaderNodeBump'); bp.inputs['Strength'].default_value = .4; nt.links.new(n.outputs['Fac'], bp.inputs['Height']); nt.links.new(bp.outputs['Normal'], p.inputs['Normal'])
    return m
def crucible():
    camera(4.75, 3, 2.0, -.1)
    plinth(-1.95, 2.8, 1.7)
    kelvin = 1000 + 750 * TEMP                         # dark cherry red ... yellow white
    hot = blackbody_emit('Molten metal', kelvin, .9 + 2.4 * TEMP)
    # cast-iron ingot mould with three cavities; the metal in them glows
    mould = box((.42, 0, -1.6), (1.5, .95, .36), iron, .05)
    for k, x in enumerate((-.05, .42, .89)):
        b.ops.mesh.primitive_cube_add(size=1, location=(x, 0, -1.43)); cut = b.context.object; cut.scale = (.38, .7, .3)
        bo = mould.modifiers.new('cavity', 'BOOLEAN'); bo.object = cut; bo.operation = 'DIFFERENCE'; cut.hide_render = True
        lvl = min(1, max(0, LOAD * 3 - k * .7))       # under load the metal reaches the next cavity
        if lvl > .02: box((x, 0, -1.58 + .14 * lvl), (.36, .68, .02), hot, .01)
    # tilting frame
    for y in (-.62, .62):
        box((-.75, y, -.66), (.14, .12, 2.25), black, .03); cyl((-.75, y * 1.1, .32), .13, .1, gold, axis='y')
    cyl((-.75, 0, .32), .05, 1.5, steel, axis='y', n=32)
    tilt = radians(30 + 32 * LOAD)
    par = b.data.objects.new('cr', None); sc.collection.objects.link(par); par.location = (-.75, 0, .32); par.rotation_euler = (0, tilt, 0)
    # crucible: thick graphite pot turned on a lathe, built round the pivot
    cup = lathe([(.0, -.42), (.3, -.42), (.36, -.38), (.44, .1), (.53, .55), (.56, .6), (.5, .62), (.47, .58), (.4, .12), (.32, -.3), (.0, -.3)], graphite(), 96, (.3, 0, .05))
    cup.parent = par
    melt = lathe([(.0, .4), (.455, .4), (.47, .44), (.0, .44)], hot, 96, (.3, 0, .05)); melt.parent = par
    lipm = lathe([(.53, .58), (.6, .63), (.62, .66), (.52, .64)], graphite(), 96, (.3, 0, .05)); lipm.parent = par
    clamp = mat('Clamp ring', (.08, .085, .09), .9, .35)
    for z in (-.05, .3):
        t = b.data.objects.new('x', None)
        b.ops.mesh.primitive_torus_add(major_radius=.44 + z * .2, minor_radius=.03, location=(0, 0, 0)); o = finish(clamp); o.parent = par; o.location = (.3, 0, .05 + z)
    b.context.view_layer.update()
    lip = par.matrix_world @ V((.3 + .6, 0, .05 + .62))
    end = V((-.05, 0, -1.5))
    pts = []
    for k in range(40):
        t = k / 39; x = lip.x + (end.x - lip.x) * (1 - (1 - t) ** 2.2) + .015 * sin(t * 11 + PH * T); z = lip.z + (end.z - lip.z) * t
        pts.append((x, .0, z))
    curve(pts, .028 + .03 * LOAD, hot, 'stream', 8)
    # sparks fly from the splash
    r2 = random.Random(int(PH * 991) + 3); spark = blackbody_emit('Spark', 1450 + 450 * TEMP, 4)
    for i in range(int(12 + 30 * LOAD)):
        p = V((-.05 + r2.uniform(-.25, .25), r2.uniform(-.25, .25), -1.45 + r2.uniform(0, .5) * (1 + LOAD)))
        d = V((r2.uniform(-.6, .6), r2.uniform(-.3, .3), r2.uniform(.2, .8))).normalized() * r2.uniform(.04, .1)
        curve([tuple(p), tuple(p + d)], .0045, spark, 'spark', 1)
    for loc, e in (((-.05, -.35, -1.2), 40 + 120 * TEMP), ((lip.x, -.35, lip.z - .1), 20 + 60 * TEMP), ((.42, -.4, -1.3), 25 + 70 * TEMP * LOAD)):
        L = b.data.lights.new('heat', 'POINT'); L.energy = e; L.shadow_soft_size = .35; L.color = (1, .42 + .4 * TEMP, .12 + .5 * TEMP)
        o = b.data.objects.new('heat', L); o.visible_glossy = False; sc.collection.objects.link(o); o.location = loc

# ---------------------------------------------------------------- Tourbillon
def gear_disc(r, teeth, m, th=.04, spokes=5, hub=.1):
    """A thin watch wheel: fine teeth, a rim, curved spokes cut out."""
    import bmesh as bm_
    pts = []
    for j in range(teeth):
        for f, h in ((-.5, -.022), (-.3, -.022), (-.14, .02), (.14, .02), (.3, -.022)):
            a = T * (j + f) / teeth; pts.append(((r + h) * cos(a), (r + h) * sin(a)))
    bm = bm_.new(); vs = [bm.verts.new((x, y, 0)) for x, y in pts]; face = bm.faces.new(vs)
    ext = bm_.ops.extrude_face_region(bm, geom=[face]); top = [v for v in ext['geom'] if isinstance(v, bm_.types.BMVert)]
    bm_.ops.translate(bm, verts=top, vec=(0, 0, th)); bm_.ops.recalc_face_normals(bm, faces=bm.faces)
    me = b.data.meshes.new('wheel'); bm.to_mesh(me); bm.free()
    o = b.data.objects.new('wheel', me); sc.collection.objects.link(o); me.materials.append(m)
    for k in range(spokes):   # windows between the spokes
        a = k * T / spokes
        b.ops.mesh.primitive_cylinder_add(vertices=48, radius=r * .3, depth=1, location=(r * .55 * cos(a), r * .55 * sin(a), 0))
        cut = b.context.object; cut.hide_render = True; cut.hide_viewport = True; cut.parent = o
        bo = o.modifiers.new('window', 'BOOLEAN'); bo.object = cut; bo.operation = 'DIFFERENCE'; bo.solver = 'EXACT'
    md = o.modifiers.new('bevel', 'BEVEL'); md.width = .004; md.segments = 2
    b.ops.mesh.primitive_cylinder_add(vertices=48, radius=hub, depth=th * 1.6, location=(0, 0, th / 2)); h = finish(steel); h.parent = o
    return o
def perlage(name, base):
    """Rhodium plate with circular graining (perlage), the classic finish under a watch movement."""
    m = mat(name, base, .95, .3); nt = m.node_tree; p = P(m)
    co = nt.nodes.new('ShaderNodeTexCoord'); mp = nt.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (9, 9, 9)
    nt.links.new(co.outputs['Object'], mp.inputs['Vector'])
    vo = nt.nodes.new('ShaderNodeTexVoronoi'); vo.feature = 'F1'; vo.inputs['Randomness'].default_value = .25; nt.links.new(mp.outputs['Vector'], vo.inputs['Vector'])
    w = nt.nodes.new('ShaderNodeMath'); w.operation = 'MULTIPLY'; w.inputs[1].default_value = 40; nt.links.new(vo.outputs['Distance'], w.inputs[0])
    sn = nt.nodes.new('ShaderNodeMath'); sn.operation = 'SINE'; nt.links.new(w.outputs['Value'], sn.inputs[0])
    bp = nt.nodes.new('ShaderNodeBump'); bp.inputs['Strength'].default_value = .25; bp.inputs['Distance'].default_value = .002
    nt.links.new(sn.outputs['Value'], bp.inputs['Height']); nt.links.new(bp.outputs['Normal'], p.inputs['Normal'])
    rr = nt.nodes.new('ShaderNodeMapRange'); rr.inputs['To Min'].default_value = .18; rr.inputs['To Max'].default_value = .36; nt.links.new(sn.outputs['Value'], rr.inputs['Value'])
    nt.links.new(rr.outputs['Result'], p.inputs['Roughness']); return m
def geneva(name, base):
    """Polished bridges with Geneva stripes (Côtes de Genève)."""
    m = mat(name, base, 1, .14); nt = m.node_tree; p = P(m)
    co = nt.nodes.new('ShaderNodeTexCoord'); wv = nt.nodes.new('ShaderNodeTexWave'); wv.wave_type = 'BANDS'; wv.bands_direction = 'X'
    wv.inputs['Scale'].default_value = 3.2; wv.wave_profile = 'SAW'; nt.links.new(co.outputs['Object'], wv.inputs['Vector'])
    bp = nt.nodes.new('ShaderNodeBump'); bp.inputs['Strength'].default_value = .35; bp.inputs['Distance'].default_value = .003
    nt.links.new(wv.outputs['Fac'], bp.inputs['Height']); nt.links.new(bp.outputs['Normal'], p.inputs['Normal'])
    rr = nt.nodes.new('ShaderNodeMapRange'); rr.inputs['To Min'].default_value = .16; rr.inputs['To Max'].default_value = .3; nt.links.new(wv.outputs['Fac'], rr.inputs['Value'])
    nt.links.new(rr.outputs['Result'], p.inputs['Roughness']); return m
def tourbillon():
    camera(4.35, 2.4, 3.6, -.05)
    dial = b.data.objects.new('watch', None); sc.collection.objects.link(dial); dial.location = (0, 0, .15); dial.rotation_euler = (radians(62), 0, radians(-8))
    made = []
    def keep(o, z=None): made.append(o); return o
    plate = perlage('Ruthenium plate', (.1, .11, .125)); bridge = geneva('Bridge steel', (.3, .31, .33))
    yellow = mat('Gold', (1, .74, .32), 1, .12); rosegold = mat('Rose gold case', (.92, .58, .44), 1, .1)
    ruby = mat('Ruby', (.75, .02, .05), 0, .03); P(ruby).inputs['Transmission Weight'].default_value = .7; P(ruby).inputs['IOR'].default_value = 1.76
    blued = mat('Blued steel', (.02, .06, .32), .95, .16)
    sapphire = mat('Sapphire', (1, 1, 1), 0, 0); P(sapphire).inputs['Transmission Weight'].default_value = 1; P(sapphire).inputs['IOR'].default_value = 1.12; P(sapphire).inputs['Specular IOR Level'].default_value = .25; shadow_clear(sapphire)   # anti-reflective coating
    # case: polished rose-gold band, sapphire crystal on top, movement inside
    keep(lathe([(1.36, -.18), (1.62, -.18), (1.7, -.08), (1.7, .1), (1.62, .2), (1.5, .24), (1.44, .2), (1.38, .1)], rosegold, 192))
    keep(cyl((0, 0, -.06), 1.4, .12, plate, n=192, bev=.004))
    keep(cyl((0, 0, .27), 1.47, .025, sapphire, n=192, bev=.006))
    # going train: thin gold wheels with fine teeth; each turns at its own rate with the load
    turn = PH * T * (1 + LOAD)
    for x, y, r, t, sp, k in ((.5, .48, .5, 90, 6, 1), (-.32, .74, .32, 64, 5, -1.6), (-.78, .2, .38, 72, 5, 1.3), (.82, -.28, .26, 52, 4, -2.1)):
        g = gear_disc(r, t, yellow, .035, sp, .07); g.location = (x, y, .02); g.rotation_euler.z = turn * k; keep(g)
        keep(cyl((x, y, .095), .045, .02, ruby, n=48, bev=.004))
    # one long curved bridge over the train, Geneva stripes, blued screws at both ends
    import bmesh as bm_
    def arc_band(R, w, a0, a1, th, z, m):
        bm = bm_.new(); n = 64; inner, outer = [], []
        for k in range(n + 1):
            a = a0 + (a1 - a0) * k / n
            inner.append(bm.verts.new(((R - w / 2) * cos(a), (R - w / 2) * sin(a), z))); outer.append(bm.verts.new(((R + w / 2) * cos(a), (R + w / 2) * sin(a), z)))
        for k in range(n): bm.faces.new((inner[k], inner[k + 1], outer[k + 1], outer[k]))
        ext = bm_.ops.extrude_face_region(bm, geom=list(bm.faces)); top = [v for v in ext['geom'] if isinstance(v, bm_.types.BMVert)]
        bm_.ops.translate(bm, verts=top, vec=(0, 0, th)); bm_.ops.recalc_face_normals(bm, faces=bm.faces)
        me = b.data.meshes.new('bridge'); bm.to_mesh(me); bm.free(); o = b.data.objects.new('bridge', me); sc.collection.objects.link(o); me.materials.append(m)
        md = o.modifiers.new('bevel', 'BEVEL'); md.width = .012; md.segments = 3; o.modifiers.new('wn', 'WEIGHTED_NORMAL')
        for p_ in me.polygons: p_.use_smooth = True
        return o
    keep(arc_band(1.02, .2, radians(195), radians(-15), .035, .08, bridge))
    for a in (radians(195), radians(-15)):
        x, y = 1.02 * cos(a), 1.02 * sin(a); keep(cyl((x, y, .12), .045, .016, blued, n=32, bev=.003)); keep(box((x, y, .129), (.064, .011, .005), mat('Slot', (.01, .01, .02), .5, .4), 0))
    # tourbillon at six o'clock: cage with three arms, balance wheel, blued hairspring, all turning
    cx, cy = .05, -.72; ang = PH * T * (1 + 2 * LOAD)
    keep(torus((cx, cy, .05), .5, .022, bridge))
    for k in range(3):
        a = ang + k * T / 3
        keep(curve([(cx + .5 * cos(a), cy + .5 * sin(a), .05), (cx + .3 * cos(a + .35), cy + .3 * sin(a + .35), .16), (cx + .08 * cos(a + .6), cy + .08 * sin(a + .6), .2)], .016, bridge, 'cage', 4))
        keep(cyl((cx + .5 * cos(a), cy + .5 * sin(a), .07), .03, .02, blued, n=24, bev=.003))
    bal = sin(PH * T * 6) * 1.7
    keep(torus((cx, cy, .1), .3, .018, yellow))
    for k in range(4):
        a = bal + k * T / 4; keep(curve([(cx, cy, .1), (cx + .29 * cos(a), cy + .29 * sin(a), .1)], .008, yellow, 'arm', 2))
        keep(ball((cx + .3 * cos(a + .78), cy + .3 * sin(a + .78), .1), .022, yellow))
    sp = []
    for k in range(400):
        a = k / 400 * 11 * T; r = .03 + .2 * k / 400; sp.append((cx + r * cos(a + bal * .25), cy + r * sin(a + bal * .25), .125))
    keep(curve(sp, .0032, blued, 'hairspring', 2))
    keep(cyl((cx, cy, .22), .05, .025, ruby, n=48, bev=.004))
    # sapphire sub-dial: the red hand shows the temperature
    sx, sy = -.8, -.58
    keep(cyl((sx, sy, .06), .33, .018, mat('Sapphire dial', (.015, .06, .32), .3, .1), n=128, bev=.004))
    keep(torus((sx, sy, .07), .33, .012, yellow))
    for k in range(11):
        a = radians(225 - 27 * k); o = box((sx + .27 * cos(a), sy + .27 * sin(a), .075), (.05, .011, .008), steel, 0); o.rotation_euler.z = a; keep(o)
    ha = radians(225 - 270 * TEMP)
    keep(curve([(sx - .05 * cos(ha), sy - .05 * sin(ha), .085), (sx + .25 * cos(ha), sy + .25 * sin(ha), .085)], .009, mat('Red hand', (.85, .07, .04), .4, .22), 'hand', 2))
    keep(cyl((sx, sy, .09), .03, .015, yellow, n=32))
    # blued hour and minute hands over the movement
    for ang_, ln, wd in ((radians(150), .78, .035), (radians(40), 1.1, .026)):
        o = box((.0 + ln / 2 * cos(ang_), .0 + ln / 2 * sin(ang_), .2), (ln, wd, .012), blued, .004); o.rotation_euler.z = ang_; keep(o)
    keep(cyl((0, 0, .21), .06, .03, blued, n=48, bev=.005))
    # crown
    keep(cyl((1.78, 0, 0), .13, .2, rosegold, axis='x', n=48, bev=.01))
    for o in made:
        mw = o.matrix_world.copy(); o.parent = dial; o.matrix_parent_inverse.identity(); o.matrix_basis = mw
    # display stand
    box((0, .5, -1.75), (2.3, 1.2, .2), green, .06); box((0, .5, -1.86), (2.25, 1.15, .06), iron)
    o = box((0, .78, -.9), (.5, .14, 1.7), black, .04); o.rotation_euler.x = radians(-28)

{'tesla': tesla, 'crucible': crucible, 'tourbillon': tourbillon}[MODEL]()
sc.render.filepath = OUT; b.ops.render.render(write_still=True); print('done', OUT)

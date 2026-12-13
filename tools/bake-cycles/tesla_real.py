# Tesla Coil, "realistic" version: one large coil across the hero card, a real lens, a dark lacquered
# floor that shows its shadow and reflection, worn metals, depth of field. Arcs to the left follow the CPU,
# arcs to the right follow the GPU (count and reach = load, colour = temperature).
#   python3 tesla_real.py <out.png> [samples] [width] [cpu load] [cpu temp] [gpu load] [gpu temp] [phase]
import bpy as b, sys, os, random
from math import *
from mathutils import Vector as V
from pathlib import Path
A = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]
OUT = A[0]; SPP = int(A[1]) if len(A) > 1 else 128; WID = int(A[2]) if len(A) > 2 else 712
CL, CT, GL, GT = (float(A[i]) if len(A) > i else .3 for i in (3, 4, 5, 6)); PH = float(A[7]) if len(A) > 7 else 0
T = tau

b.ops.wm.read_factory_settings(use_empty=True)
sc = b.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True
sc.cycles.max_bounces = 10; sc.cycles.caustics_reflective = False; sc.cycles.caustics_refractive = False; sc.cycles.sample_clamp_indirect = 8
sc.render.resolution_x = WID; sc.render.resolution_y = round(WID * 388 / 712)
sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'; sc.view_settings.exposure = .2
if os.environ.get('DEVICE', 'AUTO') != 'CPU':
    pr = b.context.preferences.addons['cycles'].preferences
    for kind in ('OPTIX', 'CUDA', 'HIP', 'ONEAPI', 'METAL'):
        try:
            pr.compute_device_type = kind; pr.refresh_devices()
            g = [d for d in pr.devices if d.type == kind]; g = [d for d in g if not any(w in d.name for w in ('(TM) Graphics', 'Intel', 'Vega'))] or g
            if g:
                for d in pr.devices: d.use = d in g
                sc.cycles.device = 'GPU'; print('device', kind, [d.name for d in g]); break
        except Exception: pass
world = b.data.worlds.new('Studio'); sc.world = world; world.use_nodes = True; nt = world.node_tree
env = nt.nodes.new('ShaderNodeTexEnvironment'); env.image = b.data.images.load(str(Path(__file__).parent / 'hdri' / 'studio.exr'))
bgn = nt.nodes['Background']; nt.links.new(env.outputs[0], bgn.inputs[0]); bgn.inputs[1].default_value = .35
lp = nt.nodes.new('ShaderNodeLightPath'); mix = nt.nodes.new('ShaderNodeMixShader'); dark = nt.nodes.new('ShaderNodeBackground')
dark.inputs[0].default_value = (.0035, .0037, .0042, 1); mx2 = nt.nodes.new('ShaderNodeMath'); mx2.operation = 'MAXIMUM'; nt.links.new(lp.outputs['Is Camera Ray'], mx2.inputs[0]); nt.links.new(lp.outputs['Is Glossy Ray'], mx2.inputs[1])
nt.links.new(mx2.outputs['Value'], mix.inputs[0])   # the studio lights only; camera and reflections see a dark room
nt.links.new(bgn.outputs[0], mix.inputs[1]); nt.links.new(dark.outputs[0], mix.inputs[2]); nt.links.new(mix.outputs[0], nt.nodes['World Output'].inputs[0])

def P(m): return m.node_tree.nodes['Principled BSDF']
def mat(name, col, metal=0, rough=.5):
    m = b.data.materials.new(name); m.use_nodes = True; p = P(m)
    p.inputs['Base Color'].default_value = (*col, 1); p.inputs['Metallic'].default_value = metal; p.inputs['Roughness'].default_value = rough; return m
def worn(m, lo, hi, scale=60, scratch=.25):
    """Fine roughness variation, smudges and hairline scratches - nothing real is perfectly clean."""
    nt = m.node_tree; p = P(m); co = nt.nodes.new('ShaderNodeTexCoord')
    n = nt.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = 6; n.inputs['Detail'].default_value = 8; nt.links.new(co.outputs['Object'], n.inputs['Vector'])
    s = nt.nodes.new('ShaderNodeTexNoise'); s.inputs['Scale'].default_value = scale; s.inputs['Detail'].default_value = 2
    mp = nt.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (1, 40, 1); nt.links.new(co.outputs['Object'], mp.inputs['Vector']); nt.links.new(mp.outputs['Vector'], s.inputs['Vector'])
    sc_ = nt.nodes.new('ShaderNodeMapRange'); sc_.inputs['From Min'].default_value = .62; sc_.inputs['From Max'].default_value = .7; nt.links.new(s.outputs['Fac'], sc_.inputs['Value'])
    r = nt.nodes.new('ShaderNodeMapRange'); r.inputs['To Min'].default_value = lo; r.inputs['To Max'].default_value = hi; nt.links.new(n.outputs['Fac'], r.inputs['Value'])
    add = nt.nodes.new('ShaderNodeMath'); add.operation = 'MULTIPLY_ADD'; nt.links.new(sc_.outputs['Result'], add.inputs[0]); add.inputs[1].default_value = scratch; nt.links.new(r.outputs['Result'], add.inputs[2])
    nt.links.new(add.outputs['Value'], p.inputs['Roughness'])
    bp = nt.nodes.new('ShaderNodeBump'); bp.inputs['Strength'].default_value = .08; nt.links.new(sc_.outputs['Result'], bp.inputs['Height']); nt.links.new(bp.outputs['Normal'], p.inputs['Normal'])
    return m
def emit(name, col, strength):
    m = b.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    o = nt.nodes.new('ShaderNodeOutputMaterial'); e = nt.nodes.new('ShaderNodeEmission'); e.inputs['Color'].default_value = (*col, 1); e.inputs['Strength'].default_value = strength
    nt.links.new(e.outputs[0], o.inputs['Surface']); return m

copper = worn(mat('Copper', (.75, .26, .1), 1, .22), .16, .3)
alu = worn(mat('Spun aluminium', (.83, .84, .86), 1, .14), .1, .24, 90, .2); P(alu).inputs['Anisotropic'].default_value = .6
brass = worn(mat('Brass', (.86, .58, .22), 1, .2), .16, .32)
lacquer = mat('Black lacquer floor', (.004, .004, .005), 0, .12); P(lacquer).inputs['Coat Weight'].default_value = 1; P(lacquer).inputs['Coat Roughness'].default_value = .06
# the floor fades into the dark room: no visible horizon, only the pool of light round the coil
nt = lacquer.node_tree; co = nt.nodes.new('ShaderNodeTexCoord'); dv = nt.nodes.new('ShaderNodeVectorMath'); dv.operation = 'LENGTH'; nt.links.new(co.outputs['Object'], dv.inputs[0])
fo = nt.nodes.new('ShaderNodeMapRange'); fo.inputs['From Min'].default_value = 2.5; fo.inputs['From Max'].default_value = 7; fo.inputs['To Min'].default_value = 1; fo.inputs['To Max'].default_value = 0
fo.interpolation_type = 'SMOOTHERSTEP'; nt.links.new(dv.outputs['Value'], fo.inputs['Value'])
mxs = nt.nodes.new('ShaderNodeMixShader'); hold = nt.nodes.new('ShaderNodeBsdfDiffuse'); hold.inputs['Color'].default_value = (0, 0, 0, 1)
out_ = next(n for n in nt.nodes if n.bl_idname == 'ShaderNodeOutputMaterial'); pb = P(lacquer)
nt.links.new(fo.outputs['Result'], mxs.inputs[0]); nt.links.new(hold.outputs[0], mxs.inputs[1]); nt.links.new(pb.outputs[0], mxs.inputs[2]); nt.links.new(mxs.outputs[0], out_.inputs['Surface'])
walnut = mat('Walnut', (.09, .04, .02), 0, .38); nt = walnut.node_tree; p = P(walnut)
co = nt.nodes.new('ShaderNodeTexCoord'); wv = nt.nodes.new('ShaderNodeTexWave'); wv.inputs['Scale'].default_value = 5; wv.inputs['Distortion'].default_value = 9; wv.inputs['Detail'].default_value = 6
nt.links.new(co.outputs['Object'], wv.inputs['Vector']); rp = nt.nodes.new('ShaderNodeValToRGB'); rp.color_ramp.elements[0].color = (.05, .02, .01, 1); rp.color_ramp.elements[1].color = (.16, .075, .035, 1)
nt.links.new(wv.outputs['Fac'], rp.inputs[0]); nt.links.new(rp.outputs[0], p.inputs['Base Color']); P(walnut).inputs['Coat Weight'].default_value = .6
bakelite = mat('Bakelite former', (.06, .025, .01), 0, .3)
porcelain = mat('Porcelain', (.9, .88, .84), 0, .15)
iron = worn(mat('Blackened steel', (.04, .042, .045), .9, .35), .28, .45)

def obj(o, m, smooth=True, bev=0):
    o.data.materials.append(m)
    if smooth:
        for p_ in o.data.polygons: p_.use_smooth = True
    if bev:
        md = o.modifiers.new('bev', 'BEVEL'); md.width = bev; md.segments = 3; md.harden_normals = True; o.modifiers.new('wn', 'WEIGHTED_NORMAL')
    return o
def cyl(pos, r, d, m, n=128, bev=.01, rot=(0, 0, 0)):
    b.ops.mesh.primitive_cylinder_add(vertices=n, radius=r, depth=d, location=pos, rotation=rot); o = b.context.object
    obj(o, m, False, bev)
    for p_ in o.data.polygons: p_.use_smooth = len(p_.vertices) == 4
    return o
def torus(pos, R, r, m):
    b.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=160, minor_segments=32, location=pos); return obj(b.context.object, m)
def curve(points, r, m, res=3):
    cd = b.data.curves.new('c', 'CURVE'); cd.dimensions = '3D'; cd.bevel_depth = r; cd.bevel_resolution = res; cd.use_fill_caps = True
    sp = cd.splines.new('POLY'); sp.points.add(len(points) - 1)
    for p_, c in zip(sp.points, points): p_.co = (*c, 1)
    o = b.data.objects.new('c', cd); sc.collection.objects.link(o); cd.materials.append(m); return o

# ---- the card's floor: dark lacquer, catches shadow and reflection
b.ops.mesh.primitive_plane_add(size=40, location=(0, 0, -2.06)); obj(b.context.object, lacquer, False)
# ---- walnut base with brass trim
cyl((0, 0, -1.9), 1.35, .3, walnut, bev=.04); cyl((0, 0, -1.73), 1.3, .04, brass, bev=.01)
cyl((0, 0, -1.68), 1.05, .08, iron, bev=.015)
for a in range(4):
    cyl((1.12 * cos(a * T / 4 + .78), 1.12 * sin(a * T / 4 + .78), -1.7), .05, .04, brass, 24, .005)
# primary spiral on porcelain posts
sp = [((.5 + .14 * (k / 500 * 3.2)) * cos(k / 500 * 3.2 * T), (.5 + .14 * (k / 500 * 3.2)) * sin(k / 500 * 3.2 * T), -1.52) for k in range(500)]
curve(sp, .03, copper, 6)
for a in range(8): cyl((.8 * cos(a * T / 8), .8 * sin(a * T / 8), -1.58), .035, .16, porcelain, 32, .006)
# secondary: 180 turns of fine copper on a bakelite former
cyl((0, 0, -.33), .25, 2.35, bakelite, 128, .004)
turns = 180; sp = [(.258 * cos(k / 48 * T), .258 * sin(k / 48 * T), -1.44 + 2.16 * k / (turns * 48)) for k in range(turns * 48)]
curve(sp, .0058, copper, 2)
cyl((0, 0, .84), .28, .05, brass, bev=.008); cyl((0, 0, -1.48), .3, .06, brass, bev=.008)
cyl((0, 0, .95), .085, .22, alu, 48, .006)
torus((0, 0, 1.12), .56, .2, alu); cyl((0, 0, 1.12), .54, .07, alu, bev=.02)

# ---- lightning, left = CPU, right = GPU
def bolt(a, c, rough, depth, r2):
    pts = [V(a), V(c)]
    for _ in range(depth):
        new = [pts[0]]
        for p0, p1 in zip(pts, pts[1:]):
            m_ = (p0 + p1) / 2; L_ = (p1 - p0).length; m_ += V((r2.uniform(-1, 1), r2.uniform(-1, 1), r2.uniform(-1, 1))) * L_ * rough; new += [m_, p1]
        pts = new
    return pts
def arcs(side, load, temp, seed):
    hue = V((.62, .22, 1.0)).lerp(V((.25, .55, 1.0)), temp)   # violet when cool, electric blue when hot
    core = emit('core', tuple(V((1, 1, 1)).lerp(hue, .35)), 5 + 5 * temp); halo = emit('halo', tuple(hue), 2.2 + 2 * temp)
    glow = emit('glow', tuple(hue), .55 + .5 * temp)       # a soft, see-through sheath of light round each channel
    gt = glow.node_tree; tr = gt.nodes.new('ShaderNodeBsdfTransparent'); mx = gt.nodes.new('ShaderNodeMixShader'); mx.inputs[0].default_value = .12
    eo = gt.nodes['Emission']; oo = gt.nodes['Material Output']; gt.links.new(tr.outputs[0], mx.inputs[1]); gt.links.new(eo.outputs[0], mx.inputs[2]); gt.links.new(mx.outputs[0], oo.inputs['Surface'])
    glow.blend_method = 'BLEND' if hasattr(glow, 'blend_method') else None
    r2 = random.Random(seed); n = int(2 + 7 * load)
    for i in range(n):
        a0 = (pi if side < 0 else 0) + r2.uniform(-1.1, 1.1)          # left half or right half of the toroid
        start = V((.75 * cos(a0), .75 * sin(a0), 1.12 + r2.uniform(-.06, .06)))
        reach = .4 + 1.45 * load * r2.uniform(.55, 1)
        end = start + V((cos(a0), sin(a0) * .8, r2.uniform(-.45, .22))).normalized() * reach
        main = bolt(start, end, .22, 6, r2)
        curve([tuple(p) for p in main], .0075, core, 2); curve([tuple(p) for p in main], .016, halo, 2); curve([tuple(p) for p in main], .045, glow, 3)
        for k in r2.sample(range(8, len(main) - 8), 3):
            bp = main[k]; be = bp + (end - start).normalized() * reach * .3 + V((r2.uniform(-.25, .25), r2.uniform(-.25, .25), r2.uniform(-.2, .2)))
            sub = [tuple(p) for p in bolt(bp, be, .25, 4, r2)]; curve(sub, .0045, core, 1); curve(sub, .02, glow, 2)
        L = b.data.lights.new('g', 'POINT'); L.energy = 6 + 14 * load; L.color = tuple(hue); L.shadow_soft_size = .25
        o = b.data.objects.new('g', L); o.visible_glossy = False; sc.collection.objects.link(o); o.location = main[len(main) // 2]
    L = b.data.lights.new('corona', 'POINT'); L.energy = 10 + 30 * load; L.color = tuple(hue); L.shadow_soft_size = .6
    o = b.data.objects.new('corona', L); o.visible_glossy = False; sc.collection.objects.link(o); o.location = (side * .55, -.5, 1.15)
arcs(-1, CL, CT, int(PH * 997) + 5); arcs(1, GL, GT, int(PH * 997) + 77)

# ---- light: a large soft key, two cool rims, a warm kicker on the copper
for pos, e, col, sz in [((-5, -6, 6), 900, (1, .93, .85), 5), ((5, 4, 3), 500, (.7, .85, 1), 3), ((-5, 4, 2.5), 380, (.75, .85, 1), 3), ((4, -5, -.5), 160, (1, .8, .6), 2)]:
    L = b.data.lights.new('s', 'AREA'); L.energy = e; L.color = col; L.size = sz
    o = b.data.objects.new('s', L); sc.collection.objects.link(o); o.location = pos; o.rotation_euler = (-V(pos) + V((0, 0, -.3))).to_track_quat('-Z', 'Y').to_euler()
# ---- a real lens: 85 mm, slightly from above, shallow depth of field on the floor
cd = b.data.cameras.new('cam'); cd.lens = 78; cd.dof.use_dof = True; cd.dof.aperture_fstop = 4.0
cam = b.data.objects.new('cam', cd); sc.collection.objects.link(cam); sc.camera = cam
cam.location = (2.0, -17.5, 2.6); target = V((0, 0, -.18)); cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler()
cd.dof.focus_distance = (target - cam.location).length
sc.render.filepath = OUT; b.ops.render.render(write_still=True); print('done', OUT)

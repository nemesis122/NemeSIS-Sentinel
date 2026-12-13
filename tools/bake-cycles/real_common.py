# Shared studio for the "realistic" hero scenes (tesla_real.py is the first of them): Cycles set-up with GPU
# selection, a dark room that only lights the scene, worn-metal materials, a black lacquer floor that fades
# into the dark and shows shadows and reflections, soft studio lights and a real lens with depth of field.
import bpy as b, sys, os, random
from math import *
from mathutils import Vector as V
from pathlib import Path
import bmesh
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


def lathe(profile, m, n=128, pos=(0, 0, 0)):
    """A turned part from a (radius, height) profile."""
    vs, fs = [], []
    for j in range(n):
        a = T * j / n
        for r, z in profile: vs.append((r * cos(a), r * sin(a), z))
    k = len(profile)
    for j in range(n):
        for i in range(k - 1):
            a0 = j * k + i; a1 = ((j + 1) % n) * k + i; fs.append((a0, a1, a1 + 1, a0 + 1))
    me = b.data.meshes.new('lathe'); me.from_pydata(vs, [], fs); me.update()
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    for p_ in me.polygons: p_.use_smooth = True
    o = b.data.objects.new('lathe', me); sc.collection.objects.link(o); me.materials.append(m); o.location = pos; return o
def box(pos, dim, m, bev=.03):
    b.ops.mesh.primitive_cube_add(size=1, location=pos); o = b.context.object; o.scale = dim
    b.ops.object.transform_apply(location=False, rotation=False, scale=True); return obj(o, m, False, bev)
def blackbody_emit(name, kelvin, strength, crust=0):
    """Glowing metal. crust > 0 lays dark, cooling skin over part of the surface."""
    m = b.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    o = nt.nodes.new('ShaderNodeOutputMaterial'); e = nt.nodes.new('ShaderNodeEmission'); bb = nt.nodes.new('ShaderNodeBlackbody'); bb.inputs[0].default_value = kelvin
    nt.links.new(bb.outputs[0], e.inputs['Color']); e.inputs['Strength'].default_value = strength
    if crust > 0:
        co = nt.nodes.new('ShaderNodeTexCoord'); vo = nt.nodes.new('ShaderNodeTexVoronoi'); vo.inputs['Scale'].default_value = 9; vo.feature = 'DISTANCE_TO_EDGE'
        nt.links.new(co.outputs['Object'], vo.inputs['Vector'])
        r = nt.nodes.new('ShaderNodeMapRange'); r.inputs['From Min'].default_value = .0; r.inputs['From Max'].default_value = .05 + .25 * crust
        r.inputs['To Min'].default_value = 1; r.inputs['To Max'].default_value = 1 - crust; nt.links.new(vo.outputs['Distance'], r.inputs['Value'])
        mu = nt.nodes.new('ShaderNodeMath'); mu.operation = 'MULTIPLY'; mu.inputs[1].default_value = strength; nt.links.new(r.outputs['Result'], mu.inputs[0]); nt.links.new(mu.outputs['Value'], e.inputs['Strength'])
    nt.links.new(e.outputs[0], o.inputs['Surface']); return m
def point(loc, energy, col, soft=.3):
    L = b.data.lights.new('p', 'POINT'); L.energy = energy; L.color = col; L.shadow_soft_size = soft
    o = b.data.objects.new('p', L); o.visible_glossy = False; sc.collection.objects.link(o); o.location = loc; return o

lacquer = mat('Black lacquer floor', (.004, .004, .005), 0, .12); P(lacquer).inputs['Coat Weight'].default_value = 1; P(lacquer).inputs['Coat Roughness'].default_value = .06
# the floor fades into the dark room: no visible horizon, only the pool of light round the coil
nt = lacquer.node_tree; co = nt.nodes.new('ShaderNodeTexCoord'); dv = nt.nodes.new('ShaderNodeVectorMath'); dv.operation = 'LENGTH'; nt.links.new(co.outputs['Object'], dv.inputs[0])
fo = nt.nodes.new('ShaderNodeMapRange'); fo.inputs['From Min'].default_value = 2.5; fo.inputs['From Max'].default_value = 7; fo.inputs['To Min'].default_value = 1; fo.inputs['To Max'].default_value = 0
fo.interpolation_type = 'SMOOTHERSTEP'; nt.links.new(dv.outputs['Value'], fo.inputs['Value'])
mxs = nt.nodes.new('ShaderNodeMixShader'); hold = nt.nodes.new('ShaderNodeBsdfDiffuse'); hold.inputs['Color'].default_value = (0, 0, 0, 1)
out_ = next(n for n in nt.nodes if n.bl_idname == 'ShaderNodeOutputMaterial'); pb = P(lacquer)
nt.links.new(fo.outputs['Result'], mxs.inputs[0]); nt.links.new(hold.outputs[0], mxs.inputs[1]); nt.links.new(pb.outputs[0], mxs.inputs[2]); nt.links.new(mxs.outputs[0], out_.inputs['Surface'])
b.ops.mesh.primitive_plane_add(size=40, location=(0, 0, -2.06)); obj(b.context.object, lacquer, False)

LIGHTS = [((-5, -6, 6), 900, (1, .93, .85), 5), ((5, 4, 3), 500, (.7, .85, 1), 3), ((-5, 4, 2.5), 380, (.75, .85, 1), 3), ((4, -5, -.5), 160, (1, .8, .6), 2)]
def studio(lens_mm=78, cam_pos=(2.0, -17.5, 2.6), target=(0, 0, -.18), fstop=4.0, key=1.0, lights=LIGHTS):
    # ---- light: a large soft key, two cool rims, a warm kicker on the copper
    for pos, e, col, sz in lights:
        L = b.data.lights.new('s', 'AREA'); L.energy = e * key; L.color = col; L.size = sz
        o = b.data.objects.new('s', L); sc.collection.objects.link(o); o.location = pos; o.rotation_euler = (-V(pos) + V((0, 0, -.3))).to_track_quat('-Z', 'Y').to_euler()
    # ---- a real lens: 85 mm, slightly from above, shallow depth of field on the floor
    cd = b.data.cameras.new('cam'); cd.lens = lens_mm; cd.dof.use_dof = True; cd.dof.aperture_fstop = fstop
    cam = b.data.objects.new('cam', cd); sc.collection.objects.link(cam); sc.camera = cam
    cam.location = cam_pos; target = V(target); cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler()
    cd.dof.focus_distance = (target - cam.location).length

def render():
    sc.render.filepath = OUT; b.ops.render.render(write_still=True); print('done', OUT)

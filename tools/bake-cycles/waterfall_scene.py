# "Waterfall" as a real 3D scene for the NemeSIS Mechanics frame player: granite cliffs, a glowing fall
# over a stone ledge into a clear pool, foam, spray and pines. One wide picture across the hero card.
#   python3 waterfall_scene.py <out.png> [samples] [width] [load 0..1] [phase 0..1] [variant one|twin]
import bpy as b, bmesh, sys, os, random
from math import *
from mathutils import Vector as V, noise
A = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]
OUT = A[0]; SPP = int(A[1]) if len(A) > 1 else 64; WID = int(A[2]) if len(A) > 2 else 672
LOAD = float(A[3]) if len(A) > 3 else .5; PH = float(A[4]) if len(A) > 4 else 0; VAR = A[5] if len(A) > 5 else 'one'
HERE = os.path.dirname(os.path.abspath(__file__))
rng = random.Random(7)

b.ops.wm.read_factory_settings(use_empty=True)
sc = b.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True
sc.cycles.max_bounces = 8; sc.cycles.transparent_max_bounces = 16; sc.cycles.caustics_reflective = False; sc.cycles.caustics_refractive = False
sc.render.resolution_x = WID; sc.render.resolution_y = round(WID * 388 / 712)   # the hero card's scene box, 352 x 192; sc.render.film_transparent = False
sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'; sc.view_settings.exposure = .35
sc.cycles.seed = int(PH * 1000)
# the PC's graphics card when there is one (only the card, not the processor's small graphics)
if os.environ.get('DEVICE', 'AUTO') != 'CPU':
    pr = b.context.preferences.addons['cycles'].preferences
    for kind in ('OPTIX', 'CUDA', 'HIP', 'ONEAPI', 'METAL'):
        try:
            pr.compute_device_type = kind; pr.refresh_devices()
            gpus = [d for d in pr.devices if d.type == kind]
            big = [d for d in gpus if not any(w in d.name for w in ('(TM) Graphics', 'Intel', 'Vega'))] or gpus
            if big:
                for d in pr.devices: d.use = d in big
                sc.cycles.device = 'GPU'; print('device', kind, [d.name for d in big], flush=True); break
        except Exception: pass
W = b.data.worlds.new('Night'); sc.world = W; W.use_nodes = True; nt = W.node_tree
env = nt.nodes.new('ShaderNodeTexEnvironment'); env.image = b.data.images.load(os.path.join(HERE, 'hdri', 'studio.exr'))
bg = nt.nodes['Background']; nt.links.new(env.outputs[0], bg.inputs[0]); bg.inputs[1].default_value = .08
# what the camera sees behind everything: deep teal night, like the card of our Waterfall
lp = nt.nodes.new('ShaderNodeLightPath'); mix = nt.nodes.new('ShaderNodeMixShader'); sky = nt.nodes.new('ShaderNodeBackground')
sky.inputs[0].default_value = (.004, .02, .022, 1); sky.inputs[1].default_value = 1
nt.links.new(lp.outputs['Is Camera Ray'], mix.inputs[0]); nt.links.new(bg.outputs[0], mix.inputs[1]); nt.links.new(sky.outputs[0], mix.inputs[2])
nt.links.new(mix.outputs[0], nt.nodes['World Output'].inputs[0])

def P(m): return m.node_tree.nodes['Principled BSDF']
def mat(name, col, metal=0, rough=.6):
    m = b.data.materials.new(name); m.use_nodes = True; p = P(m)
    p.inputs['Base Color'].default_value = (*col, 1); p.inputs['Metallic'].default_value = metal; p.inputs['Roughness'].default_value = rough; return m

def rock_mat(name, a, c, moss=.0, wet=.35):
    m = mat(name, a, 0, .7); nt = m.node_tree; p = P(m)
    co = nt.nodes.new('ShaderNodeTexCoord')
    n = nt.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = 2.2; n.inputs['Detail'].default_value = 9; n.inputs['Roughness'].default_value = .62
    nt.links.new(co.outputs['Object'], n.inputs['Vector'])
    vo = nt.nodes.new('ShaderNodeTexVoronoi'); vo.inputs['Scale'].default_value = 5.5; nt.links.new(co.outputs['Object'], vo.inputs['Vector'])
    r = nt.nodes.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].color = (*a, 1); r.color_ramp.elements[1].color = (*c, 1)
    nt.links.new(n.outputs['Fac'], r.inputs[0]); col = r.outputs[0]
    if moss:
        # moss grows on the tops: normal pointing up, broken by noise
        g = nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(co.outputs['Normal'], g.inputs[0])
        mn = nt.nodes.new('ShaderNodeTexNoise'); mn.inputs['Scale'].default_value = 3.5; mn.inputs['Detail'].default_value = 6; nt.links.new(co.outputs['Object'], mn.inputs['Vector'])
        add = nt.nodes.new('ShaderNodeMath'); add.operation = 'ADD'; nt.links.new(g.outputs['Z'], add.inputs[0]); nt.links.new(mn.outputs['Fac'], add.inputs[1])
        mr = nt.nodes.new('ShaderNodeMapRange'); mr.inputs['From Min'].default_value = 1.25; mr.inputs['From Max'].default_value = 1.6 - moss * .15
        nt.links.new(add.outputs['Value'], mr.inputs['Value'])
        mx = nt.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; nt.links.new(mr.outputs['Result'], mx.inputs['Factor'])
        nt.links.new(col, mx.inputs['A']); mx.inputs['B'].default_value = (.016, .04, .014, 1); col = mx.outputs['Result']
    nt.links.new(col, p.inputs['Base Color'])
    # wet stone: shinier in the cracks and near the water
    rr = nt.nodes.new('ShaderNodeMapRange'); rr.inputs['To Min'].default_value = wet; rr.inputs['To Max'].default_value = .85
    nt.links.new(n.outputs['Fac'], rr.inputs['Value']); nt.links.new(rr.outputs['Result'], p.inputs['Roughness'])
    bump = nt.nodes.new('ShaderNodeBump'); bump.inputs['Strength'].default_value = .7; bump.inputs['Distance'].default_value = .08
    hb = nt.nodes.new('ShaderNodeMath'); hb.operation = 'ADD'; nt.links.new(n.outputs['Fac'], hb.inputs[0]); nt.links.new(vo.outputs['Distance'], hb.inputs[1])
    nt.links.new(hb.outputs['Value'], bump.inputs['Height']); nt.links.new(bump.outputs['Normal'], p.inputs['Normal'])
    return m

granite = rock_mat('Wet granite', (.02, .02, .021), (.17, .165, .155), moss=1)
dark = rock_mat('Back wall', (.008, .012, .014), (.06, .07, .072), moss=.6, wet=.25)
ledge_m = rock_mat('Ledge', (.012, .015, .017), (.09, .1, .1), moss=0, wet=.1)

def boulder(loc, size, m, seed, squash=(1, 1, 1)):
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=4, radius=1)
    cuts = [(V((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1))).normalized(), rng.uniform(.62, .85)) for _ in range(6)]
    off = V((seed * 3.1, seed * 1.7, seed * .9))
    for v in bm.verts:
        d = v.co.normalized()
        n = noise.fractal(d * 1.4 + off, .55, 2.1, 4)
        f = 1 + .22 * n
        q = d * f
        for pl, cut in cuts:   # flat split faces like broken granite
            h = q.dot(pl)
            if h > cut: q = q - pl * (h - cut)
        v.co = V((q.x * squash[0], q.y * squash[1], q.z * squash[2]))
    me = b.data.meshes.new('rock'); bm.to_mesh(me); bm.free()
    o = b.data.objects.new('Boulder', me); sc.collection.objects.link(o)
    o.location = loc; o.scale = (size, size, size); o.rotation_euler = (rng.random() * 3, rng.random() * 3, rng.random() * 3)
    for p in me.polygons: p.use_smooth = True
    me.materials.append(m); return o

# ---- cliffs: piles of boulders left and right, a dark wall behind, a stone ledge in the middle
TW = VAR == 'twin'
for side in (-1, 1):
    for i in range(70):
        u = rng.random(); x = side * (1.35 + (u ** .8) * 4.6) + rng.uniform(-.2, .2)
        z = rng.uniform(-.3, 4.0 - abs(x) * .05); y = rng.uniform(.9, 2.4) + (z > 3.2) * .4
        s = rng.uniform(.45, .95) * (1.15 - .25 * (z / 5))
        boulder((x, y, z), s, granite, i + 100 * (side + 1), (1.15, .85, .8))
for i in range(28):
    x = rng.uniform(-6.5, 6.5); boulder((x, 3.6 + rng.uniform(0, .8), rng.uniform(-.2, 3.9)), rng.uniform(.9, 1.5), dark, 300 + i)
# ledge where the water leaves
for cx in ((-2.0, 2.0) if TW else (0,)):
    b.ops.mesh.primitive_cube_add(location=(cx, 1.95, 3.78)); L = b.context.object; L.scale = (1.35, .8, .1)
    bv = L.modifiers.new('b', 'BEVEL'); bv.width = .08; bv.segments = 3; L.data.materials.append(ledge_m)
    for i in range(6): boulder((cx + rng.uniform(-1.3, 1.3), 1.8, rng.uniform(3.9, 4.6)), rng.uniform(.45, .7), granite, 500 + i + int(cx))

# ---- the fall: a curved sheet, wider under load
def fall_material():
    m = b.data.materials.new('Falling water'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new('ShaderNodeOutputMaterial'); co = nt.nodes.new('ShaderNodeTexCoord')
    mp = nt.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (14, 1.2, 1); mp.inputs['Location'].default_value = (0, -PH * 2.4, 0)
    nt.links.new(co.outputs['UV'], mp.inputs['Vector'])
    n1 = nt.nodes.new('ShaderNodeTexNoise'); n1.inputs['Scale'].default_value = 1.6; n1.inputs['Detail'].default_value = 8; n1.inputs['Roughness'].default_value = .7
    nt.links.new(mp.outputs['Vector'], n1.inputs['Vector'])
    # the same streaks one whole loop earlier: blending the two over the loop makes frame 16 meet frame 0 seamlessly
    mp2 = nt.nodes.new('ShaderNodeMapping'); mp2.inputs['Scale'].default_value = (14, 1.2, 1); mp2.inputs['Location'].default_value = (0, -(PH - 1) * 2.4, 0)
    nt.links.new(co.outputs['UV'], mp2.inputs['Vector'])
    n2 = nt.nodes.new('ShaderNodeTexNoise'); n2.inputs['Scale'].default_value = 1.6; n2.inputs['Detail'].default_value = 8; n2.inputs['Roughness'].default_value = .7
    nt.links.new(mp2.outputs['Vector'], n2.inputs['Vector'])
    n = nt.nodes.new('ShaderNodeMix'); n.data_type = 'FLOAT'; n.inputs['Factor'].default_value = PH
    nt.links.new(n1.outputs['Fac'], n.inputs['A']); nt.links.new(n2.outputs['Fac'], n.inputs['B'])
    sx = nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(co.outputs['UV'], sx.inputs[0])
    edge = nt.nodes.new('ShaderNodeMath'); edge.operation = 'PINGPONG'; edge.inputs[1].default_value = .5; nt.links.new(sx.outputs['X'], edge.inputs[0])
    em = nt.nodes.new('ShaderNodeMapRange'); em.inputs['From Min'].default_value = .0; em.inputs['From Max'].default_value = .12
    nt.links.new(edge.outputs['Value'], em.inputs['Value'])
    st = nt.nodes.new('ShaderNodeMapRange'); st.inputs['From Min'].default_value = .38; st.inputs['From Max'].default_value = .75
    nt.links.new(n.outputs['Result'], st.inputs['Value'])
    dens = nt.nodes.new('ShaderNodeMath'); dens.operation = 'MULTIPLY'; nt.links.new(st.outputs['Result'], dens.inputs[0]); nt.links.new(em.outputs['Result'], dens.inputs[1])
    # bottom: water breaks up into white foam
    bot = nt.nodes.new('ShaderNodeMapRange'); bot.inputs['From Min'].default_value = .15; bot.inputs['From Max'].default_value = 0
    bot.inputs['To Min'].default_value = 0; bot.inputs['To Max'].default_value = .3; nt.links.new(sx.outputs['Y'], bot.inputs['Value'])
    dens2 = nt.nodes.new('ShaderNodeMath'); dens2.operation = 'ADD'; dens2.use_clamp = True; nt.links.new(dens.outputs['Value'], dens2.inputs[0]); nt.links.new(bot.outputs['Result'], dens2.inputs[1])
    glow = nt.nodes.new('ShaderNodeEmission'); glow.inputs['Color'].default_value = (.62, .96, 1, 1)
    gs = nt.nodes.new('ShaderNodeMath'); gs.operation = 'MULTIPLY'; gs.inputs[1].default_value = 2.1; nt.links.new(dens2.outputs['Value'], gs.inputs[0]); nt.links.new(gs.outputs['Value'], glow.inputs['Strength'])
    gl = nt.nodes.new('ShaderNodeBsdfPrincipled'); gl.inputs['Base Color'].default_value = (.85, .97, 1, 1); gl.inputs['Roughness'].default_value = .08; gl.inputs['Transmission Weight'].default_value = .7
    ad = nt.nodes.new('ShaderNodeAddShader'); nt.links.new(gl.outputs[0], ad.inputs[0]); nt.links.new(glow.outputs[0], ad.inputs[1])
    tr = nt.nodes.new('ShaderNodeBsdfTransparent'); mx = nt.nodes.new('ShaderNodeMixShader')
    al = nt.nodes.new('ShaderNodeMath'); al.operation = 'ADD'; al.use_clamp = True; nt.links.new(dens2.outputs['Value'], al.inputs[0]); al.inputs[1].default_value = .1
    al2 = nt.nodes.new('ShaderNodeMath'); al2.operation = 'MULTIPLY'; nt.links.new(al.outputs['Value'], al2.inputs[0]); nt.links.new(em.outputs['Result'], al2.inputs[1])
    nt.links.new(al2.outputs['Value'], mx.inputs[0]); nt.links.new(tr.outputs[0], mx.inputs[1]); nt.links.new(ad.outputs[0], mx.inputs[2])
    nt.links.new(mx.outputs[0], out.inputs['Surface']); return m
fm = fall_material()
def sheet(cx, width, layer=0):
    vs, fs, uv = [], [], []; NU, NV = 28, 40
    for j in range(NV + 1):
        t = j / NV
        y = 1.0 - .1 * layer + .7 * t ** 1.6; z = 3.9 - 4.0 * t ** 1.05
        w = width * (1 + .18 * t)
        for i in range(NU + 1):
            s = i / NU - .5
            vs.append((cx + s * w + .04 * sin(9 * t + 5 * s + PH * 6.28), y + .05 * sin(6 * s + 3 * t), z)); uv.append((i / NU, 1 - t))
    for j in range(NV):
        for i in range(NU):
            a = j * (NU + 1) + i; fs.append((a, a + 1, a + NU + 2, a + NU + 1))
    me = b.data.meshes.new('fall'); me.from_pydata(vs, [], fs); me.update()
    ul = me.uv_layers.new()
    for p in me.polygons:
        p.use_smooth = True
        for li in p.loop_indices: ul.data[li].uv = uv[me.loops[li].vertex_index]
    o = b.data.objects.new('Fall', me); sc.collection.objects.link(o); me.materials.append(fm); o.visible_shadow = False; return o
falls = [(-2.0, .5), (2.0, .5)] if TW else [(0, 1.0)]
for cx, share in falls:
    w = (1.7 + 1.1 * LOAD) * (1 if not TW else .62)
    sheet(cx, w); sheet(cx, w * .9, 1)
    # light behind the fall: the water glows like in our Waterfall
    Lb = b.data.lights.new('glow', 'AREA'); Lb.size = w; Lb.size_y = 3.6; Lb.shape = 'RECTANGLE'; Lb.energy = 260 + 180 * LOAD; Lb.color = (.62, .92, 1)
    o = b.data.objects.new('glow', Lb); sc.collection.objects.link(o); o.location = (cx, 2.2, 2.0); o.rotation_euler = (radians(90), 0, 0)
    Lb2 = b.data.lights.new('pool', 'POINT'); Lb2.energy = 150 + 110 * LOAD; Lb2.color = (.6, .95, 1); Lb2.shadow_soft_size = .6
    o = b.data.objects.new('pool', Lb2); o.visible_glossy = False; o.visible_transmission = False; sc.collection.objects.link(o); o.location = (cx, .8, .35)

# ---- pool: dark clear water with rings from the impact
wm = mat('Pool', (.01, .05, .055), 0, .04); nt = wm.node_tree; p = P(wm)
co = nt.nodes.new('ShaderNodeTexCoord'); wv = nt.nodes.new('ShaderNodeTexWave'); wv.wave_type = 'RINGS'; wv.inputs['Scale'].default_value = .9
wv.inputs['Distortion'].default_value = 1.2; wv.inputs['Phase Offset'].default_value = -PH * 6.283
mp = nt.nodes.new('ShaderNodeMapping'); mp.inputs['Location'].default_value = (0, -1.5, 0); mp.inputs['Scale'].default_value = (.55, 1.6, 1)
nt.links.new(co.outputs['Object'], mp.inputs['Vector']); nt.links.new(mp.outputs['Vector'], wv.inputs['Vector'])
bump = nt.nodes.new('ShaderNodeBump'); bump.inputs['Strength'].default_value = .35; bump.inputs['Distance'].default_value = .02
nt.links.new(wv.outputs['Fac'], bump.inputs['Height']); nt.links.new(bump.outputs['Normal'], p.inputs['Normal'])
p.inputs['Transmission Weight'].default_value = .0; p.inputs['IOR'].default_value = 1.333; p.inputs['Coat Weight'].default_value = .6
b.ops.mesh.primitive_plane_add(size=1, location=(0, -4, 0)); pool = b.context.object; pool.scale = (16, 11, 1); pool.data.materials.append(wm)
# foam where the water hits
foam = mat('Foam', (.8, .9, .93), 0, .5); P(foam).inputs['Emission Color'].default_value = (.7, .95, 1, 1); P(foam).inputs['Emission Strength'].default_value = .35
for cx, _ in falls:
    for i in range(int(26 + 20 * LOAD)):
        q = random.Random(2000 + i)   # each foam blob keeps its place at every load, more join under load
        r = q.uniform(.05, .17) * (1 + .5 * LOAD); x = cx + q.uniform(-.55, .55) * (1.7 + 1.1 * LOAD) * (1 if not TW else .62)
        bmesh_o = b.ops.mesh.primitive_uv_sphere_add(radius=r, location=(x, 1.65 + q.uniform(-.25, .2), .02 + .04 * sin(PH * 6.283 + i) ** 2))
        o = b.context.object; o.scale = (1.4, 1, .55); o.data.materials.append(foam)
        for pp in o.data.polygons: pp.use_smooth = True
# spray and mist: soft glowing puffs
mist = b.data.materials.new('Mist'); mist.use_nodes = True; nt = mist.node_tree; nt.nodes.clear()
out = nt.nodes.new('ShaderNodeOutputMaterial'); co = nt.nodes.new('ShaderNodeTexCoord'); dist = nt.nodes.new('ShaderNodeVectorMath'); dist.operation = 'DISTANCE'
dist.inputs[1].default_value = (.5, .5, 0); nt.links.new(co.outputs['UV'], dist.inputs[0])
fall_ = nt.nodes.new('ShaderNodeMapRange'); fall_.inputs['From Min'].default_value = .5; fall_.inputs['From Max'].default_value = 0; fall_.interpolation_type = 'SMOOTHERSTEP'
nt.links.new(dist.outputs['Value'], fall_.inputs['Value'])
k = nt.nodes.new('ShaderNodeMath'); k.operation = 'MULTIPLY'; k.inputs[1].default_value = .22 + .2 * LOAD; nt.links.new(fall_.outputs['Result'], k.inputs[0])
e = nt.nodes.new('ShaderNodeEmission'); e.inputs['Color'].default_value = (.7, .93, 1, 1); nt.links.new(k.outputs['Value'], e.inputs['Strength'])
tr = nt.nodes.new('ShaderNodeBsdfTransparent'); ad = nt.nodes.new('ShaderNodeAddShader'); nt.links.new(e.outputs[0], ad.inputs[0]); nt.links.new(tr.outputs[0], ad.inputs[1])
nt.links.new(ad.outputs[0], out.inputs['Surface'])
for cx, _ in falls:
    for i in range(int(18 + 12 * LOAD)):
        q = random.Random(3000 + i); u = (q.random() + PH) % 1   # spray rises and fades over the loop
        s = q.uniform(.5, 1.2) * (1 + .3 * LOAD) * (.7 + .6 * u) * max(.02, sin(pi * u))
        b.ops.mesh.primitive_plane_add(size=s, location=(cx + q.uniform(-1.1, 1.1) * (1 + .4 * LOAD), .9 + q.uniform(-.3, .3), .1 + 1.3 * u), rotation=(radians(90), 0, 0))
        o = b.context.object; o.data.materials.append(mist); o.visible_shadow = False
# ---- pines along the top
pine = mat('Spruce', (.012, .03, .018), 0, .8)
for i in range(0):
    x = rng.uniform(-6.5, 6.5)
    if not TW and abs(x) < 1.6: continue
    h = rng.uniform(1.0, 1.9); y = 3.4 + rng.uniform(0, 1); z0 = 4.5 + rng.uniform(-.2, .5)
    for k in range(5):
        b.ops.mesh.primitive_cone_add(vertices=10, radius1=h * (.3 - .05 * k), radius2=.01, depth=h * .45, location=(x, y, z0 + h * (.18 + .16 * k)))
        b.context.object.data.materials.append(pine)

# night sky behind the pines: dark teal, a little lighter low down
sky_m = b.data.materials.new('Sky'); sky_m.use_nodes = True; nt = sky_m.node_tree; nt.nodes.clear()
out = nt.nodes.new('ShaderNodeOutputMaterial'); co = nt.nodes.new('ShaderNodeTexCoord'); sx = nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(co.outputs['Generated'], sx.inputs[0])
ramp = nt.nodes.new('ShaderNodeValToRGB'); ramp.color_ramp.elements[0].color = (.008, .034, .038, 1); ramp.color_ramp.elements[1].color = (.002, .008, .01, 1)
nt.links.new(sx.outputs['Y'], ramp.inputs[0]); em = nt.nodes.new('ShaderNodeEmission'); nt.links.new(ramp.outputs[0], em.inputs['Color']); em.inputs['Strength'].default_value = 1
nt.links.new(em.outputs[0], out.inputs['Surface'])
b.ops.mesh.primitive_plane_add(size=1, location=(0, 9, 5), rotation=(radians(90), 0, 0)); skyp = b.context.object; skyp.scale = (30, 8, 1); skyp.data.materials.append(sky_m)
skyp.visible_diffuse = False; skyp.visible_glossy = False; skyp.visible_shadow = False
# ---- light and camera
for loc, e, col, sz in [((-6, -8, 9), 380, (.75, .85, 1), 5), ((7, -4, 6), 160, (.6, .9, 1), 4)]:
    L = b.data.lights.new('k', 'AREA'); L.energy = e; L.color = col; L.size = sz
    o = b.data.objects.new('k', L); sc.collection.objects.link(o); o.location = loc; o.rotation_euler = (-V(loc)).to_track_quat('-Z', 'Y').to_euler()
cam = b.data.cameras.new('c'); cam.type = 'ORTHO'; cam.ortho_scale = 12.4
co = b.data.objects.new('c', cam); sc.collection.objects.link(co); sc.camera = co
co.location = (0, -12.5, 5.0); co.rotation_euler = (radians(75), 0, 0)
sc.render.filepath = OUT; b.ops.render.render(write_still=True); print('done', OUT)

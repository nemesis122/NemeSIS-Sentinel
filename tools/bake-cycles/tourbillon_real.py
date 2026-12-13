# Tourbillon, realistic version: a skeleton watch lying on the dark table, photographed from above with a
# shallow depth of field. Sub-dial at nine o'clock = CPU, at three o'clock = GPU; on each the blued hand
# shows the load and the red hand the temperature. The tourbillon cage sits at six o'clock.
#   python3 tourbillon_real.py <out.png> [samples] [width] [cpu load] [cpu temp] [gpu load] [gpu temp] [phase]
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from real_common import *

def shadow_clear(m):
    nt = m.node_tree; out = next(n for n in nt.nodes if n.bl_idname == 'ShaderNodeOutputMaterial'); src = out.inputs['Surface'].links[0].from_socket
    lp = nt.nodes.new('ShaderNodeLightPath'); tr = nt.nodes.new('ShaderNodeBsdfTransparent'); mx = nt.nodes.new('ShaderNodeMixShader')
    nt.links.new(lp.outputs['Is Shadow Ray'], mx.inputs['Fac']); nt.links.new(src, mx.inputs[1]); nt.links.new(tr.outputs['BSDF'], mx.inputs[2]); nt.links.new(mx.outputs['Shader'], out.inputs['Surface'])
def perlage(name, base):
    m = mat(name, base, .95, .3); nt = m.node_tree; p = P(m)
    co = nt.nodes.new('ShaderNodeTexCoord'); mp = nt.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (7, 7, 7); nt.links.new(co.outputs['Object'], mp.inputs['Vector'])
    vo = nt.nodes.new('ShaderNodeTexVoronoi'); vo.inputs['Randomness'].default_value = .2; nt.links.new(mp.outputs['Vector'], vo.inputs['Vector'])
    w = nt.nodes.new('ShaderNodeMath'); w.operation = 'MULTIPLY'; w.inputs[1].default_value = 40; nt.links.new(vo.outputs['Distance'], w.inputs[0])
    sn = nt.nodes.new('ShaderNodeMath'); sn.operation = 'SINE'; nt.links.new(w.outputs['Value'], sn.inputs[0])
    bp = nt.nodes.new('ShaderNodeBump'); bp.inputs['Strength'].default_value = .25; bp.inputs['Distance'].default_value = .002
    nt.links.new(sn.outputs['Value'], bp.inputs['Height']); nt.links.new(bp.outputs['Normal'], p.inputs['Normal'])
    rr = nt.nodes.new('ShaderNodeMapRange'); rr.inputs['To Min'].default_value = .2; rr.inputs['To Max'].default_value = .38; nt.links.new(sn.outputs['Value'], rr.inputs['Value'])
    nt.links.new(rr.outputs['Result'], p.inputs['Roughness']); return m
def geneva(name, base):
    m = mat(name, base, 1, .14); nt = m.node_tree; p = P(m)
    co = nt.nodes.new('ShaderNodeTexCoord'); wv = nt.nodes.new('ShaderNodeTexWave'); wv.wave_type = 'BANDS'; wv.bands_direction = 'X'
    wv.inputs['Scale'].default_value = 3.2; wv.wave_profile = 'SAW'; nt.links.new(co.outputs['Object'], wv.inputs['Vector'])
    bp = nt.nodes.new('ShaderNodeBump'); bp.inputs['Strength'].default_value = .35; bp.inputs['Distance'].default_value = .003
    nt.links.new(wv.outputs['Fac'], bp.inputs['Height']); nt.links.new(bp.outputs['Normal'], p.inputs['Normal'])
    rr = nt.nodes.new('ShaderNodeMapRange'); rr.inputs['To Min'].default_value = .14; rr.inputs['To Max'].default_value = .28; nt.links.new(wv.outputs['Fac'], rr.inputs['Value'])
    nt.links.new(rr.outputs['Result'], p.inputs['Roughness']); return m

plate = perlage('Ruthenium plate', (.09, .1, .115)); bridge = geneva('Bridge steel', (.42, .43, .45))
yellow = worn(mat('Gold', (1, .74, .32), 1, .12), .1, .18, 120, .1); rosegold = worn(mat('Rose gold', (.93, .6, .47), 1, .1), .07, .15, 140, .12)
steel = mat('Polished steel', (.75, .77, .8), 1, .12)
ruby = mat('Ruby', (.75, .02, .05), 0, .03); P(ruby).inputs['Transmission Weight'].default_value = .7; P(ruby).inputs['IOR'].default_value = 1.76
blued = mat('Blued steel', (.008, .03, .2), .95, .18)
redhand = mat('Red lacquer hand', (.85, .05, .03), .2, .2)
lume = mat('White lume hand', (.8, .8, .76), 0, .35)          # polished steel would mirror the dark room and vanish
brushed = worn(mat('Brushed gold', (1, .74, .32), 1, .34), .3, .4, 120, .1)
sapphire = mat('Sapphire crystal', (1, 1, 1), 0, 0); P(sapphire).inputs['Transmission Weight'].default_value = 1; P(sapphire).inputs['IOR'].default_value = 1.12
P(sapphire).inputs['Specular IOR Level'].default_value = .2; shadow_clear(sapphire)          # anti-reflective coated
subdial_m = mat('Sapphire sub-dial', (.004, .018, .17), .2, .3)
leather = mat('Black alligator', (.005, .0045, .0045), 0, .8); nt = leather.node_tree
co = nt.nodes.new('ShaderNodeTexCoord'); vo = nt.nodes.new('ShaderNodeTexVoronoi'); vo.feature = 'DISTANCE_TO_EDGE'; vo.inputs['Scale'].default_value = 14
mp = nt.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (1, 1.8, 1); nt.links.new(co.outputs['Object'], mp.inputs['Vector']); nt.links.new(mp.outputs['Vector'], vo.inputs['Vector'])
bp = nt.nodes.new('ShaderNodeBump'); bp.inputs['Strength'].default_value = .6; nt.links.new(vo.outputs['Distance'], bp.inputs['Height']); nt.links.new(bp.outputs['Normal'], P(leather).inputs['Normal'])
rr = nt.nodes.new('ShaderNodeMapRange'); rr.inputs['From Max'].default_value = .08; rr.inputs['To Min'].default_value = .95; rr.inputs['To Max'].default_value = .62
nt.links.new(vo.outputs['Distance'], rr.inputs['Value']); nt.links.new(rr.outputs['Result'], P(leather).inputs['Roughness'])
thread = mat('Stitching', (.55, .45, .3), 0, .6)

def gear_disc(r, teeth, m, th=.04, spokes=5, hub=.1):
    pts = []
    for j in range(teeth):
        for f, h in ((-.5, -.022), (-.3, -.022), (-.14, .02), (.14, .02), (.3, -.022)):
            a = T * (j + f) / teeth; pts.append(((r + h) * cos(a), (r + h) * sin(a)))
    bm = bmesh.new(); vs = [bm.verts.new((x, y, 0)) for x, y in pts]; face = bm.faces.new(vs)
    ext = bmesh.ops.extrude_face_region(bm, geom=[face]); top = [v for v in ext['geom'] if isinstance(v, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, verts=top, vec=(0, 0, th)); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = b.data.meshes.new('wheel'); bm.to_mesh(me); bm.free()
    o = b.data.objects.new('wheel', me); sc.collection.objects.link(o); me.materials.append(m)
    for k in range(spokes):
        a = k * T / spokes
        b.ops.mesh.primitive_cylinder_add(vertices=48, radius=r * .3, depth=1, location=(r * .55 * cos(a), r * .55 * sin(a), 0))
        cut = b.context.object; cut.hide_render = True; cut.hide_viewport = True; cut.parent = o
        bo = o.modifiers.new('window', 'BOOLEAN'); bo.object = cut; bo.operation = 'DIFFERENCE'; bo.solver = 'EXACT'
    md = o.modifiers.new('bevel', 'BEVEL'); md.width = .004; md.segments = 2
    h = cyl((0, 0, th / 2), hub, th * 1.6, steel, 48, .004); h.parent = o
    return o
def arc_band(R, w, a0, a1, th, z, m):
    bm = bmesh.new(); n = 64; inner, outer = [], []
    for k in range(n + 1):
        a = a0 + (a1 - a0) * k / n
        inner.append(bm.verts.new(((R - w / 2) * cos(a), (R - w / 2) * sin(a), z))); outer.append(bm.verts.new(((R + w / 2) * cos(a), (R + w / 2) * sin(a), z)))
    for k in range(n): bm.faces.new((inner[k], inner[k + 1], outer[k + 1], outer[k]))
    ext = bmesh.ops.extrude_face_region(bm, geom=list(bm.faces)); top = [v for v in ext['geom'] if isinstance(v, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, verts=top, vec=(0, 0, th)); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = b.data.meshes.new('bridge'); bm.to_mesh(me); bm.free(); o = b.data.objects.new('bridge', me); sc.collection.objects.link(o); me.materials.append(m)
    md = o.modifiers.new('bevel', 'BEVEL'); md.width = .012; md.segments = 3; o.modifiers.new('wn', 'WEIGHTED_NORMAL')
    for p_ in me.polygons: p_.use_smooth = True
    return o
def clock(frac): return radians(90 - 360 * frac)    # angle on the dial for a fraction of a full turn from 12 o'clock

made = []
def keep(o): made.append(o); return o
S = 1.0
# ---- case, crystal, movement plate
keep(lathe([(1.36, -.2), (1.62, -.2), (1.72, -.1), (1.72, .1), (1.64, .2), (1.52, .25), (1.45, .21), (1.38, .12)], rosegold, 256))
keep(cyl((0, 0, -.06), 1.4, .12, plate, 256, .004))
keep(torus((0, 0, .262), 1.47, .012, sapphire))     # anti-reflective crystal: only its bevelled edge catches light
# lugs and strap: the strap leaves at twelve and six o'clock and lies on the table
for sy in (1, -1):
    for sx in (-.62, .62):
        o = box((sx, sy * 1.66, -.02), (.2, .5, .22), rosegold, .05); keep(o)
    pts = []
    for k in range(30):
        t = k / 29; y = sy * (1.75 + 3.2 * t); z = -.02 - .28 * min(1, t * 2.2) ** 1.6
        pts.append((y, z))
    bm = bmesh.new(); rows = []
    for y, z in pts:
        rows.append([bm.verts.new((x, y, z)) for x in (-.5, .5)])
    for r0, r1 in zip(rows, rows[1:]): bm.faces.new((r0[0], r0[1], r1[1], r1[0]) if sy > 0 else (r0[1], r0[0], r1[0], r1[1]))
    me = b.data.meshes.new('strap'); bm.to_mesh(me); bm.free(); o = b.data.objects.new('strap', me); sc.collection.objects.link(o); me.materials.append(leather)
    so = o.modifiers.new('thick', 'SOLIDIFY'); so.thickness = .13; so.offset = -1; bv = o.modifiers.new('bev', 'BEVEL'); bv.width = .03; bv.segments = 3
    for p_ in me.polygons: p_.use_smooth = True
    keep(o)
    for sx in (-.42, .42):   # two rows of stitching
        keep(curve([(sx, y, z + .005) for y, z in pts[1:]], .007, thread, 1))
# ---- applied gold hour markers round the edge of the plate
for k in range(12):
    a = clock(k / 12)
    if k in (3, 9): continue                     # the sub-dials sit there
    o = keep(box((1.27 * cos(a), 1.27 * sin(a), .015), (.16 if k in (0, 6) else .11, .035, .03), brushed, .006)); o.rotation_euler.z = a
# ---- going train: thin gold wheels with fine teeth
turn = PH * T
for x, y, r, t, sp, k in ((.5, .5, .46, 90, 6, 1), (-.3, .78, .3, 64, 5, -1.6), (.92, .05, .22, 48, 4, -2.1)):
    g = gear_disc(r, t, yellow, .035, sp, .07); g.location = (x, y, .02); g.rotation_euler.z = turn * k; keep(g)
    keep(cyl((x, y, .095), .045, .02, ruby, 48, .004))
keep(arc_band(1.02, .2, radians(160), radians(20), .035, .08, bridge))
for a in (radians(160), radians(20)):
    x, y = 1.02 * cos(a), 1.02 * sin(a); keep(cyl((x, y, .12), .045, .016, blued, 32, .003)); s_ = keep(box((x, y, .13), (.064, .011, .006), mat('Slot', (.01, .01, .02), .5, .4), 0)); s_.rotation_euler.z = a
# ---- tourbillon at six o'clock: cage, balance wheel, blued hairspring
cx, cy = 0, -.72; ang = PH * T * 1.3
keep(torus((cx, cy, .05), .46, .022, bridge))
for k in range(3):
    a = ang + k * T / 3
    keep(curve([(cx + .46 * cos(a), cy + .46 * sin(a), .05), (cx + .28 * cos(a + .35), cy + .28 * sin(a + .35), .16), (cx + .07 * cos(a + .6), cy + .07 * sin(a + .6), .2)], .016, bridge, 4))
    keep(cyl((cx + .46 * cos(a), cy + .46 * sin(a), .07), .03, .02, blued, 24, .003))
bal = sin(PH * T * 6) * 1.7
keep(torus((cx, cy, .1), .28, .018, yellow))
for k in range(4):
    a = bal + k * T / 4; keep(curve([(cx, cy, .1), (cx + .27 * cos(a), cy + .27 * sin(a), .1)], .008, yellow, 2))
sp_ = []
for k in range(400):
    a = k / 400 * 11 * T; r = .03 + .19 * k / 400; sp_.append((cx + r * cos(a + bal * .25), cy + r * sin(a + bal * .25), .125))
keep(curve(sp_, .0032, blued, 2)); keep(cyl((cx, cy, .22), .05, .025, ruby, 48, .004))
# ---- the two sub-dials: nine o'clock = CPU, three o'clock = GPU
def subdial(sx, sy, load, temp):
    keep(cyl((sx, sy, .06), .4, .02, subdial_m, 128, .004)); keep(torus((sx, sy, .072), .4, .013, yellow))
    for k in range(11):
        a = radians(225 - 27 * k); o = keep(box((sx + .33 * cos(a), sy + .33 * sin(a), .077), (.07 if k % 5 == 0 else .045, .012, .008), steel, 0)); o.rotation_euler.z = a
    la = radians(225 - 270 * load); ta = radians(225 - 270 * temp)
    o = keep(box((sx + .14 * cos(la), sy + .14 * sin(la), .09), (.38, .05, .014), lume, .005)); o.rotation_euler.z = la       # load: broad polished hand
    keep(curve([(sx - .06 * cos(ta), sy - .06 * sin(ta), .105), (sx + .34 * cos(ta), sy + .34 * sin(ta), .105)], .014, redhand, 2))   # temperature: thin red hand
    keep(cyl((sx, sy, .11), .035, .02, yellow, 32, .004))
subdial(-.82, -.05, CL, CT); subdial(.82, -.18, GL, GT)
# ---- hour and minute hands, blued steel
for frac, ln, wd in (((10 + 8 / 60) / 12, .78, .04), (8 / 60, 1.12, .028)):   # 10:08, the hands frame the logo and leave the sub-dials free
    a = clock(frac); o = keep(box((ln / 2 * cos(a), ln / 2 * sin(a), .2), (ln, wd, .012), blued, .004)); o.rotation_euler.z = a
keep(cyl((0, 0, .21), .06, .03, blued, 48, .005))
keep(cyl((1.82, 0, 0), .14, .22, rosegold, 48, .012, (0, pi / 2, 0)))     # crown at three o'clock
# ---- lay the watch on the table, turned a little, as if just taken off
watch = b.data.objects.new('watch', None); sc.collection.objects.link(watch); watch.location = (0, 0, -2.06 + .22); watch.rotation_euler = (0, 0, radians(-12))
for o in made:
    if o.parent is None: o.parent = watch
bgn.inputs[1].default_value = .05       # seen from above, the studio dome would grey every flat surface: lamps only
# lamps to the sides and in front: a flat watch on a table mirrors whatever hangs behind it
studio(74, (.8, -9.0, 5.4), (0, .05, -1.85), 3.2, 1.6, [((-6, -5, 4.5), 650, (1, .93, .85), 3), ((6.5, -1.5, 3), 380, (.75, .86, 1), 2.5),
       ((-7, 3, 1.5), 220, (.75, .85, 1), 2), ((.5, -9, 2.5), 140, (1, .97, .92), 4)])
fo = next(n for n in lacquer.node_tree.nodes if n.bl_idname == 'ShaderNodeMapRange'); fo.inputs['From Min'].default_value = 1.6; fo.inputs['From Max'].default_value = 2.9
render()

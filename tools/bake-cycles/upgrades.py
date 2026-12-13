# Path-traced versions of existing designs, for a before/after comparison: Glass Cylinders and Immersion Tank.
# Usage: python3 upgrades.py <cyl|tank> <samples> <out.png> <cpu fill 0..1> <gpu fill 0..1> <seed>
import os, sys, math, random
HERE = os.path.dirname(os.path.abspath(sys.argv[0])); sys.path.insert(0, HERE)
from common import *
import bpy
TEX = lambda n: os.path.join(HERE, 'textures', n)

NAME, SAMPLES, OUT = sys.argv[1], int(sys.argv[2]), sys.argv[3]
CF, GF, SEED = float(sys.argv[4]), float(sys.argv[5]), int(sys.argv[6])
TP = math.tan(P)
def Y(y, z): return (540 - y) / 100 - z * TP   # sidebar y (units) at depth z -> three y

def liquid(name, col, dens=1.0, glow=.3):
    """Coloured liquid: clear and tinted (IOR 1.33) with a soft glow from within."""
    m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*col, 1); b.inputs['Transmission Weight'].default_value = 1.0; b.inputs['IOR'].default_value = 1.33
    b.inputs['Roughness'].default_value = .03; b.inputs['Emission Color'].default_value = (*col, 1); b.inputs['Emission Strength'].default_value = glow
    return m
def air():
    m = bpy.data.materials.new('air'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    g = nt.nodes.new('ShaderNodeBsdfGlass'); g.inputs['IOR'].default_value = 1 / 1.33; o = nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(g.outputs['BSDF'], o.inputs['Surface']); return m
def tube(r_out, r_in, h, m, loc, bottom=.08):
    """An open glass tube with a thick bottom and a rounded rim."""
    bpy.ops.mesh.primitive_cylinder_add(radius=r_out, depth=h, vertices=160, location=(0, 0, 0)); o = bpy.context.object
    bm = bmesh.new(); bm.from_mesh(o.data)
    top = [f for f in bm.faces if f.normal.z > .9]; bmesh.ops.delete(bm, geom=top, context='FACES'); bm.to_mesh(o.data); bm.free()
    so = o.modifiers.new('s', 'SOLIDIFY'); so.thickness = r_out - r_in; so.offset = -1
    bv = o.modifiers.new('b', 'BEVEL'); bv.width = (r_out - r_in) * .45; bv.segments = 4
    o.location = loc; put(o, m)
    # thick glass bottom
    cyl(r_in + .001, bottom, m, loc + Vector((0, 0, -h / 2 + bottom / 2)))
    return o

def shadow_clear(m):
    """Let light through for shadow rays (with caustics off, glass would otherwise keep all direct light out)."""
    nt = m.node_tree; out = [n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'][0]; link = out.inputs['Surface'].links[0]; src = link.from_socket
    lp = nt.nodes.new('ShaderNodeLightPath'); tr = nt.nodes.new('ShaderNodeBsdfTransparent'); mx = nt.nodes.new('ShaderNodeMixShader')
    if m.name.startswith('coolant') or m.name.startswith('liq'): tr.inputs['Color'].default_value = (.75, .95, .85, 1)
    nt.links.new(lp.outputs['Is Shadow Ray'], mx.inputs['Fac']); nt.links.new(src, mx.inputs[1]); nt.links.new(tr.outputs[0], mx.inputs[2]); nt.links.new(mx.outputs[0], out.inputs['Surface'])
    return m
random.seed(SEED)
sc = reset(SAMPLES); sc.cycles.caustics_reflective = False; sc.cycles.caustics_refractive = False; sc.cycles.max_bounces = 10; sc.cycles.transmission_bounces = 10; sc.cycles.volume_bounces = 0
GL = shadow_clear(glass('g', 1.5, .0))
if NAME == 'cyl':
    # two thick glass beakers on dark glass pucks; the liquid's colour follows the temperature (as in the app)
    for k, (x, f, col) in enumerate(((-.88, CF, (.8, .9, .1)), (.88, GF, (1.0, .38, .03)))):
        z = .75; H = 2.0; r = .63; yb = Y(290, z) - H / 2 + 0.0
        c = T(x, Y(172, z), z)
        tube(r, r - .055, H, GL, c, bottom=.1)
        # liquid with a meniscus: a cylinder with a slightly raised edge
        lh = max(.05, (H - .14) * f); lb = c.z - H / 2 + .1
        bpy.ops.mesh.primitive_cylinder_add(radius=r - .057, depth=lh, vertices=160, location=(c.x, c.y, lb + lh / 2)); lq = bpy.context.object
        bv = lq.modifiers.new('b', 'BEVEL'); bv.width = .02; bv.segments = 3
        put(lq, liquid(f'liq{k}', col, 1.0, .18))
        # air bubbles inside the liquid
        A = air()
        for i in range(26):
            br = random.uniform(.012, .04); a = random.uniform(0, 6.28); rr = random.uniform(0, r - .12)
            bz = lb + random.uniform(.05, lh - .04)
            bpy.ops.mesh.primitive_uv_sphere_add(radius=br, location=(c.x + rr * math.cos(a), c.y + rr * math.sin(a), bz), segments=24, ring_count=12); put(bpy.context.object, A)
        # dark glass puck with a ring of light in the liquid's colour
        pk = cyl(.72, .09, mat('puck', (.02, .02, .025), .2, .15, **{'Coat Weight': 1.0}), Vector((c.x, c.y, c.z - H / 2 - .05)))
        torus(.66, .012, emis(f'ring{k}', col, 6), Vector((c.x, c.y, c.z - H / 2 - .005)))
        # a little warm light from the liquid on the panel
        lt = bpy.data.lights.new(f'p{k}', 'POINT'); lt.energy = 12; lt.color = col; lt.shadow_soft_size = .4
        lo = bpy.data.objects.new(f'p{k}', lt); sc.collection.objects.link(lo); lo.location = (c.x, c.y + .9, lb + lh / 2); lo.visible_glossy = False; lo.visible_transmission = False
elif NAME == 'tank':
    z = .5; W_, H_, D_ = 3.3, 2.12, .62; c = T(0, Y(214, z), z)
    frame = scratched(mat('frame', (.55, .57, .6), 1.0, .22), .06)
    # frame edges
    for sx in (-1, 1):
        for sy in (-1, 1):
            cube(.05, .05, H_ + .05, frame, c + Vector((sx * W_ / 2, sy * D_ / 2, 0)))
            cube(W_ + .05, .05, .05, frame, c + Vector((0, sy * D_ / 2, sx * H_ / 2)))
            cube(.05, D_ + .05, .05, frame, c + Vector((sx * W_ / 2, 0, sy * H_ / 2)))
    # glass panes (front, back, sides) as one hollow box
    bpy.ops.mesh.primitive_cube_add(size=1, location=c); bx = bpy.context.object; bx.scale = (W_, D_, H_)
    bpy.ops.object.transform_apply(scale=True); bm = bmesh.new(); bm.from_mesh(bx.data)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.normal.z > .9], context='FACES'); bm.to_mesh(bx.data); bm.free()
    so = bx.modifiers.new('s', 'SOLIDIFY'); so.thickness = .025; so.offset = -1; put(bx, GL, smooth=False)
    # the coolant: a clear green liquid up to 88 %
    lh = H_ * .86; cube(W_ - .06, D_ - .06, lh, shadow_clear(liquid('coolant', (.2, .72, .52), 1, .0)), c + Vector((0, 0, -H_ / 2 + lh / 2 + .02)), bevel=.0)
    # four boards standing in the liquid
    pcb = mat('pcb', (.01, .09, .04), 0, .3, **{'Coat Weight': .8})
    gold = mat('gold', (1.0, .72, .32), 1.0, .22); chip = mat('chip', (.03, .03, .035), .3, .25); alu = scratched(mat('alu', (.82, .84, .87), 1.0, .28), .05)
    for i in range(4):
        x = -W_ / 2 + W_ * (i + .5) / 4; bx_ = c + Vector((x, 0, -.05))
        board = cube(.62, .03, 1.45, imgmat(f'pcb{i}', TEX(f"pcb-{['cpu', 'gpu', 'ram', 'ssd'][i]}.png"), .35), bx_, bevel=.004)
        if i == 0: cube(.3, .05, .3, chip, bx_ + Vector((0, -.04, -.12))); cube(.22, .02, .22, alu, bx_ + Vector((0, -.07, -.12)))
        elif i == 1:
            for f_ in range(9): cube(.025, .12, .8, alu, bx_ + Vector((-.2 + f_ * .05, -.08, .05)))
        elif i == 2:
            for s_ in range(4): cube(.08, .04, 1.0, chip, bx_ + Vector((-.21 + s_ * .14, -.04, 0)))
        else: cube(.36, .03, .24, chip, bx_ + Vector((0, -.04, .2))); cube(.18, .03, .14, chip, bx_ + Vector((0, -.04, -.25)))
        # rising bubbles from the hot parts
        A = air()
        for b_ in range(22):
            br = random.uniform(.012, .035); bz = random.uniform(-.55, lh - H_ / 2 - .05)
            bpy.ops.mesh.primitive_uv_sphere_add(radius=br, location=(bx_.x + random.uniform(-.26, .26), bx_.y - random.uniform(.06, .2), c.z + bz), segments=20, ring_count=10); put(bpy.context.object, A)
        # an LED strip at the bottom of each board
        cube(.5, .04, .03, emis(f'led{i}', (.6, 1.0, .85), 4), Vector((bx_.x, c.y - D_ / 2 + .06, c.z - H_ / 2 + .07)), bevel=0)
    fl = bpy.data.lights.new('front', 'AREA'); fl.energy = 140; fl.size = 4; fo = bpy.data.objects.new('front', fl); sc.collection.objects.link(fo)
    fo.location = c + Vector((0, -4, 1.5)); fo.rotation_euler = (c - fo.location).to_track_quat('-Z', 'Y').to_euler(); fo.visible_glossy = False; fo.visible_transmission = False
    lt = bpy.data.lights.new('glow', 'AREA'); lt.energy = 60; lt.size = 3; lt.color = (.3, 1, .7)
    lo = bpy.data.objects.new('glow', lt); sc.collection.objects.link(lo); lo.location = c + Vector((0, -.2, -H_ / 2 + .1)); lo.rotation_euler = (0, 0, 0)
render(OUT)
print('done', OUT)

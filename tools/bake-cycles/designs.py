# Path-traced versions of the chosen designs (pair: CPU left, GPU right).
# Usage: designs.py <name> <samples> <out.png> [layer]
#   layer = all | base | front | <part>   (parts move in the app; base and front stay still)
# For every render a json with the pivots of the parts in image pixels is written next to the png.
import os, sys; HERE = os.path.dirname(os.path.abspath(sys.argv[0])); sys.path.insert(0, HERE)
TEX = lambda n: os.path.join(HERE, 'textures', n)
from common import *
import bpy, math, bmesh, json
from bpy_extras.object_utils import world_to_camera_view
A = sys.argv[1:]
name, samples, outp = A[0], int(A[1]), A[2]
LAYER = A[3] if len(A) > 3 else 'all'
sc = reset(samples=samples)
sc.cycles.film_transparent_glass = True
TILT = .24; R90 = (math.pi / 2, 0, 0)
PAIR = [(-0.9, .62, .47, (1.0, .42, .16)), (0.9, .71, .88, (.2, .5, 1.0))]
gold = scratched(mat('gold', (1.0, .76, .34), 1, .17)); brass = scratched(mat('brass', (.86, .63, .3), 1, .3)); copper = scratched(mat('copper', (.95, .52, .33), 1, .24))
chrome = scratched(mat('chrome', (.92, .93, .95), 1, .06), .04); steel = scratched(mat('steel', (.62, .65, .7), 1, .3)); alu = scratched(mat('alu', (.75, .77, .8), 1, .36), .06, 240)
lacq = mat('lacquer', (.012, .012, .014), 0, .28, **{'Coat Weight': .8}); black = mat('black', (.01, .01, .01), 0, .5); mirror = mat('mirror', (.96, .97, .98), 1, .03)
dark = scratched(mat('dark', (.08, .085, .1), 1, .42)); gl = glass()
if name in ('hdd', 'crt', 'stirling'):
    bpy.data.objects['key'].data.energy = 260; sc.world.node_tree.nodes['Background'].inputs['Strength'].default_value = .4
PIV = {}
def tag(o, grp): o['grp'] = grp; return o
def pivot(key, o): PIV[key] = o
def base(root, r=.46):
    cyl(r, .07, dark, T(0, .035, 0), parent=root); cyl(r * .9, .03, scratched(mat('basetop', (.55, .58, .62), 1, .32)), T(0, .085, 0), parent=root)
def circle(r, m, loc, rot, parent, uvmap=False):
    bpy.ops.mesh.primitive_circle_add(radius=r, vertices=128, fill_type='NGON'); o = bpy.context.object; o.rotation_euler = rot; o.location = loc; o.parent = parent
    if uvmap:
        me = o.data; me.uv_layers.new(); uv = me.uv_layers.active.data
        for poly in me.polygons:
            for li in poly.loop_indices: v = me.vertices[me.loops[li].vertex_index].co; uv[li].uv = (v.x / (2 * r) + .5, v.y / (2 * r) + .5)
    return put(o, m)
def arc_torus(R, r, m, a0, arc, parent, loc, rot):
    o = torus(R, r, m, loc, rot, parent); bm = bmesh.new(); bm.from_mesh(o.data)
    kill = [v for v in bm.verts if ((math.atan2(v.co.y, v.co.x) - a0) % (2 * math.pi)) > arc]
    bmesh.ops.delete(bm, geom=kill, context='VERTS'); bm.to_mesh(o.data); bm.free(); return o
def sphere(r, m, loc, parent=None):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=r, segments=96, ring_count=48); o = bpy.context.object; o.location = loc; put(o, m)
    if parent: o.parent = parent
    return o
FULL = LAYER not in ('all', 'base', 'front', 'still')   # a moving part is rendered in its rest pose / full extent; the app turns or reveals it

for k, (x0, pct, load, col) in enumerate(PAIR):
    root = empty(T(x0, 2.222, .5))
    if name == 'bourdon':
        cyl(.05, .4, brass, T(0, .2, 0), parent=root); cyl(.13, .12, brass, T(0, .06, 0), verts=6, parent=root)
        f = empty(T(0, 1.05, 0), (-TILT, 0, 0), parent=root)
        cyl(.7, .16, gold, T(0, 0, -.08), R90, parent=f); torus(.68, .045, gold, T(0, 0, .02), R90, parent=f)
        circle(.64, imgmat('dial', TEX('dial.png'), .55, alpha=True), T(0, 0, .012), R90, f, True)
        circle(.4, mat('back', (.004, .004, .004), 0, .9), T(0, -.3, .004), R90, f)
        arc_torus(.17, .028, copper, 0, 4.6, f, T(0, -.31, .006), (math.pi / 2, 0, 2.3))
        a = math.radians(135 + 270 * (.1 + .85 * pct)); th = -a - math.pi / 2
        nd = tag(empty(T(0, 0, .04), (0, 0 if FULL else -th, 0), parent=f), 'needle')   # rest pose: pointing straight up
        cube(.022, .01, .58, black, T(0, .2, 0), bevel=.003, parent=nd); pivot(f'needle{k}', nd)
        tag(cyl(.05, .03, brass, T(0, 0, .055), R90, parent=f), 'front')
        tag(cyl(.645, .022, gl, T(0, 0, .07), R90, parent=f), 'front')
    if name == 'ringthermo':
        base(root, .4); cyl(.04, .3, chrome, T(0, .25, 0), parent=root)
        f = empty(T(0, 1.12, 0), (-TILT, 0, 0), parent=root)
        torus(.78, .05, gold, T(0, 0, 0), R90, parent=f)
        sm = imgmat('scale', TEX('ringscale.png'), .3, alpha=True); sm.node_tree.nodes['Principled BSDF'].inputs['Metallic'].default_value = .9
        tag(circle(.76, sm, T(0, 0, .005), R90, f, True), 'scale'); pivot(f'scale{k}', f)
        # dark glass dial face that glows softly in the side's colour from inside (the value stands on it)
        cm = imgmat('center', TEX(f"ringcenter-{'cpu' if k == 0 else 'gpu'}.png"), .12); cb = cm.node_tree.nodes['Principled BSDF']
        cm.node_tree.links.new(cm.node_tree.nodes['Image Texture'].outputs['Color'], cb.inputs['Emission Color']); cb.inputs['Emission Strength'].default_value = .9
        cb.inputs['Coat Weight'].default_value = 1; cb.inputs['Coat Roughness'].default_value = .05; cb.inputs['Specular IOR Level'].default_value = .3
        circle(.5, cm, T(0, 0, -.02), R90, f, True)
        tag(torus(.56, .055, gl, T(0, 0, 0), R90, parent=f), 'front')
        a0 = -math.pi / 2 - .8; arc = (.12 + 5.3 * .98) if FULL else (.12 + 5.3 * (.08 + .9 * pct))
        hg = tag(empty(T(0, 0, 0), parent=f), 'mercury'); pivot(f'mercury{k}', f)
        arc_torus(.56, .032, mirror, a0, arc, hg, T(0, 0, 0), R90)
        sphere(.09, mirror, T(math.cos(a0) * .56, math.sin(a0) * .56, 0), f)
    if name == 'attitude':
        base(root, .5); cube(.3, .3, .3, dark, T(0, .24, 0), bevel=.04, parent=root)
        f = empty(T(0, 1.05, 0), (-TILT, 0, 0), parent=root)
        cube(1.46, .32, 1.46, lacq, T(0, 0, -.16), bevel=.1, parent=f)
        torus(.64, .05, chrome, T(0, 0, 0), R90, parent=f)
        for sx, sy in [(-.6, .6), (.6, .6), (-.6, -.6), (.6, -.6)]: cyl(.05, .03, chrome, T(sx, sy, .01), R90, parent=f)
        bank, pitch = (0, 0) if FULL else ((math.radians(12), .08) if k == 0 else (math.radians(-18), -.06))
        bt = tag(empty(T(0, 0, -.3), (0, -bank, 0), parent=f), 'ball'); pivot(f'ball{k}', f)
        bl = sphere(.6, imgmat('ball', TEX('ball.png'), .45), T(0, 0, 0), bt); bl.rotation_euler = (pitch, 0, math.pi / 2)
        om = emis('orange', (1.0, .55, .1), 2.2)
        for o in (cube(.36, .03, .05, om, T(-.3, 0, .33), bevel=.008, parent=f), cube(.36, .03, .05, om, T(.3, 0, .33), bevel=.008, parent=f), sphere(.035, om, T(0, 0, .33), f)): tag(o, 'front')
        tag(cyl(.62, .02, gl, T(0, 0, .3), R90, parent=f), 'front')
        kn = empty(T(-.56, -.62, .04), parent=f); cyl(.08, .08, dark, T(0, 0, 0), R90, parent=kn)
    if name == 'stirling':
        wood = imgmat('wood', TEX('wood.png'), .4); wood.node_tree.nodes['Principled BSDF'].inputs['Coat Weight'].default_value = .5
        cube(1.5, .8, .12, wood, T(0, .06, 0), bevel=.02, parent=root); cube(1.4, .7, .03, brass, T(0, .135, 0), bevel=.01, parent=root)
        cyl(.09, .16, brass, T(-.45, .23, .14), parent=root)
        bpy.ops.mesh.primitive_cone_add(radius1=.06, depth=.2 + .25 * pct, location=(0, 0, 0)); fl = bpy.context.object; fl.location = T(-.45, .4, .14); fl.scale = (1, 1, .55 + .35 * pct); fl.parent = root; put(fl, emis('flame', (1.0, .55, .18), 6)); tag(fl, 'flame')
        cyl(.2, .04, brass, T(-.45, .5, 0), parent=root); cyl(.2, .04, brass, T(-.45, 1.12, 0), parent=root)
        bpy.ops.mesh.primitive_cylinder_add(radius=.17, depth=.58, vertices=64, end_fill_type='NOTHING'); gc = bpy.context.object; gc.location = T(-.45, .81, 0); gc.parent = root; s = gc.modifiers.new('s', 'SOLIDIFY'); s.thickness = .012; put(gc, gl)
        cyl(.14, .26, steel, T(-.45, .82, 0), parent=root)
        cyl(.1, .34, brass, T(-.08, .32, 0), parent=root); cyl(.085, .1, steel, T(-.08, .52, 0), parent=root)
        for zz in (-.24, .24): cube(.05, .05, 1.0, brass, T(.3, .6, zz), bevel=.01, parent=root)
        fw = tag(empty(T(.3, 1.08, .3), parent=root), 'wheel'); pivot(f'wheel{k}', fw)
        torus(.46, .05, brass, T(0, 0, 0), R90, parent=fw); cyl(.07, .1, brass, T(0, 0, 0), R90, parent=fw)
        for i in range(6):
            a = i * math.pi / 3 + .3; sp = empty(T(0, 0, 0), (0, -a, 0), parent=fw); cube(.035, .03, .44, brass, T(0, .22, 0), bevel=.006, parent=sp)
        sphere(.04, chrome, T(math.cos(.7) * .16, math.sin(.7) * .16, .06), fw)
        cyl(.03, .9, steel, T(.3, 1.08, 0), R90, parent=root)
    if name == 'jet':
        base(root, .44); cube(.12, .3, .34, chrome, T(0, .3, 0), bevel=.03, parent=root)
        f = empty(T(0, 1.08, 0), (-TILT, 0, 0), parent=root)
        bpy.ops.mesh.primitive_cone_add(radius1=.62, radius2=.52, depth=1.0, vertices=128, end_fill_type='NOTHING'); nc = bpy.context.object; nc.rotation_euler = (-math.pi / 2, 0, 0); nc.location = T(0, 0, -.5); nc.parent = f
        s = nc.modifiers.new('s', 'SOLIDIFY'); s.thickness = .02; put(nc, scratched(mat('nacelle', (.9, .91, .93), .6, .22)))
        torus(.62, .06, mirror, T(0, 0, 0), R90, parent=f); circle(.6, black, T(0, 0, -.25), R90, f)
        fan = tag(empty(T(0, 0, -.08), parent=f), 'fan'); pivot(f'fan{k}', fan)
        for i in range(24):
            a = i / 24 * 2 * math.pi; e = empty(T(0, 0, 0), (0, -a, 0), parent=fan); cube(.48, .012, .07, alu, T(.33, 0, 0), (.55, 0, 0), bevel=.004, parent=e)
        bpy.ops.mesh.primitive_cone_add(radius1=.15, depth=.26, vertices=64); spn = bpy.context.object; spn.rotation_euler = (math.pi / 2, 0, 0); spn.location = T(0, 0, .13); spn.parent = fan
        put(spn, mat('spinner', (.02, .02, .025), .3, .3)); cyl(.05, .02, chrome, T(0, 0, .27), R90, parent=fan)
    if name == 'hdd':
        base(root, .5); cube(.5, .12, .12, dark, T(0, .14, 0), bevel=.02, parent=root)
        d = empty(T(0, 1.0, 0), (-TILT - .18, 0, 0), parent=root)
        cube(1.22, .14, 1.6, mat('hddbody', (.035, .036, .04), 0, .42), T(0, 0, -.07), bevel=.05, parent=d); cube(1.1, .02, 1.48, mat('recess', (.012, .012, .014), 0, .55), T(0, 0, .005), bevel=.01, parent=d)
        pl = tag(empty(T(-.05, .2, .035), parent=d), 'platter'); pivot(f'platter{k}', pl)
        circle(.5, scratched(mat('platter', (.95, .96, .97), 1, .07), .03, 400), T(0, 0, 0), R90, pl)
        cyl(.1, .05, chrome, T(0, 0, .025), R90, parent=pl)
        for i in range(6):
            a = i / 6 * 2 * math.pi; cyl(.014, .02, steel, T(math.cos(a) * .065, math.sin(a) * .065, .055), R90, parent=pl)
        for sx, sy in [(-.54, .72), (.54, .72), (-.54, -.72), (.54, -.72), (.54, 0), (-.54, 0)]: cyl(.028, .02, chrome, T(sx, sy, .02), R90, parent=d)
        arm = tag(empty(T(.42, -.5, .06), (0, -(math.pi - .55), 0), parent=d), 'arm'); pivot(f'arm{k}', arm)
        cube(.78, .02, .07, alu, T(.39, 0, 0), bevel=.005, parent=arm); cube(.06, .03, .03, black, T(.8, 0, .01), parent=arm)
        cyl(.1, .06, steel, T(0, 0, 0), R90, parent=arm); cyl(.05, .07, chrome, T(0, 0, .01), R90, parent=arm)
        bpy.ops.mesh.primitive_plane_add(size=1); lb = bpy.context.object; lb.scale = (.56, .175, 1); lb.rotation_euler = R90; lb.location = T(-.2, -.6, .02); lb.parent = d; put(lb, imgmat('label', TEX('label.png'), .55))
        tag(sphere(.022, emis('led', col, 6), T(-.48, -.66, .03), d), 'led'); pivot(f'led{k}', bpy.context.object)
    if name == 'crt':
        plast = mat('plastic', (.3, .27, .21), 0, .5); plast2 = mat('plastic2', (.22, .2, .16), 0, .55)
        cube(.7, .5, .1, plast, T(0, .05, 0), bevel=.03, parent=root); cyl(.12, .2, plast2, T(0, .18, 0), parent=root)
        f = empty(T(0, .95, 0), (-TILT * .6, 0, 0), parent=root)
        cube(1.46, 1.0, 1.2, plast, T(0, 0, -.5), bevel=.1, parent=f); cube(1.22, .04, .98, mat('bezel', (.14, .13, .12), 0, .6), T(0, .04, 0), bevel=.04, parent=f)
        bpy.ops.mesh.primitive_plane_add(size=1); sp = bpy.context.object; sp.scale = (1.1, .86, 1); sp.rotation_euler = R90; sp.location = T(0, .04, .03); sp.parent = f
        sm = bpy.data.materials.new('scr'); sm.use_nodes = True; nt = sm.node_tree; nt.nodes.clear()
        gb = nt.nodes.new('ShaderNodeBsdfGlossy'); gb.inputs['Roughness'].default_value = .05; gb.inputs['Color'].default_value = (.04, .04, .04, 1); o = nt.nodes.new('ShaderNodeOutputMaterial')
        dfx = nt.nodes.new('ShaderNodeBsdfDiffuse'); dfx.inputs['Color'].default_value = (.004, .006, .005, 1); ad = nt.nodes.new('ShaderNodeAddShader')
        nt.links.new(dfx.outputs['BSDF'], ad.inputs[0]); nt.links.new(gb.outputs['BSDF'], ad.inputs[1]); nt.links.new(ad.outputs['Shader'], o.inputs['Surface'])
        put(sp, sm, smooth=False); pivot(f'screen{k}', sp)   # the app draws the picture on the screen live
        for i in range(6): cube(.03, .02, .12, plast2, T(.4 + i * .05, -.5, .01), bevel=.005, parent=f)
        tag(sphere(.025, emis('led', (.25, 1.0, .5), 5), T(.62, -.5, .02), f), 'led')

# ---- choose what this layer shows
def grp(o):
    p = o
    while p is not None:
        if 'grp' in p.keys(): return p['grp']
        p = p.parent
    return 'base'
catcher = [o for o in bpy.data.objects if o.type == 'MESH' and o.is_shadow_catcher]
if LAYER != 'all':
    for o in bpy.data.objects:
        if o.type != 'MESH' or o in catcher: continue
        g = grp(o)
        if LAYER == 'base': o.hide_render = g != 'base'
        elif LAYER == 'still': o.hide_render = g not in ('base', 'front')   # base seen through its glass (parts under glass)
        elif LAYER == 'front': o.hide_render = g not in ('base', 'front'); o.is_holdout = g == 'base'
        else: o.hide_render = g not in ('base', LAYER); o.is_holdout = g == 'base'
    if LAYER not in ('base', 'still'):
        for c in catcher: c.hide_render = True
# pivots in picture pixels (760 x 2160)
bpy.context.view_layer.update()
cam = sc.camera; info = {}
for key, o in PIV.items():
    v = world_to_camera_view(sc, cam, o.matrix_world.translation); info[key] = [v.x * 760, (1 - v.y) * 2160]
    if key.startswith('screen'):
        cs = [o.matrix_world @ Vector((x, y, 0)) for x, y in ((-.5, -.5), (.5, -.5), (.5, .5), (-.5, .5))]
        info[key + '_quad'] = [[world_to_camera_view(sc, cam, c).x * 760, (1 - world_to_camera_view(sc, cam, c).y) * 2160] for c in cs]
json.dump(info, open(outp.replace('.png', '.json'), 'w'))
render(outp)

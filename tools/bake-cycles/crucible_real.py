# Molten Crucible, realistic version: two graphite crucibles on cast-iron tilting frames pour molten metal
# into ingot moulds. Left = CPU, right = GPU. Load tilts the crucible further and thickens the stream,
# temperature sets the colour of the melt (dark cherry red ... yellow white) and the sparks.
#   python3 crucible_real.py <out.png> [samples] [width] [cpu load] [cpu temp] [gpu load] [gpu temp] [phase]
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from real_common import *

graphite = mat('Graphite', (.045, .042, .04), 0, .62); nt = graphite.node_tree; p = P(graphite); p.inputs['Specular IOR Level'].default_value = .2
co = nt.nodes.new('ShaderNodeTexCoord'); n = nt.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = 9; n.inputs['Detail'].default_value = 12
nt.links.new(co.outputs['Object'], n.inputs['Vector']); sx = nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(co.outputs['Object'], sx.inputs[0])
ramp = nt.nodes.new('ShaderNodeValToRGB'); ramp.color_ramp.elements[0].color = (.03, .028, .027, 1); ramp.color_ramp.elements[1].position = .8
ramp.color_ramp.elements[1].color = (.07, .035, .02, 1); e_ = ramp.color_ramp.elements.new(.97); e_.color = (.12, .11, .1, 1)   # rust brown, white ash at the rim
mr = nt.nodes.new('ShaderNodeMapRange'); mr.inputs['From Min'].default_value = -.5; mr.inputs['From Max'].default_value = .95; nt.links.new(sx.outputs['Z'], mr.inputs['Value'])
ad = nt.nodes.new('ShaderNodeMath'); ad.operation = 'MULTIPLY_ADD'; nt.links.new(n.outputs['Fac'], ad.inputs[0]); ad.inputs[1].default_value = .3; nt.links.new(mr.outputs['Result'], ad.inputs[2])
nt.links.new(ad.outputs['Value'], ramp.inputs[0]); nt.links.new(ramp.outputs[0], p.inputs['Base Color'])
bp = nt.nodes.new('ShaderNodeBump'); bp.inputs['Strength'].default_value = .5; nt.links.new(n.outputs['Fac'], bp.inputs['Height']); nt.links.new(bp.outputs['Normal'], p.inputs['Normal'])
castiron = worn(mat('Cast iron', (.05, .05, .052), .85, .5), .42, .62, 30, .15)
steelw = worn(mat('Steel', (.5, .52, .55), 1, .3), .22, .4)
brass = worn(mat('Brass', (.8, .55, .22), 1, .25), .2, .35)

def station(side, load, temp, seed):
    """One crucible on its frame (side -1 = left/CPU pours to the right, +1 = right/GPU pours to the left) and its mould."""
    kelvin = 1000 + 800 * temp
    hot = blackbody_emit('melt', kelvin, 1.4 + 3.2 * temp, crust=.75 - .6 * temp)
    stream_m = blackbody_emit('stream', kelvin + 60, 2 + 3.5 * temp)
    px = side * 1.55
    # cast-iron frame: two posts, cross foot, trunnion bearings
    for y in (-.66, .66):
        box((px, y, -1.05), (.13, .13, 1.95), castiron, .025); box((px, y, -1.98), (.5, .2, .08), castiron, .02)
        cyl((px, y * 1.06, -.05), .12, .1, brass, 48, .01, (pi / 2, 0, 0))
    cyl((px, 0, -.05), .045, 1.55, steelw, 32, .004, (pi / 2, 0, 0))
    # crucible, built round its pivot; tilts toward the middle
    tilt = radians(18 + 50 * load)
    par = b.data.objects.new('pivot', None); sc.collection.objects.link(par); par.location = (px, 0, -.05)
    par.rotation_euler = (0, tilt, 0 if side < 0 else pi)
    prof = [(.0, -.55), (.36, -.55), (.43, -.5), (.52, .05), (.62, .62), (.66, .68), (.6, .7), (.56, .65), (.47, .07), (.38, -.42), (.0, -.42)]
    cup = lathe(prof, graphite, 128, (.0, 0, .0)); cup.parent = par
    melt = lathe([(.0, .48), (.545, .48), (.56, .52), (.0, .52)], hot, 128); melt.parent = par
    for z, r in ((-.25, .47), (.3, .58)):
        b.ops.mesh.primitive_torus_add(major_radius=r, minor_radius=.025, major_segments=128, minor_segments=16, location=(0, 0, z))
        o = obj(b.context.object, castiron); o.parent = par
    b.context.view_layer.update()
    lip = par.matrix_world @ V((.64, 0, .69))
    # ingot mould with three cavities, filled further the harder the machine works
    mx = side * .42
    mould = box((mx, -.05, -1.88), (.62, 1.25, .3), castiron, .03)
    for k, y in enumerate((-.42, -.05, .32)):
        b.ops.mesh.primitive_cube_add(size=1, location=(mx, y, -1.72)); cut = b.context.object; cut.scale = (.46, .26, .26); cut.hide_render = True; cut.hide_viewport = True
        bo = mould.modifiers.new('cavity', 'BOOLEAN'); bo.object = cut; bo.operation = 'DIFFERENCE'
        lvl = min(1, max(0, load * 3.2 - k * .9))
        if lvl > .03: box((mx, y, -1.86 + .13 * lvl), (.44, .24, .02), hot, .008)
    end = V((mx, -.05, -1.8))
    r2 = random.Random(seed)
    pts = []
    for k in range(48):
        t = k / 47; x = lip.x + (end.x - lip.x) * (1 - (1 - t) ** 2.4); z = lip.z + (end.z - lip.z) * t
        pts.append((x + .008 * sin(t * 13 + PH * T), lip.y + (end.y - lip.y) * t, z))
    pour = max(0, (load - .2) / .8)          # at rest the melt stays in the crucible; it pours once the machine works
    if pour > 0: curve(pts, .012 + .045 * pour, stream_m, 8)
    # sparks from the splash; hotter metal throws more and brighter ones
    spark = blackbody_emit('spark', 1500 + 600 * temp, 5 + 6 * temp)
    for i in range(int(40 * pour * (.4 + .6 * temp)) + (4 if pour > 0 else 0)):
        p0 = end + V((r2.uniform(-.18, .18), r2.uniform(-.2, .2), .05))
        d = V((r2.uniform(-1, 1), r2.uniform(-.6, .4), r2.uniform(.3, 1.2))).normalized()
        L = r2.uniform(.25, .9) * (.5 + load)
        arc = [tuple(p0 + d * L * s + V((0, 0, -.35 * (L * s) ** 2))) for s in (i / 6 for i in range(7))]   # falling arcs
        a0 = r2.uniform(.2, .7); seg = arc[int(a0 * 4):int(a0 * 4) + 3]
        curve(seg, .006, spark, 1)
    heat = (1, .38 + .45 * temp, .1 + .45 * temp)
    point(end + V((0, -.3, .18)), (20 + 80 * temp) * (.15 + pour), heat, .25)

station(-1, CL, CT, int(PH * 991) + 3); station(1, GL, GT, int(PH * 991) + 61)
studio(70, (1.6, -16.5, 4.6), (0, 0, -.62), 4.5, .5)
fo = next(n for n in lacquer.node_tree.nodes if n.bl_idname == 'ShaderNodeMapRange'); fo.inputs['From Min'].default_value = 1.8; fo.inputs['From Max'].default_value = 3.4
# a large iron floor plate under both stations
soot = mat('Sooted steel plate', (.018, .017, .016), .3, .75); cast_plate = box((0, -.05, -2.045), (5.2, 2.3, .03), worn(soot, .65, .85, 40, .1), .01)
render()

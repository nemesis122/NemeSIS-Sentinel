# Path-traces a Real 3D design that was modelled in three.js (tools/bake3d): the scene comes from
# tools/bake3d/export.py (scene.glb, step00..20.glb, camera.json) and is rendered with Cycles into the same
# layers the three.js bake makes (base, glass, one liquid strip per slot), so the app needs no change.
#   python3 convert.py <export dir of one hero> <old Baked/<hero> dir> <out dir> [samples] [layer]
# layer: all (default), base, glass, liq0, liq1, ... One layer can be rendered alone, so a PC can be split into jobs.
import os, sys, json, math, time
T0 = time.time()
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import bpy
from common import reset

A = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]   # works with "blender -b --python convert.py -- ..." too
SRC, OLD, OUT = A[0], A[1], A[2]
SPP = int(A[3]) if len(A) > 3 else 128
ONLY = A[4] if len(A) > 4 else 'all'
os.makedirs(OUT, exist_ok=True)
man = json.load(open(os.path.join(OLD, 'manifest.json')))
MOVING = {'liq', 'bub', 'glass', 'rot', 'digit', 'fil', 'bolt', 'blob', 'bar', 'slider', 'ball', 'pulse'}

def node(nt, kind, **inp):
    n = nt.nodes.new(kind)
    for k, v in inp.items(): n.inputs[k].default_value = v
    return n

def shadow_clear(m):
    """Glass and liquid let direct light through, so what is inside is lit (caustics stay off)."""
    nt = m.node_tree; out = next(n for n in nt.nodes if n.bl_idname == 'ShaderNodeOutputMaterial')
    lk = out.inputs['Surface'].links
    if not lk: return
    src = lk[0].from_socket; lp = nt.nodes.new('ShaderNodeLightPath'); tr = nt.nodes.new('ShaderNodeBsdfTransparent'); mx = nt.nodes.new('ShaderNodeMixShader')
    nt.links.new(lp.outputs['Is Shadow Ray'], mx.inputs['Fac']); nt.links.new(src, mx.inputs[1]); nt.links.new(tr.outputs['BSDF'], mx.inputs[2]); nt.links.new(mx.outputs['Shader'], out.inputs['Surface'])

def clear_glass():
    m = bpy.data.materials.new('real-glass'); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (1, 1, 1, 1); b.inputs['Transmission Weight'].default_value = 1; b.inputs['Roughness'].default_value = .02; b.inputs['IOR'].default_value = 1.45
    shadow_clear(m); return m

def fix_materials(objs):
    done = set(); glassm = None
    for o in objs:
        if o.get('bakeRole') == 'glass':   # whatever three.js faked the glass with, here it is real glass
            glassm = glassm or clear_glass(); o.data.materials.clear(); o.data.materials.append(glassm); o.visible_shadow = False; continue
    for o in objs:
        if o.get('bakeRole') == 'glass': continue
        for slot in o.material_slots:
            m = slot.material
            if not m or m.name in done: continue
            done.add(m.name); nt = m.node_tree
            b = nt.nodes.get('Principled BSDF')
            if m.get('blend') == 2:
                # additive sprite (mist, glow): light added on top, never darkens what is behind
                img = next((n.image for n in nt.nodes if n.bl_idname == 'ShaderNodeTexImage' and n.image), None)
                col = tuple(b.inputs['Base Color'].default_value) if b else (1, 1, 1, 1)
                k = float(m.get('opacity') or .2) * 7
                nt.nodes.clear(); out = nt.nodes.new('ShaderNodeOutputMaterial')
                e = node(nt, 'ShaderNodeEmission', Color=col, Strength=k)
                if img:   # the sprite's own picture (a soft puff or glow): colour times picture, brightness by its alpha
                    t = nt.nodes.new('ShaderNodeTexImage'); t.image = img
                    mul = nt.nodes.new('ShaderNodeMix'); mul.data_type = 'RGBA'; mul.blend_type = 'MULTIPLY'; mul.inputs['Factor'].default_value = 1
                    mul.inputs['A'].default_value = col; nt.links.new(t.outputs['Color'], mul.inputs['B']); nt.links.new(mul.outputs['Result'], e.inputs['Color'])
                    sc_ = nt.nodes.new('ShaderNodeMath'); sc_.operation = 'MULTIPLY'; sc_.inputs[1].default_value = k
                    nt.links.new(t.outputs['Alpha'], sc_.inputs[0]); nt.links.new(sc_.outputs['Value'], e.inputs['Strength'])
                tr = nt.nodes.new('ShaderNodeBsdfTransparent'); ad = nt.nodes.new('ShaderNodeAddShader')
                nt.links.new(e.outputs['Emission'], ad.inputs[0]); nt.links.new(tr.outputs['BSDF'], ad.inputs[1]); nt.links.new(ad.outputs['Shader'], out.inputs['Surface'])
                continue   # hidden below: glows and mist come from the three.js light-effects picture (fx.png)
            if not b: continue
            tw = b.inputs['Transmission Weight'].default_value
            if tw > .5:
                # three.js glass is drawn without refraction blur: real glass is clear, frosted only where it was meant to be
                b.inputs['Roughness'].default_value = min(b.inputs['Roughness'].default_value, .05)
                b.inputs['IOR'].default_value = 1.45
                shadow_clear(m)
            if b.inputs['Metallic'].default_value > .5 and not b.inputs['Roughness'].is_linked:   # polished metal: crisp studio reflections
                b.inputs['Roughness'].default_value *= .6

sc = reset(SPP)
for o in [o for o in bpy.data.objects if o.type == 'MESH' and o.is_shadow_catcher]: bpy.data.objects.remove(o)   # the real panel is in the model
sc.cycles.caustics_reflective = False; sc.cycles.caustics_refractive = False
sc.cycles.film_transparent_glass = True
# two tall softboxes left and right, seen only in reflections: polished metal and glass get the long studio highlights
for name, x, e in (('strip-l', -2.6, 520), ('strip-r', 2.9, 360)):
    L = bpy.data.lights.new(name, 'AREA'); L.shape = 'RECTANGLE'; L.size = .5; L.size_y = 9; L.energy = e
    ob = bpy.data.objects.new(name, L); sc.collection.objects.link(ob); ob.location = (x * 2.3, -3.2, 1.6)
    ob.rotation_euler = (ob.location.copy() * 0 - ob.location + __import__('mathutils').Vector((0, 0, 1.2))).to_track_quat('-Z', 'Z').to_euler()
    ob.visible_diffuse = False
# use the PC's graphics card when there is one
dev = os.environ.get('DEVICE', 'AUTO')
if dev != 'CPU':
    pr = bpy.context.preferences.addons['cycles'].preferences
    for kind in (['OPTIX', 'CUDA', 'HIP', 'ONEAPI', 'METAL'] if dev == 'AUTO' else [dev]):
        try:
            pr.compute_device_type = kind; pr.refresh_devices()
            gpus = [d for d in pr.devices if d.type == kind]
            # a graphics card next to the processor's own graphics: use only the card, the small one slows it down
            big = [d for d in gpus if not any(w in d.name for w in ('(TM) Graphics', 'Intel', 'Vega'))]
            if big: gpus = big
            if gpus:
                for d in pr.devices: d.use = d in gpus
                sc.cycles.device = 'GPU'; print('device', kind, [d.name for d in gpus], flush=True); break
        except Exception: pass

before = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=os.path.join(SRC, 'scene.glb'))
scene_objs = [o for o in bpy.data.objects if o not in before]
for o in scene_objs:
    if o.type == 'LIGHT': o.hide_render = True
for o in scene_objs:   # meshes the scene adds while it runs (live bubbles) are the app's live effects
    if o.type == 'MESH' and 'bakeRole' not in o.keys(): o.hide_render = True
meshes = [o for o in scene_objs if o.type == 'MESH' and 'bakeRole' in o.keys()]
for o in meshes:
    if o.dimensions.x >= 3.5:
        # the sidebar panel and the hero card come from the three.js picture of the empty sidebar (pack step),
        # here they only catch the shadows of what stands on them
        o.is_shadow_catcher = True; o['catcher'] = True
for o in meshes:
    if not o.get('bakeVisible', True): o.hide_render = True
fix_materials(meshes)
for o in meshes:
    m = o.active_material
    if m and m.get('blend') == 2 and o.get('bakeRole') != 'glass': o.hide_render = True; o['bakeVisible'] = False
role = lambda o: o.get('bakeRole', '')
slot = lambda o: o.get('bakeSlot', '')
# the hero's own crop of the 760 x 2160 sidebar picture
X0, Y0, W, H = 24, 104, 712, 600
BORDER = (X0 / 760, (X0 + W) / 760, 1 - (Y0 + H) / 2160, 1 - Y0 / 2160)

is_base = lambda o: role(o) not in MOVING or (role(o) == 'liq' and not slot(o))

def show(f, holdout=lambda o: False):
    for o in meshes:
        if not o.get('bakeVisible', True): o.hide_render = True; continue
        o.hide_render = not (f(o) or holdout(o)); o.is_holdout = holdout(o) and not f(o)
        if o.get('catcher') and f is not is_base: o.hide_render = True

def shoot(name, spp=None, border=BORDER):
    sc.cycles.samples = spp or SPP
    sc.render.use_border = True; sc.render.use_crop_to_border = True
    sc.render.border_min_x, sc.render.border_max_x, sc.render.border_min_y, sc.render.border_max_y = border
    sc.render.filepath = os.path.join(OUT, name + '.png'); sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'
    t = time.time(); bpy.ops.render.render(write_still=True); print('done', name, '%.1fs' % (time.time() - t), flush=True)

if ONLY in ('all', 'base'):
    show(is_base); shoot('base')
if ONLY in ('all', 'glass'):
    show(lambda o: role(o) == 'glass'); shoot('glass', max(32, SPP // 2))
# rotors (fans, turbines): each alone, the app turns the picture round its centre
def box_border(r):
    x0, y0, x1, y1 = X0 + 2 * r['x'], Y0 + 2 * r['y'], X0 + 2 * (r['x'] + r['w']), Y0 + 2 * (r['y'] + r['h'])
    return (max(0, x0 / 760), min(1, x1 / 760), max(0, 1 - y1 / 2160), min(1, 1 - y0 / 2160))
for i, r in enumerate(man.get('rotors', [])):
    if ONLY not in ('all', f'rot{i}'): continue
    show(lambda o, i=i: role(o) == 'rot' and o.get('bakeRot', -1) == i); shoot(f'rot{i}', max(32, SPP // 2), box_border(r))
# liquid strips: every fill level, cut to the same box as the three.js strips
for i, s in enumerate(man.get('slots', [])):
    if ONLY not in ('all', f'liq{i}'): continue
    # the liquid keeps its full colour: the app tints it by temperature, a liquid tone-mapped towards white can not be tinted
    sc.view_settings.view_transform = 'Standard'; sc.view_settings.exposure = -1.25
    for o in meshes:
        if role(o) == 'liq': o.hide_render = True
    bx = (2 * s['x'], 2 * s['y'], 2 * s['w'], 2 * s['h'])
    bd = ((X0 + bx[0]) / 760, (X0 + bx[0] + bx[2]) / 760, 1 - (Y0 + bx[1] + bx[3]) / 2160, 1 - (Y0 + bx[1]) / 2160)
    for k in range(s['steps']):
        b4 = set(bpy.data.objects)
        bpy.ops.import_scene.gltf(filepath=os.path.join(SRC, f'step{k:02d}.glb'))
        new = [o for o in bpy.data.objects if o not in b4]; liq = [o for o in new if o.type == 'MESH' and o.get('bakeSlot') == s['key']]
        fix_materials(liq)
        for o in liq: shadow_clear(o.active_material) if o.active_material else None
        for o in new:
            if o.type == 'MESH' and o not in liq: o.hide_render = True
            if o.type == 'LIGHT': o.hide_render = True
        mine = set(liq)
        for o in meshes: o.hide_render = not is_base(o) or bool(o.get('catcher')) or not o.get('bakeVisible', True); o.is_holdout = is_base(o)
        for o in liq: o.hide_render = False; o.is_holdout = False
        shoot(f'liq{i}-{k:02d}', max(32, SPP // 4), bd)
        for o in new: bpy.data.objects.remove(o)
    for o in meshes: o.is_holdout = False

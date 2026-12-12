#!/usr/bin/env python3
"""Turns the Cycles layers (layers.sh) into baked heroes the app reads: src/Vitra.Render/Baked/<hero>/.

Usage: pack.py <layers dir> <empty sidebar png> [Baked dir]
The empty sidebar picture is the bake3d render of 'x3-empty' (the panel without anything on it); the base layer is put
over it so the base has the same background as every other real 3D design. Layers are 760 x 2160 sidebar renders with
the hero box at pixels (24, 104)-(736, 704); the app's hero space is 356 x 300 at scale 2."""
import json, os, sys
from PIL import Image, ImageDraw, ImageChops

L, EMPTY = sys.argv[1], sys.argv[2]
OUT = sys.argv[3] if len(sys.argv) > 3 else os.path.join(os.path.dirname(__file__), '../../src/Vitra.Render/Baked')
BOX = (24, 104, 736, 704)
# the objects are moved up by SHIFT hero units, so the values stand free under them instead of on their stands
SHIFT = 40
LBOX = (BOX[0], BOX[1] + 2 * SHIFT, BOX[2], BOX[3] + 2 * SHIFT)
U = lambda px, py: (round(px / 2 - 12, 2), round(py / 2 - 52 - SHIFT, 2))   # sidebar pixels -> hero units

TEXTS = lambda vy, vs=22: [
    {"text": "CPU", "x": 88, "y": 26, "size": 12.5, "font": "Inter", "weight": 700, "anchor": "middle", "fill": "#ff6a2a", "halo": False},
    {"text": "62°", "x": 88, "y": vy, "size": vs, "font": "Space Grotesk", "weight": 700, "anchor": "middle", "fill": "#eef3f8", "halo": True},
    {"text": "GPU", "x": 268, "y": 26, "size": 12.5, "font": "Inter", "weight": 700, "anchor": "middle", "fill": "#2f7dff", "halo": False},
    {"text": "71°", "x": 268, "y": vy, "size": vs, "font": "Space Grotesk", "weight": 700, "anchor": "middle", "fill": "#eef3f8", "halo": True}]

# name -> hero folder, value row, parts: (layer, kind, pivot key or None, extra fields)
# name -> hero folder, value row, parts: (layer, kind, pivot key or None, extra fields)
# Designs whose parts sit under glass are based on the 'still' layer (base seen through its glass, which darkens and
# reflects as it really does); their front layer then only brings its solid bits (hub, aircraft symbol) over the parts,
# and the parts under the glass are dimmed like the glass dims them.
UNDER_GLASS = {'bourdon': .84, 'ringthermo': 1.75, 'attitude': .9}   # mercury is a mirror in a dark room: lifted so it reads
DESIGNS = {
    'bourdon':    ('bourdon',    292, [('needle', 'turn', 'needle', dict(slot='temp', a0=-135, sweep=270)), ('front', 'over', None, {})]),
    'ringthermo': ('ringthermo', 292, [('scale', 'spin', 'scale', dict(speed=6)), ('mercury', 'arc', 'mercury', dict(slot='temp', a0=97, a1=8, sweep=288, r=100, ry=95)), ('front', 'over', None, {})]),
    'attitude':   ('attitude',   292, [('ball', 'sway', 'ball', dict(slot='load', r=60, ry=58)), ('front', 'over', None, {})]),
    'stirling':   ('stirling',   292, [('flame', 'flame', None, dict(slot='temp')), ('wheel', 'spin', 'wheel', dict(speed=150))]),
    'jet':        ('jet',        292, [('fan', 'spin', 'fan', dict(speed=420))]),
    'hdd':        ('hdd',        292, [('platter', 'spin', 'platter', dict(speed=300)), ('arm', 'seek', 'arm', dict(slot='load')), ('led', 'blink', None, dict(slot='load'))]),
    'crt':        ('crt',        292, [('led', 'blink', None, dict(slot='load'))]),
}
# glass highlights added over a part that covers its whole window (the attitude ball), in hero units: centre key, rx, ry
GLASS_OVER = {'attitude': ('ball', 60, 58)}

def solid(im):
    """Only the solid bits of a front layer: clear glass falls away, hubs and symbols stay with soft edges."""
    a = im.getchannel('A').point(lambda v: max(0, min(255, int((v - 150) * 255 / 75))))
    out = im.copy(); out.putalpha(a); return out

def dimmed(im, k):
    r, g, b, a = im.split(); f = lambda v: min(255, int(v * k))
    return Image.merge('RGBA', (r.point(f), g.point(f), b.point(f), a))

def side(im, k):
    """One half of a layer (CPU left, GPU right), cut to what is drawn, with its box in hero units."""
    w = im.width // 2
    half = im.crop((0, 0, w, im.height)) if k == 0 else im.crop((w, 0, im.width, im.height))
    bb = half.getchannel('A').point(lambda a: 255 if a > 2 else 0).getbbox()
    if not bb: return None, None
    bb = (max(0, bb[0] - 2), max(0, bb[1] - 2), min(half.width, bb[2] + 2), min(half.height, bb[3] + 2))
    x0 = bb[0] + (0 if k == 0 else w)
    return half.crop(bb), dict(x=round(x0 / 2, 2), y=round(bb[1] / 2, 2), w=round((bb[2] - bb[0]) / 2, 2), h=round((bb[3] - bb[1]) / 2, 2))

def whole(im):
    bb = im.getchannel('A').point(lambda a: 255 if a > 2 else 0).getbbox()
    if not bb: return None, None
    return im.crop(bb), dict(x=bb[0] / 2, y=bb[1] / 2, w=(bb[2] - bb[0]) / 2, h=(bb[3] - bb[1]) / 2)

empty = Image.open(EMPTY).convert('RGBA').crop(BOX)
for name, (hero, vy, parts) in DESIGNS.items():
    d = os.path.join(OUT, hero); os.makedirs(d, exist_ok=True)
    for f in os.listdir(d): os.remove(os.path.join(d, f))

    base = Image.open(f'{L}/{name}-{"still" if name in UNDER_GLASS else "base"}.png').convert('RGBA').crop(LBOX)
    Image.alpha_composite(empty, base).convert('RGB').save(f'{d}/base.webp', quality=90, method=6)
    piv = json.load(open(f'{L}/{name}-base.json'))
    # the ring thermometer shows its value on the glowing glass in its middle
    texts = TEXTS(round(U(*piv['mercury0'])[1] + 8.5, 1), 24) if name == 'ringthermo' else TEXTS(vy)
    m = dict(hero=hero, w=356, h=300, scale=2, texts=texts, parts=[])
    # the CRT picture goes inside the glass of each tube, a little in from its edge
    for k in (0, 1):
        q = piv.get(f'screen{k}_quad')
        if q:
            xs, ys = [U(*p)[0] for p in q], [U(*p)[1] for p in q]
            m['parts'].append(dict(kind='screen', img='', slot=f"{'cpu' if k == 0 else 'gpu'}.temp", x=min(xs) + 2, y=min(ys) + 2, w=max(xs) - min(xs) - 4, h=max(ys) - min(ys) - 4))
    for layer, kind, key, extra in parts:
        im = Image.open(f'{L}/{name}-{layer}.png').convert('RGBA').crop(LBOX)
        if kind == 'over':
            if name in GLASS_OVER:
                # the glass in front of the moving window: its light only, added inside the window
                key, rx, ry = GLASS_OVER[name]; mask = Image.new('L', im.size, 0); md = ImageDraw.Draw(mask)
                for k in (0, 1):
                    cx, cy = U(*piv[f'{key}{k}']); md.ellipse(((cx - rx) * 2, (cy - ry) * 2, (cx + rx) * 2, (cy + ry) * 2), fill=255)
                pm = Image.new('RGB', im.size); pm.paste(im.convert('RGB'), (0, 0), ImageChops.multiply(im.getchannel('A'), mask))
                pm.save(f'{d}/glass.webp', quality=90, method=6)
            im = solid(im)
            cut, box = whole(im)
            if cut is None: continue; cut.save(f'{d}/{layer}.webp', quality=92, method=6, lossless=False)
            m['parts'].append(dict(kind='over', img=layer, slot='', **box)); continue
        for k in (0, 1):
            cut, box = side(im, k)
            if cut is None: continue
            if name in UNDER_GLASS and kind in ('turn', 'arc', 'sway'): cut = dimmed(cut, UNDER_GLASS[name])
            fn = f'{layer}{k}'; cut.save(f'{d}/{fn}.webp', quality=92, method=6)
            e = dict(extra); sl = e.pop('slot', '')
            p = dict(kind=kind, img=fn, slot=(f"{'cpu' if k == 0 else 'gpu'}.{sl}" if sl else ''), **box, **e)
            if key:
                cx, cy = U(*piv.get(f'{key}{k}') or json.load(open(f'{L}/{name}-{layer}.json'))[f'{key}{k}'])
                p.update(cx=cx, cy=cy)
            else:
                p.update(cx=round(box['x'] + box['w'] / 2, 2), cy=round(box['y'] + box['h'] / 2, 2))
            m['parts'].append(p)
    json.dump(m, open(f'{d}/manifest.json', 'w'), indent=1, ensure_ascii=False)
    print(hero, len(m['parts']), 'parts', sum(os.path.getsize(os.path.join(d, f)) for f in os.listdir(d)) // 1024, 'KB')

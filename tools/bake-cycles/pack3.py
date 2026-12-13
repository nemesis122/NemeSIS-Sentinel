# Packs the layers of convert.py into the app's baked format, next to the three.js manifest of the same design.
#   python3 pack3.py <convert.py out dir> <old Baked/<hero> dir> <empty hero png (712 x 600)> <new Baked/<hero> dir>
# The empty hero picture is the three.js render of 'x3-empty' cut to the hero box, so the panel matches the sidebar.
import os, sys, json, shutil
from PIL import Image, ImageFilter, ImageChops

SRC, OLD, EMPTY, DST = sys.argv[1:5]
os.makedirs(DST, exist_ok=True)
man = json.load(open(os.path.join(OLD, 'manifest.json')))
save = lambda im, name: im.save(os.path.join(DST, name + '.webp'), quality=92, method=6)

base = Image.open(os.path.join(SRC, 'base.png')).convert('RGBA')
bg = Image.open(EMPTY).convert('RGBA').resize(base.size)
full = Image.alpha_composite(bg, base).convert('RGB')
FX = sys.argv[5] if len(sys.argv) > 5 else None
if FX and os.path.exists(FX):
    # glows, mist and bloom halos exactly as the three.js bake draws them, added on top
    full = ImageChops.add(full, Image.open(FX).convert('RGB').resize(full.size))
else:   # no light-effects picture: a soft bloom on the brightest light
    hot = full.point(lambda v: max(0, v - 185) * 3).filter(ImageFilter.GaussianBlur(10))
    full = ImageChops.add(full, hot.point(lambda v: v * .55))
save(full, 'base')
# glass is added on top in the app: its light only, on black
g = Image.open(os.path.join(SRC, 'glass.png')).convert('RGBA')
# real glass also reflects its own back faces: at full strength that veils the liquid in milk, so it is toned down
GLASS = float(os.environ.get('GLASS', '.6'))
save(Image.alpha_composite(Image.new('RGBA', g.size, (0, 0, 0, 255)), g).convert('RGB').point(lambda v: int(v * GLASS)), 'glass')
for i, s in enumerate(man.get('slots', [])):
    parts = [Image.open(os.path.join(SRC, f'liq{i}-{k:02d}.png')).convert('RGBA') for k in range(s['steps'])]
    w, h = 2 * s['w'], 2 * s['h']
    strip = Image.new('RGBA', (w, h * len(parts)))
    for k, p in enumerate(parts): strip.paste(p.resize((w, h)), (0, k * h))
    save(strip, s['img'])
for i, r in enumerate(man.get('rotors', [])):
    f = os.path.join(SRC, f'rot{i}.png')
    if not os.path.exists(f): continue
    im = Image.open(f).convert('RGBA'); w, h = round(2 * r['w']), round(2 * r['h'])
    # the render is cut at the picture edge, the three.js crop may reach past it: place it the same way
    x0, y0 = 24 + 2 * r['x'], 104 + 2 * r['y']; pad = Image.new('RGBA', (w, h)); pad.paste(im, (round(max(0, x0) - x0), round(max(0, y0) - y0)))
    save(pad, r['img'])
# everything else (texts, zones, rotors ...) stays as the three.js bake made it
for f in os.listdir(OLD):
    if not os.path.exists(os.path.join(DST, f)): shutil.copy(os.path.join(OLD, f), DST)
print('packed', DST, sorted(os.listdir(DST)))

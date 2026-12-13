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
# soft bloom like the three.js bake: only the brightest light spills a little
hot = full.point(lambda v: max(0, v - 185) * 3).filter(ImageFilter.GaussianBlur(10))
save(ImageChops.add(full, hot.point(lambda v: v * .55)), 'base')
# glass is added on top in the app: its light only, on black
g = Image.open(os.path.join(SRC, 'glass.png')).convert('RGBA')
save(Image.alpha_composite(Image.new('RGBA', g.size, (0, 0, 0, 255)), g).convert('RGB'), 'glass')
for i, s in enumerate(man.get('slots', [])):
    parts = [Image.open(os.path.join(SRC, f'liq{i}-{k:02d}.png')).convert('RGBA') for k in range(s['steps'])]
    w, h = 2 * s['w'], 2 * s['h']
    strip = Image.new('RGBA', (w, h * len(parts)))
    for k, p in enumerate(parts): strip.paste(p.resize((w, h)), (0, k * h))
    save(strip, s['img'])
# everything else (texts, zones, rotors ...) stays as the three.js bake made it
for f in os.listdir(OLD):
    if not os.path.exists(os.path.join(DST, f)): shutil.copy(os.path.join(OLD, f), DST)
print('packed', DST, sorted(os.listdir(DST)))

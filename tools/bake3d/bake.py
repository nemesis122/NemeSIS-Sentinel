import sys, os, json, base64, io, time
from PIL import Image
from playwright.sync_api import sync_playwright
OUT = sys.argv[1]; names = sys.argv[2].split(',')
os.makedirs(OUT, exist_ok=True)
def save(d, name, data, kind):
    im = Image.open(io.BytesIO(base64.b64decode(data.split(',')[1])))
    if kind == 'opaque': im.convert('RGB').save(f'{d}/{name}.webp', 'WEBP', quality=90, method=6)
    elif kind == 'add': im.convert('RGB').save(f'{d}/{name}.webp', 'WEBP', quality=88, method=6)
    else: im.convert('RGBA').save(f'{d}/{name}.webp', 'WEBP', quality=90, method=6)
with sync_playwright() as pw:
    b = pw.chromium.launch(args=['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'])
    pg = b.new_page(viewport={'width': 400, 'height': 400}, device_scale_factor=1)
    errs = []; pg.on('pageerror', lambda e: errs.append(str(e)))
    pg.goto('http://127.0.0.1:8765/bake.html?bake=1'); pg.wait_for_function('window.bakeReady===true && window.fontsOk===true', timeout=120000)
    for n in names:
        t0 = time.time()
        if n == 'parts':
            r = pg.evaluate('window.bakeParts()'); d = f'{OUT}/parts'; os.makedirs(d, exist_ok=True)
            for k, v in r['img'].items(): save(d, k, v, 'add' if k.endswith('glass') or k.endswith('ring') else 'alpha')
        else:
            r = pg.evaluate(f'window.bakeHero("{n}")'); d = f'{OUT}/{n}'; os.makedirs(d, exist_ok=True)
            for k, v in r['img'].items(): save(d, k, v, 'opaque' if k == 'base' else 'add' if k in ('glass',) or k.startswith('fil') or k.startswith('pul') or k.startswith('dig') or k.startswith('bar_') else 'alpha')
        json.dump(r['man'], open(f'{d}/manifest.json', 'w'), indent=1)
        sz = sum(os.path.getsize(f'{d}/{f}') for f in os.listdir(d))
        print(n, '%.0fs' % (time.time() - t0), '%d KB' % (sz // 1024), errs[-3:], flush=True); errs.clear()
    b.close()

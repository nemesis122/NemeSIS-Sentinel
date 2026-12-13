# Writes <out>/<hero>/scene.glb, step00..20.glb and camera.json for the given heroes (no web server needed).
import sys, os, json, base64, mimetypes
from playwright.sync_api import sync_playwright
ROOT = os.path.dirname(os.path.abspath(__file__)); OUT = sys.argv[1]; heroes = sys.argv[2].split(',')
def serve(route):
    p = route.request.url.split('http://local.test/', 1)[1].split('?')[0]; f = os.path.join(ROOT, p)
    if not os.path.isfile(f): return route.fulfill(status=404, body='')
    route.fulfill(status=200, body=open(f, 'rb').read(), headers={'Content-Type': mimetypes.guess_type(f)[0] or 'application/javascript'})
with sync_playwright() as pw:
    b = pw.chromium.launch(args=['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'])
    pg = b.new_page(viewport={'width': 400, 'height': 400}); errs = []; pg.on('pageerror', lambda e: errs.append(str(e)))
    pg.route('http://local.test/**', serve); pg.goto('http://local.test/export.html'); pg.wait_for_function('window.exportReady===true', timeout=120000)
    for h in heroes:
        r = pg.evaluate(f'window.exportHero("{h}")'); d = os.path.join(OUT, h); os.makedirs(d, exist_ok=True)
        open(f'{d}/scene.glb', 'wb').write(base64.b64decode(r['scene']))
        for k, s in enumerate(r['steps']): open(f'{d}/step{k:02d}.glb', 'wb').write(base64.b64decode(s))
        json.dump(r['cam'], open(f'{d}/camera.json', 'w'))
        open(f'{d}/fx.png', 'wb').write(base64.b64decode(r['fx']))
        print(h, len(r['steps']), 'steps', sum(os.path.getsize(os.path.join(d, f)) for f in os.listdir(d)) // 1024, 'KB', errs[-2:], flush=True); errs.clear()
    b.close()

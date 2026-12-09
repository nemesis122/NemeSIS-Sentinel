import sys, os, time
from playwright.sync_api import sync_playwright
names = sys.argv[1].split(','); dpr = sys.argv[2]; out = sys.argv[3]; n = int(sys.argv[4]); fps = 30
with sync_playwright() as pw:
    b = pw.chromium.launch(args=['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'])
    for nm in names:
        d = f'{out}/{nm}'; os.makedirs(d, exist_ok=True)
        w, h = (380, 1080) if nm.startswith('sb-') else (720, 560)
        pg = b.new_page(viewport={'width': w, 'height': h}, device_scale_factor=float(dpr))
        pg.goto(f'http://127.0.0.1:8765/index.html?s={nm}&dpr={dpr}'); pg.wait_for_function('window.ready===true', timeout=180000)
        t0 = time.time()
        for i in range(n):
            f = f'{d}/{i:04d}.png'
            if os.path.exists(f): continue
            pg.evaluate(f'draw({1.0 + i / fps})'); pg.screenshot(path=f)
        print(nm, 'done %.0fs' % (time.time() - t0), flush=True); pg.close()
    b.close()

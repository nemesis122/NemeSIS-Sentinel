import sys, time, os
from playwright.sync_api import sync_playwright
names = sys.argv[1].split(','); dpr = sys.argv[2] if len(sys.argv) > 2 else '2'; out = sys.argv[3] if len(sys.argv) > 3 else 'out'
os.makedirs(out, exist_ok=True)
with sync_playwright() as pw:
    b = pw.chromium.launch(args=['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'])
    for n in names:
        w, h = (380, 1080) if n.startswith('sb-') else (720, 560)
        pg = b.new_page(viewport={'width': w, 'height': h}, device_scale_factor=float(dpr))
        errs = []; pg.on('pageerror', lambda e: errs.append(str(e))); pg.on('console', lambda m: m.type in ('error', 'warning') and errs.append(m.text[:300]))
        t0 = time.time(); pg.goto(f'http://127.0.0.1:8765/index.html?s={n}&dpr={dpr}')
        try: pg.wait_for_function('window.ready===true', timeout=180000)
        except Exception as e: print(n, 'timeout', errs[:5]); pg.close(); continue
        t1 = time.time(); pg.evaluate('draw(2.0)'); pg.evaluate('draw(2.1)'); t2 = time.time()
        pg.screenshot(path=f'{out}/{n}.png'); print(n, 'load %.1fs 2 frames %.1fs' % (t1 - t0, t2 - t1), errs[:4]); pg.close()
    b.close()

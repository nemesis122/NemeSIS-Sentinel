# Packs the wide scene renders (tesla_real.py, crucible_real.py; <id>-<temp>-<level>-<phase>.png, see scenes.ps1)
# into src/Vitra.Render/Scenes/*.webp: a soft bloom on what glows, and edges that fade out, so the dark room
# melts into the card instead of sitting in it as a black box.
#   python3 scenes_pack.py <render dir> <repo root>
import sys, os, glob, numpy as np, cv2
src, repo = sys.argv[1], sys.argv[2]
dst = os.path.join(repo, 'src', 'Vitra.Render', 'Scenes'); os.makedirs(dst, exist_ok=True)
alpha = None
files = sorted(glob.glob(os.path.join(src, '[0-9]*-*-*-*.png')))
for f in files:
    im = cv2.imread(f, cv2.IMREAD_COLOR).astype(np.float32)
    h, w = im.shape[:2]
    hot = np.clip(im - 200, 0, 255) * 2.2
    im = np.clip(im + sum(cv2.GaussianBlur(hot, (0, 0), s) * k for s, k in ((3, .35), (9, .2), (22, .1))), 0, 255)
    if alpha is None:
        y, x = np.mgrid[0:h, 0:w].astype(np.float32)
        def ramp(d, n): t = np.clip(d / n, 0, 1); return t * t * (3 - 2 * t)
        alpha = ramp(np.minimum(x, w - 1 - x), 46) * ramp(y, 34) * ramp(h - 1 - y, 22)
    out = np.dstack([im, alpha * 255]).astype(np.uint8)
    cv2.imwrite(os.path.join(dst, os.path.basename(f)[:-4] + '.webp'), out, [cv2.IMWRITE_WEBP_QUALITY, 90])
print('packed', len(files), 'frames')

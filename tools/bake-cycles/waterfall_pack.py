# Packs the 112 waterfall renders (waterfall_scene.py, 7 load levels x 16 loop frames, named 0..111.png)
# into src/Vitra.Render/Instruments/18-<n>.webp with a soft bloom on the glowing water.
#   python3 waterfall_pack.py <render dir> <repo root>
import sys, os
from PIL import Image, ImageFilter, ImageChops
src, repo = sys.argv[1], sys.argv[2]
dst = os.path.join(repo, 'src', 'Vitra.Render', 'Instruments')
for n in range(112):
    im = Image.open(os.path.join(src, f'{n}.png')).convert('RGB')
    hot = im.point(lambda v: max(0, v - 190) * 2).filter(ImageFilter.GaussianBlur(12))
    ImageChops.add(im, hot.point(lambda v: int(v * .45))).save(os.path.join(dst, f'18-{n}.webp'), quality=90, method=6)
print('packed 112 frames')

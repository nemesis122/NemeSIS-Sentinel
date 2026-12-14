"""Bake the local hardware designs into transparent cyclic WebP frames."""
import os
import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
from hardware_preview_models import Studio, configure_device


ORIGINALS = {'rack': 'rack', 'heatpipe': 'heatpipe', 'fiber-switch': 'switch'}
ADDITIONS = ('server-psu', 'hot-swap-ssd', 'hard-drive', 'radial-blower', 'vapor-chamber',
             'fiber-patch', 'gpu-vrm', 'ram-bank', 'server-coolant', 'wafer-prober')


def bake(name):
    if name in ORIGINALS:
        key = ORIGINALS[name]
        studio = Studio(key)
        studio.move_camera(37 / 24)
        pose = getattr(studio, key)()
    else:
        from hardware_concept_models import HardwareConcept
        studio = HardwareConcept(name)
        pose = getattr(studio, name.replace('-', '_'))()

    scene = studio.scene
    configure_device(scene)
    scene.render.image_settings.file_format = 'WEBP'
    scene.render.image_settings.color_mode = 'RGBA'
    scene.render.image_settings.quality = 86
    count = 24 if name in ('rack','server-psu','hard-drive','radial-blower') else 16
    pieces = os.getenv('HARDWARE_FRAMES')
    phases = [int(f) for f in pieces.split(',')] if pieces else range(count)
    folder = Path(os.environ['MECH_OUT']) / name
    folder.mkdir(parents=True, exist_ok=True)
    for level in (0, 1):
        for frame in phases:
            target = folder / f'{level}-{frame:02}.webp'
            if target.exists() and target.stat().st_size > 1000:
                continue
            pose(frame / count, level)
            bpy.context.view_layer.update()
            scene.render.filepath = str(target)
            bpy.ops.render.render(write_still=True)
            print(f'HARDWARE READY {name}/{target.name}', flush=True)


for design in os.getenv('HARDWARE_MODELS', ','.join((*ORIGINALS, *ADDITIONS))).split(','):
    bake(design)

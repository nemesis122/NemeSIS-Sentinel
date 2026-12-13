# bake-cycles: path-traced real 3D designs

The designs Bourdon Gauge, Ring Thermometer, Attitude Indicator, Stirling Engine, Jet Turbine, Hard Drive and Retro CRT are
rendered with Blender Cycles (path tracing, studio HDRI, denoised) instead of three.js (`tools/bake3d`). The app does not
render 3D: it puts baked layers together and moves the moving parts in the picture plane, see `BPart` in
`src/Vitra.Render/Baked.cs`.

## Steps

1. `pip install bpy` (Blender as a Python module, 5.x, Python 3.13) and Pillow.
2. `./layers.sh` renders every layer into `out/` (about a minute each on a CPU, 24 layers).
   Each layer is a 760 x 2160 sidebar picture, only the hero box is rendered; a json next to it holds the pivots of the
   moving parts in picture pixels.
3. `python3 pack.py out <empty sidebar png>` writes `src/Vitra.Render/Baked/<hero>/` (base.webp, part pictures, glass.webp,
   manifest.json). The empty sidebar picture is the bake3d render of `x3-empty`, so the base has the panel background.
4. Run all checks (see AGENTS.md).

## Layers

- `base`: everything that stands still. `still`: the same seen through its glass, used when parts sit under glass.
- `front`: glass and solid bits in front of the parts (rendered with the base as holdout).
- one layer per moving part (`needle`, `scale`, `mercury`, `ball`, `wheel`, `flame`, `fan`, `platter`, `arm`, `led`), rendered
  in its rest pose with the base as holdout.

## Part kinds (manifest `parts`)

spin (turns at a steady pace), turn (needle on the temperature), arc (mercury revealed round a ring), sway (horizon banks
with the load), flame (grows with the temperature), seek (drive arm hopping between tracks), blink (LED), screen (live CRT
picture), over (solid bits in front of the parts).

Parts only move in the picture plane: a part that would turn in depth (a globe, a gimbal) can not be done with layers.

## Licences

`hdri/studio.exr` is a CC0 studio HDRI (from the @pmndrs/assets package). The textures in `textures/` are drawn for
this project.

For the four additional Mechanics designs, set MECH_OUT to a writable absolute path.
Create frames and masks directories within it. Run the following from the repository root.

    blender -b --factory-startup --python-exit-code 1 -P tools/bake-cycles/mechanics_instruments.py
    blender -b --factory-startup --python-exit-code 1 -P tools/bake-cycles/mechanics_alpine.py
    dotnet run -c Release --project tools/Vitra.Mechanics -- --instruments <MECH_OUT>

The pump and rotary evaporator bake 48 frames with matching fluid masks.
The governor and waterfall bake 32 phase frames at each of seven load levels.

To bake the eight workshop instruments, set MECH_OUT to a writable absolute output path, then run these commands from the repository root.

    blender -b --factory-startup --python-exit-code 1 -P tools/bake-cycles/mechanics_workshop.py
    dotnet run -c Release --project tools/Vitra.Mechanics -- --workshop <MECH_OUT>

The frames for each load level are contiguous. The order, frame counts and the geometry per load level must match InstrumentFrames.cs.

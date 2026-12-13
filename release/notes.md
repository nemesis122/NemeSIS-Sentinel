**Real Light** – 52 new designs, among them the first seven designs rendered with real light: path traced in Blender Cycles, with real glass, chrome, brass and shadows – and every part still moves with your values. NemeSIS Sentinel now has **263 designs**.

![Real Light – the seven path-traced designs](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/main/docs/images/real-light.jpg)

## What's new

- **7 path-traced designs** (group *Real 3D*): Bourdon Gauge, Ring Thermometer, Attitude Indicator, Stirling Engine, Jet Turbine, Hard Drive and Retro CRT. Rendered ray by ray in Blender Cycles with a studio HDRI – and alive in the sidebar:
  - the gauge needle points at the real temperature and trembles under load
  - the mercury runs round the ring thermometer, the scale turns slowly
  - the artificial horizon banks and pitches with the load
  - the Stirling wheel turns, its flame grows with the heat
  - the jet turbine spins and throws sparks at full load
  - the hard drive platter spins, the arm seeks between tracks, the LED flickers with the load
  - the CRT shows a live picture: temperature, load bar, scanlines – and turns red when it gets hot
  - the values stand free under the pieces; the ring thermometer shows its value on a glowing glass centre
- **45 new Luxury 3D designs** – among them Liquid Metal Glass, Brass Gyro Tank, Pilot Watch, Gold Medal, Mercury Vortex, LN2 Dewar, Crystal Ball, Molten Gold, Obsidian Fountain, Kintsugi Monolith, Chrome Tap, Wave Machine, Glass Pyramid, Diamond Vessel and Coolant Pump.

![New Luxury 3D designs](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/main/docs/images/luxury-new.jpg)

- **Comet orbits** – a chrome comet circles the pieces of more designs, floating pads glow under them.
- **Liquid metal** – liquid-metal rings and plates at the foot of the real 3D pieces.
- **Living waves** – the liquid in every glass follows the load, sloshes when a value jumps and catches the light on its crest.
- **Real liquid** – caustic light, meniscus, depth and bubbles that burst at the surface.
- **Drive glass redrawn** – the drives in the real 3D lower part are now real glasses: chrome cap and base, round-bottom liquid, a ring of light.

![Drive glass – old and new](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/main/docs/images/drive-glass.jpg)

- **Calm by default** – the *Calm* animation tempo and a 2 s sensor update are the new defaults; the sensor update can now also be set to 3 s or 5 s.
- **Smoother** – values glide on springs, 60 pictures a second, brighter instruments, soft heat haze; steam never covers the heading.
- **Two rounds of design polish** – a soft shadow behind the big numbers, floor reflections, readable texts in the bars, foot rings at every size and many fixes.
- The *ink* smart effect is gone.

## Start

1. Download **NemeSIS-Sentinel-1.3.0-Real-Light.zip**, unzip, double-click **NemeSIS Sentinel.exe** (portable, no installation). Settings from earlier versions are kept.
2. On the first start Windows asks once to run Sentinel as administrator. For all temperatures click *Install the PawnIO driver*.
3. To look around without sensors: `"NemeSIS Sentinel.exe" --demo`

Windows 10/11 x64.

## Tested

23 unit tests · layout check of all 263 designs on 5 PCs, at every edge, full screen and Essentials · settings window check · the moving parts of the path-traced designs checked frame by frame in the sidebar renderer.

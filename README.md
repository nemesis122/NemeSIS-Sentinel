## Local 1.3.10 build · Mechanics

Mechanics uses the standard Designs group filter and Sweep on design change. Only the Mechanics sparks omit the bottom glow.

The 294 designs include 68 Real 3D entries and 31 NemeSIS Mechanics entries. Ten animated mechanical models replace the experimental 1.3.1 artwork. Open NemeSIS Mechanics and select Piston Compressor, Spur Gearbox, Pumpjack, Reel to Reel, Belt Drive, Desk Fan, Steam Engine, V Twin, Marine Propeller or Metronome.

Five further designs are Vortex Column, Tidal Globe, Chrome Pendulum, Regatta Chronograph and Cardan Gyroscope. Water and dial movements are illustrative loops, with speed linked to load.

Gear Pump, Centrifugal Governor, Rotary Evaporator and Alpine Lake & Waterfall use separate Cycles renders. The governor opens as load rises. The waterfall widens and keeps its natural colour. The pump and evaporator use a separate mask to colour only their fluid.

The latest eight models are Differential, Scotch Yoke Compressor, Magnetic Stirrer, Butterfly Valve, Bourdon Gauge, Glass Hydrometer, Eddy Current Brake and Satellite Reaction Wheel. Their motion follows the standard load and design-change sweep.

The 31 Mechanics designs use a higher base speed at light load, with calmer movement for pendulums and instruments. The Blender loops for the newer models contain 28 to 48 poses. The Bourdon gauge uses 25 pressure positions. Full-load playback speed and the standard design-change sweep are unchanged.

Silver Dial, Brass Drum Counter, Orbit Sphere and Moonlit Spillway are additional models with live readings and the standard sweep. The Magnetic Stirrer and Glass Hydrometer use temperature-dependent fluid masks.

The Windows build embeds the Blender frames as transparent WebP images. The CPU and GPU clocks follow their respective loads. Hero motion controls playback. CPU and GPU temperatures appear directly below the models, without auxiliary glass tanks. No Blender installation is needed to run the app.

The local assets are included. To rebuild just the animations, set MECH_OUT to an absolute output directory with a frames subdirectory and MECH_IDS to 0123456789ABCDE. From the repository root run Blender 4.5 LTS in background mode with --factory-startup --python-exit-code 1 -P tools/bake-cycles/mechanics.py. Then run dotnet run -c Release --project tools/Vitra.Mechanics -- <frames-directory>. Rendering is CPU based. Blender files include the packed studio environment credited in tools/bake-cycles/README.md.

## Original 1.3.0 documentation

# NemeSIS Sentinel Sidebar

**Your hardware, in glass and light.** A hardware-monitor sidebar for Windows with 263 designs in 8 groups – Luxury 3D, All values, Glass tech, Aurora Glass, real 3D, NemeSIS originals, Lumen classics and glass shapes – hero motion, 3D effects, smart effects, Essentials, a phone view, warnings and an overheat alarm. One portable exe, no installation.

![NemeSIS Sentinel](docs/images/banner.png)

![Real Light](docs/images/real-light.jpg)

**Download:** [Releases](https://github.com/nemesis122/NemeSIS-Sentinel/releases) → `NemeSIS-Sentinel-1.4.0-Path-Traced.zip`

## Features

- **Path traced** – 64 of the 68 real 3D designs are rendered with real light in Blender Cycles: real glass that refracts, polished copper, chrome and gold with studio highlights, soft shadows. The liquids, fans and glows still move with your values.
- **Moving path-traced pieces** – Bourdon Gauge, Ring Thermometer, Attitude Indicator, Stirling Engine, Jet Turbine, Hard Drive and Retro CRT, rendered with real light in Blender Cycles; needle, mercury, horizon, wheel, flame, turbine, drive arm and CRT picture move with your values.
- **Living waves and real liquid** – the liquid follows the load, sloshes on jumps, with caustics, meniscus and bursting bubbles; comet orbits and liquid-metal rings on the real 3D pieces.
- **263 designs in 8 groups** – 81 Luxury 3D (metal, gold, crystal, and glass full of liquid), 40 All values, 12 Glass tech, 9 Aurora Glass, 68 real 3D (64 of them path traced), 11 NemeSIS originals, 15 Lumen classics, 27 glass shapes. Group buttons, a live preview for every design, search and favourites.
- **3D effects** – luxury designs float, tilt and wobble, comets run on orbit rings, sparks fly, every liquid glows softly; each with its own switch.
- **Essentials** – only the key values, really large.
- **Phone view** – under *Extras*: scan the QR code and the sidebar runs live in your phone's browser over your own Wi-Fi, up to 30 pictures a second, with the overheat alarm on the phone (off until you switch it on).
- **Soft design change**, a **sweep to full scale** after every design change and a **full screen dashboard**.
- **Hero motion** – 48 designs move their own way: waves in the glasses, boiling flasks, a vortex in the pump, coolant flowing through tubes, LN2 fog spilling over the rim, frost creeping up the dewar … live with the real values.
- **Smart effects** – short effects when something happens: the liquid sloshes when a value jumps, a ring of light runs up on a load spike, cold glasses freeze over, the liquid boils over at the alarm limit, the glasses are poured full at start, downloads drop into the drive glass; plus heat shimmer, caustic light and bubbles by load. One effect per glass at a time, each one switchable.
- **14 NemeSIS originals** – thermometers, oscilloscope, energy blades, car dashboard, aurora, fireflies, rain window, Jacob's ladder, waterfall, spectrum ring, galaxy, storm, liquid orb and ocean.
- **PawnIO driver** – when it is missing, a button in the sidebar downloads the official signed installer and opens it; Sentinel restarts by itself afterwards.
- **Backgrounds** – 16 background colours and 9 live backgrounds (ocean, aurora, stars, rain, lava, particles, matrix, clouds, sunset) that react to load and temperature.
- **15 Lumen classics** – the favourite designs from Lumen: Tube Equalizer, Hex Crystal Tubes, Liquid Glass, Glass Tubes, Hologram Pads and Towers, Isometric Core Red, Isometric Flow, Lava Lamp, Prism Gold, Potion Bottles, Glass Spheres, Coolant Loop Classic, Crystal Prisms and Liquid Metal.
- **Live effects that fit the design** – liquids slosh when a value jumps, steam rises from about 72 °C, glass frosts over below 35 °C, sparks fly from 88 % load. Designs without liquid get their own: glowing fan blades, flickering nixies, red plasma, pulsing speakers, melting icebergs … Every effect can be switched off.
- **Red warnings** – values, bars and liquids glide to red from 85 °C or 95 % load (adjustable).
- **Overheat alarm** – CPU or GPU at 95 °C for 10 s: red frame, a notice in the corner of the monitor and the Windows warning sound (adjustable).
- **Layouts** – right, left, top or bottom; bars with 1–3 rows; a wide sidebar with two columns (CPU left, GPU right).
- **Lower part** – Auto, Glass, RGB, real 3D or Standard.
- **Colours** – value and label colours, colourful or NemeSIS gold/blue, optional colour by temperature (cold blue → hot red).
- **Sensors** – LibreHardwareMonitor + OpenHardwareMonitor merged, optional AIDA64 or HWiNFO. CPU, GPU (incl. second GPU and iGPU), fans, board, RAM, drives, network – every sensor switchable.
- Hide in full screen, opacity, always on top, reserve space, start with Windows (as administrator, without a UAC prompt).

![Liquid Luxury](docs/images/liquid-luxury.png)

![New designs](docs/images/new-designs.png)

![Essentials and phone view](docs/images/essentials-phone.png)

![Lumen classics](docs/images/lumen-classics.png)

![Live backgrounds](docs/images/live-backgrounds.png)

![Background colours](docs/images/background-colours.png)

![All designs](docs/images/designs.png)

![Hero motion](docs/images/hero-motion.png)

![Smart effects](docs/images/smart-effects.png)

![Effects](docs/images/effects.png)

![Warnings, alarm and wide sidebar](docs/images/warnings-wide.png)

## Settings

| | |
|---|---|
| ![Designs](docs/images/settings-designs.png) | ![Position & Layout](docs/images/settings-position.png) |
| ![Sensors](docs/images/settings-sensors.png) | ![Colours](docs/images/settings-colours.png) |
| ![Warnings](docs/images/settings-warnings.png) | ![Animation](docs/images/settings-animation.png) |

Open the settings by clicking the logo at the top of the sidebar, by right-clicking the sidebar, or with the NemeSIS icon in the tray.

## Start

1. Unzip and double-click **`NemeSIS Sentinel.exe`** (portable; settings are saved as `sentinel-settings.json` next to the exe).
2. On the first start Windows asks once to run Sentinel as administrator; after that it starts as administrator without a prompt (*Always as administrator*, a Windows scheduled task). If values are missing, click *Start as administrator* in the sidebar. For all temperatures install the PawnIO driver: click *Install the PawnIO driver* in the sidebar or in the settings ([pawnio.eu](https://pawnio.eu)).
3. Without sensors, or just to look around: `"NemeSIS Sentinel.exe" --demo`

Windows 10/11, x64.

## Build from source

.NET 8 SDK:

```
dotnet publish src/Vitra.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true
```

The 3D designs are rendered ahead of time with three.js (`tools/bake3d`) or path traced with Blender Cycles (`tools/bake-cycles`) into layers that ship inside the exe; the app puts them together live and draws everything that depends on a value on top. Tests: `dotnet test tests/Vitra.Tests`; layout check of every design: `tools/Vitra.Shots --all`.

## License

MIT © NemeSIS – see [LICENSE](LICENSE). Third-party licenses in [licenses/](licenses/).

*a NemeSIS production*

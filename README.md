# NemeSIS Sentinel Sidebar

**Your hardware, in glass and light.** A hardware-monitor sidebar for Windows with 108 designs – 64 of them in real 3D glass, water and light, 15 Lumen classics – live effects, warnings and an overheat alarm. One portable exe, no installation.

![Lumen classics](docs/images/lumen-classics.png)

![Live backgrounds](docs/images/live-backgrounds.png)

![Background colours](docs/images/background-colours.png)

![NemeSIS Sentinel](docs/images/banner.png)

**Download:** [Releases](https://github.com/nemesis122/NemeSIS-Sentinel/releases) → `NemeSIS-Sentinel-1.0.0-First-Light.zip`

## Features

- **108 designs, 64 in real 3D** – glass cylinders, reservoirs, flasks, tubes, crystals, cooling towers, server racks, waterblocks, nixie tubes and more. Search and favourites in the design grid.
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

![All designs](docs/images/designs.png)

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
2. On the first start Windows asks once to run Sentinel as administrator; after that it starts as administrator without a prompt (*Always as administrator*, a Windows scheduled task). If values are missing, click *Start as administrator* in the sidebar. For all temperatures install the PawnIO driver ([pawnio.eu](https://pawnio.eu)).
3. Without sensors, or just to look around: `"NemeSIS Sentinel.exe" --demo`

Windows 10/11, x64.

## Build from source

.NET 8 SDK:

```
dotnet publish src/Vitra.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true
```

The 3D designs are rendered ahead of time with three.js (`tools/bake3d`) into layers that ship inside the exe; the app puts them together live and draws everything that depends on a value on top. Tests: `dotnet test tests/Vitra.Tests`; layout check of every design: `tools/Vitra.Shots --all`.

## License

MIT © NemeSIS – see [LICENSE](LICENSE). Third-party licenses in [licenses/](licenses/).

*a NemeSIS production*

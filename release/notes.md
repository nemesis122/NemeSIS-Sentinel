**Your hardware, in glass and light.** The first release of NemeSIS Sentinel – the successor of Lumen, rebuilt from scratch.

![NemeSIS Sentinel](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/main/docs/images/banner.png)

## Trailer

https://github.com/user-attachments/assets/0cb1f762-e3e1-4ec6-bf02-e4b3e54a6905

## What's inside

- **108 designs, 64 in real 3D** – glass cylinders, reservoirs, flasks, tubes, crystals, cooling towers, server racks, waterblocks, nixie tubes and more, with search and favourites.
- **15 Lumen classics** – the favourites from Lumen: Tube Equalizer, Hex Crystal Tubes, Liquid Glass, Glass Tubes, Hologram Pads and Towers, Isometric Core Red, Isometric Flow, Lava Lamp, Prism Gold, Potion Bottles, Glass Spheres, Coolant Loop Classic, Crystal Prisms and Liquid Metal.
- **Backgrounds** – 16 background colours and 9 live backgrounds (ocean, aurora, stars, rain, lava, particles, matrix, clouds, sunset) that react to load and temperature; opacity from 0 to 100 %.
- **Live effects that fit each design** – slosh when a value jumps, steam from about 72 °C, frost below 35 °C, sparks from 88 % load; designs without liquid get their own (glowing fan blades, flickering nixies, red plasma, shock rings, melting iceberg …). Main switch plus one switch per effect.
- **Red warnings** from 85 °C / 95 % load and an **overheat alarm** (CPU or GPU at 95 °C for 10 s → red frame, notice in the corner, warning sound). All limits adjustable.
- **Wide sidebar with two columns** (CPU left, GPU right), or right / left / top / bottom with 1–3 rows.
- **Lower part** Auto, Glass, RGB, real 3D or Standard; colourful or NemeSIS gold/blue; optional colour by temperature.
- **Sensors**: LibreHardwareMonitor + OpenHardwareMonitor merged, optional AIDA64 or HWiNFO; every sensor switchable.

![Lumen classics](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/main/docs/images/lumen-classics.png)

![Live backgrounds](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/main/docs/images/live-backgrounds.png)

![Background colours](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/main/docs/images/background-colours.png)

![All designs](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/main/docs/images/designs.png)

![Effects](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/main/docs/images/effects.png)

![Warnings, alarm and wide sidebar](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/main/docs/images/warnings-wide.png)

## Start

1. Download **NemeSIS-Sentinel-1.0.0-First-Light.zip**, unzip, double-click **NemeSIS Sentinel.exe** (portable, no installation).
2. On the first start Windows asks once to run Sentinel as administrator; after that it starts as administrator without a prompt. If values are missing, click *Start as administrator* in the sidebar. For all temperatures install the PawnIO driver (pawnio.eu).
3. To look around without sensors: `"NemeSIS Sentinel.exe" --demo`

Windows 10/11 x64.

## Tested

20 unit tests · layout check of all 108 designs on 5 demo PCs, sidebar and bar, one and two columns, every lower part, with and without the administrator button – 0 problems · extreme values (0–100 °C, missing sensors, both colour modes, alarm) – 0 errors.

*a NemeSIS production*


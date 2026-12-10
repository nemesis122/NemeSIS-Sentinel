**Living Glass** – the glasses come alive. NemeSIS Sentinel 1.1.0 brings 39 new designs, its own motion for 48 designs, 10 smart effects and a one-click PawnIO install.

![NemeSIS Sentinel](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/main/docs/images/banner.png)

## What's new

- **147 designs, 89 in real 3D** – 25 new real-3D hardware designs: mainboard, glass backplate GPU, liquid RAM, heat pipe tower, pump impeller, radiator loop, Peltier plate, LN2 pot, CPU die, liquid fans, vapor chamber, capacitor bank, GPU core + HBM, water chiller, power phases, hologram fan, dekatron tubes, dry ice box, cryo dewar, phase-change cooler, LN2 pour, cryo chamber, twin LN2 pots, ice bath and cryo tanks.
- **14 NemeSIS originals** – thermometers, oscilloscope, energy blades, car dashboard, aurora ribbons, firefly jars, rain window, Jacob's ladder, waterfall, spectrum ring, spiral galaxy, storm cloud, liquid orb and ocean.
- **Hero motion** – 48 designs move their own way: waves in the glasses, boiling flasks, a vortex in the pump, coolant pulsing through tubes, LN2 fog spilling over the rim, frost creeping up the dewar, rain rings on the mountain lake, steam from the cooling towers … all live: waves follow the real level, boiling and steam grow with the temperature, flow gets faster with the load.
- **10 smart effects** – short effects when something happens, one per glass at a time:
  - *Liquid physics* – a value jumps: the liquid sloshes and splashes.
  - *Energy pulse* – a load spike: a ring of light runs up the liquid.
  - *Ink drop* – the temperature changes by 5 °C or more: the new colour spreads like ink.
  - *Freeze* – below 32 °C the liquid slowly freezes over.
  - *Boil-over* – at the alarm limit the liquid foams up and spills over.
  - *Boot fill* – at start the glasses are poured full.
  - *Download drops* – while downloading, drops fall into the drive glass.
  - *Heat shimmer*, *caustic light* and *bubbles by load* follow the values quietly.
- **PawnIO with one click** – when the driver is missing, a button in the sidebar and in the settings downloads the official signed installer from GitHub, checks its signature and opens it; Sentinel restarts by itself afterwards. The button can be hidden. WinRing0 is not used anywhere.
- **Settings** – new switches under *Animation*: *Hero motion* and *Smart effects* with one switch per effect. All earlier effects stay as they were.

![Hero motion](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/main/docs/images/hero-motion.png)

![Smart effects](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/main/docs/images/smart-effects.png)

![All designs](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/main/docs/images/designs.png)

## Start

1. Download **NemeSIS-Sentinel-1.1.0-Living-Glass.zip**, unzip, double-click **NemeSIS Sentinel.exe** (portable, no installation). Settings from 1.0.0 are kept.
2. On the first start Windows asks once to run Sentinel as administrator; after that it starts as administrator without a prompt. If values are missing, click *Start as administrator* in the sidebar. For all temperatures click *Install the PawnIO driver*.
3. To look around without sensors: `"NemeSIS Sentinel.exe" --demo`

Windows 10/11 x64.

## Tested

20 unit tests · layout check of all 147 designs on 5 demo PCs, sidebar and bar, one and two columns, every lower part, with and without the administrator and PawnIO buttons – 0 problems · hero motion and smart effects cost about 1–2 ms a frame (heat shimmer 4–8 ms, only above 80 °C).

*a NemeSIS production*

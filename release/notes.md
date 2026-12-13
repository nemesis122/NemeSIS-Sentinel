**Mechanics** – a new group of 31 animated machines and instruments, rendered in Blender and running live with your values.

![NemeSIS Mechanics](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/main/docs/images/mechanics.jpg)

## What's new

- **NemeSIS Mechanics – 31 designs** (Settings → Designs → NemeSIS Mechanics): Piston Compressor, Spur Gearbox, Pumpjack, Reel to Reel, Belt Drive, Desk Fan, Steam Engine, V Twin, Marine Propeller, Metronome, Vortex Column, Tidal Globe, Chrome Pendulum, Regatta Chronograph, Cardan Gyroscope, Gear Pump, Centrifugal Governor, Rotary Evaporator, a new 3D waterfall, Differential, Scotch Yoke Compressor, Magnetic Stirrer, Butterfly Valve, Open Bourdon Gauge, Glass Hydrometer, Eddy Current Brake, Satellite Reaction Wheel, Silver Dial, Brass Drum Counter, Orbit Sphere and Moonlit Spillway.
  - **Motion follows the load** – engines and fans speed up, the governor's balls fly outwards at full load and come back.
  - **Liquids show the temperature** – in the gear pump, rotary evaporator, magnetic stirrer and glass hydrometer only the liquid turns from cold blue to hot red; glass and metal keep their colour.
  - **Waterfalls widen under load** – the 3D waterfall (granite, glowing fall, mirroring pool) and Moonlit Spillway open up smoothly and keep their natural water colour.
  - **Live readings** – Silver Dial, Brass Drum Counter, Orbit Sphere and Moonlit Spillway show temperature and load right in the model.
  - The standard **sweep on design change** runs to 99 °C and back, as with every other design.
- Still in: the 64 path-traced real 3D designs from 1.4.0.

## Start

1. Download **NemeSIS-Sentinel-1.5.0-Mechanics.zip**, unzip, double-click **NemeSIS Sentinel.exe** (portable, no installation). Settings and favourites from earlier versions are kept.
2. On the first start Windows asks once to run Sentinel as administrator. For all temperatures click *Install the PawnIO driver*.
3. To look around without sensors: `"NemeSIS Sentinel.exe" --demo`

Windows 10/11 x64.

## Tested

26 unit tests · layout check of all 294 designs on 5 PCs, at every edge, full screen and Essentials · settings window check · all 2945 Mechanics pictures and masks load · cold and hot liquids, live readings and the sweep checked for all 31 Mechanics · every animation loop checked for jumps.

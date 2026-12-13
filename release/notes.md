**Ultimate** – text never sits on the model any more. Labels and values move into their own glass strips, and two new path-traced Mechanics join the group: a Tesla coil and a molten-metal crucible.

![Ultimate](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/main/docs/images/clear-view.jpg)

## What's new

- **Text in its own strips** (Settings → Sensors → *Text in own strips*, on by default) – on 164 designs in Real 3D, Luxury 3D and NemeSIS Mechanics, CPU and GPU with their temperature sit in a strip on top, the hardware names in a strip below, and the model gets the whole space in between. Designs whose model would reach into a strip keep their old layout.
  - **Glass strips with a metal edge** – gold for Luxury 3D, brass for Mechanics, chrome for Real 3D, with a slow gleam running along the edge every few seconds.
  - **Short hardware names** – "Ryzen 9 7950X", "RTX 4080": larger and easier to read.
  - **Red pulse** – just before the overheat alarm the top strip glows and pulses red.
- **Tesla Coil** (NemeSIS Mechanics) – one wide path-traced scene, CPU arcs on the left, GPU arcs on the right; more load, more and longer lightning, the colour shifts with the temperature.
- **Molten Crucible** (NemeSIS Mechanics) – two graphite crucibles tilt with the load and pour glowing metal above 20 %; the melt glows hotter with the temperature. Now 33 Mechanics and 296 designs.
- **Taskbar icon** – the NemeSIS coin shows in the taskbar again.
- **Settings** – the redundant *Sidebar / bar* tile on the layout page is gone.

## Start

1. Download **NemeSIS-Sentinel-1.6.0-Ultimate.zip**, unzip, double-click **NemeSIS Sentinel.exe** (portable, no installation). Settings and favourites from earlier versions are kept.
2. On the first start Windows asks once to run Sentinel as administrator. For all temperatures click *Install the PawnIO driver*.
3. To look around without sensors: `"NemeSIS Sentinel.exe" --demo`

Windows 10/11 x64.

## Tested

26 unit tests · layout check of all 296 designs on 5 PCs, at every edge, full screen and Essentials · settings window check · every design with text strips checked by eye.

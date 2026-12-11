**Liquid Luxury** – metal, gold, crystal and glass full of liquid. NemeSIS Sentinel 1.2.0 brings 211 designs, new 3D effects, Essentials, a phone view and a design picker in groups.

![Liquid Luxury](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/main/docs/images/liquid-luxury.png)

## What's new

- **211 designs** (147 before), sorted into 8 groups:
  - **Luxury 3D (36)** – chronograph, Hi-Fi VU meters, carbon cockpit, machined knobs, obsidian monoliths, art deco, cut gems, turbines, heatsink towers, brass counter, chrome spheres, gyroscope, tourbillon, vault door, gold bullion, rose gold rings, pistons, crystal cluster, katana, camera lens, carbon brakes, speaker cones, turntable, split-flap, coin stacks, Newton's cradle, forge, titanium exhausts, die, astrolabe, titanium honeycomb, throttle levers – and four with liquid: **Liquid Orbs, Liquid Gyroscope, Crystal Decanters, Steel Reactors**.
  - **All values (40)** – every value of a part in one design.
  - **Glass tech (12)** and **Aurora Glass (9)** – liquid in technical tubes.
  - Real 3D (61), NemeSIS originals (11), Lumen classics (15), glass shapes (27).
- **New effects** – *3D motion* (luxury designs float, tilt and wobble), *comets* on orbit rings, *sparks*, and a *soft glow* under every liquid. Luxury designs bring matching steel, gold or carbon bars, cores and drives for the lower part; needles sweep and counters roll up when Sentinel starts; the overheat alarm shows a calm red ring and a warning sign on the part that is too hot. All calm, all with their own switch under *Animation*, and the *Speed* switch (slow → fast) applies to everything.
- **Essentials** – one switch under *Position & Layout*: the lower part shows only the key values, really large – temperature and load of CPU and GPU, memory, drives, network. One or two columns.
- **Phone view** – a new page *Extras* in the settings: switch it on and scan the QR code with your phone (same Wi-Fi) – the sidebar runs there live in the browser. No app. Off until you switch it on; it only shows the picture, nothing can be changed through it, and it answers your own network only. Windows may ask once to allow it.
- **Soft design change** – a new design melts into the old one instead of jumping (under *Animation*, can be switched off).
- **Sweep on design change** – after a design change the big graphic at the top swings to full scale and back in about a second, like a dashboard self-test (under *Animation*, can be switched off).
- **Design picker in groups** – a button per group with the number of designs, a heading per group, a live preview for every design, a *NEW* mark on the new ones; search works inside a group.
- **Full screen dashboard** – the whole monitor, design in the middle or on the left, all values large, columns flush.
- **Fans, iGPU and names** – fans sit in the CPU and GPU sections, a stopped fan shows 0, the integrated graphics get their own panel with bars, hardware names can be switched off, Black (OLED) is the standard background.

![New designs](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/main/docs/images/new-designs.png)

![Essentials and phone view](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/main/docs/images/essentials-phone.png)

![Design groups](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/main/docs/images/settings-designs.png)

![Animation](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/main/docs/images/settings-animation.png)

## Start

1. Download **NemeSIS-Sentinel-1.2.0-Liquid-Luxury.zip**, unzip, double-click **NemeSIS Sentinel.exe** (portable, no installation). Settings from 1.1.0 are kept.
2. On the first start Windows asks once to run Sentinel as administrator; after that it starts as administrator without a prompt. If values are missing, click *Start as administrator* in the sidebar. For all temperatures click *Install the PawnIO driver*.
3. To look around without sensors: `"NemeSIS Sentinel.exe" --demo`

Windows 10/11 x64.

## Tested

23 unit tests · layout check of all 211 designs on 5 demo PCs – sidebar and bar, one and two columns, every lower part, full screen, Essentials, iGPU on and the moment of full scale – 0 problems · phone view checked on this computer (page, picture, only GET, private addresses only).

*a NemeSIS production*

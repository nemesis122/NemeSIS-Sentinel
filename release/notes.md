NemeSIS Sentinel 1.7.0 adds **42 animated Glassworks sidebars**, bringing the catalogue to **371 designs**. Open **Settings → Designs → Glassworks** to see the new collection.

- See waves and bubbles in reservoirs, coolant moving through glass channels, and sensor-driven motion in turbines and fans.
- Keep NVMe read and write rates and network download and upload rates in fixed positions in their headers.
- See reflections in NVMe and network artwork even at idle. Directional pulses follow actual transfer activity.
- Enjoy the full-load sweep when switching designs. The sidebar returns to live readings after the sweep.

![Three Sentinel Glassworks designs with demonstration readings](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/v1.7.0/docs/images/glassworks-1.7.0.jpg)

[View all 42 Glassworks designs](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/v1.7.0/docs/images/glassworks-42-designs.jpg)

## Download and run

Extract the Windows x64 ZIP and run **NemeSIS Sentinel.exe**. To upgrade, close the old version and keep your existing sentinel-settings.json beside the new executable. If your folder only contains a Glassworks preview settings file, Sentinel can read it on first launch.

## License

The proprietary Glassworks additions are free for personal, noncommercial use under the bundled Glassworks Personal Use License. The existing MIT grants and third-party licenses still apply to their respective components. See [the license scope](https://github.com/nemesis122/NemeSIS-Sentinel/blob/v1.7.0/LICENSE).

## Validation

36 automated tests passed. Layout checks covered 371 designs on five demo PC profiles. Motion at zero throughput was verified separately in the NVMe and network sections of all 42 Glassworks designs at slow and fast animation speeds. The release candidate was started on Windows with both demo and live hardware readings.

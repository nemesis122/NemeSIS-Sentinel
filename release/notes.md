NemeSIS Sentinel 1.8.7 brings the water of the **NemeSIS Instrument Lab** to life everywhere and gives every Lab design its own metal.

- **Own metal for every design:** core tubes, RAM, NVMe and network lines come in chrome, brass, copper or black chrome, a different one for each Instrument Lab design. Under *Colours → Metal (Instrument Lab)* you can pick one metal for all of them, or keep *Auto*.
- **Coolant flows in RAM and NVMe:** the coolant runs visibly through the RAM tube and the U channel of the NVMe block, faster when more data moves. The NVMe coolant follows the drive temperature.
- **Living water in all 21 designs:** Triple Channel, Ring Reactor and Helix Condenser now have flowing coolant too, through the serpentine, the ring and the helix, turning from teal to red with the heat.
- **Steam and drops on the glass:** when it gets hot, the glass above the coolant steams up from inside. When it is cooler, drops of condensation run down the glass. They follow the *Steam* and *Frost* switches.
- **Wilder when hot:** the coolant lies calm when it is cool and throws rough waves at full load.
- **Your colour switches work here too:** *Colour by temperature* and *Liquid colours* (Colourful or NemeSIS gold and blue) now act on the Instrument Lab and its core tubes.
- **Tidier panels:** the heat glow, steam and sparks stay inside their own panel, and the GPU pictures are larger.

![Three NemeSIS Instrument Lab sidebars](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/v1.8.7/docs/images/living-water-1.8.7.jpg)

## Download and run

Extract the Windows x64 ZIP and run **NemeSIS Sentinel.exe**. To upgrade, close the old version and keep your existing sentinel-settings.json beside the new executable.

## License

The proprietary Glassworks and Instrument Lab additions are free for personal, noncommercial use under the bundled Glassworks Personal Use License. The existing MIT grants and third-party licenses still apply to their respective components. See [the license scope](https://github.com/nemesis122/NemeSIS-Sentinel/blob/v1.8.7/LICENSE).

## Validation

44 automated tests passed. Layout checks covered all 433 designs on five demo PC profiles in every position, fullscreen, Essentials, 300 px width and the full-load sweep, with 0 problems. The settings window, the right-click menu and the first-start welcome were checked. All 433 shipped previews match the live designs.

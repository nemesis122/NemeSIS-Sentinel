NemeSIS Sentinel 1.8.6 brings the **NemeSIS Instrument Lab**: 21 new full-sidebar designs with live water. Sentinel is also much lighter on memory.

- **NemeSIS Instrument Lab – 21 new designs:** a new group of full sidebars on pure black. Each one has its own CPU and GPU cooling instrument (reservoirs, radiators, bellows, condensers, overflow cascades), glass core tubes, a liquid-cooled RAM module, an NVMe block and two network lines. The coolant fills with the load and turns from teal to red with the temperature. Bubbles rise, the overflow designs pour, and data pulses run through the RAM, NVMe and network lines.
- **Water like the other glass designs:** at start the glass is poured full, and the coolant sloshes and splashes when a value jumps. A pulse runs up on a load spike and the coolant boils over at the alarm limit. Frost forms below 35 °C, and sparks fly from 88 % load. Every effect has its own switch, and with animation off nothing moves.
- **Clear layout:** the panels run down to the bottom edge, values are larger and never cut off (also at 300 px). Drives show as cards with read, write and fill level. The top and bottom bars are filled too.
- **Much less memory:** only the last few designs you looked at keep their pictures in memory. In our test, opening all designs one after another used about 670 MB instead of about 2.4 GB. A design you return to after a while loads its pictures again; that takes a moment and looks exactly the same.
- **Idle life switch:** the gentle hover, sheen and glints of the 30 stillest designs (new in 1.8.4) can now be switched off under *Animation*.
- **Right-click menu:** the glass of the menu is fully opaque, so no sidebar text shows through.
- **Design picker:** all preview cards have the same width and line up in columns; long names end with "…" and show in full on hover.

![Three NemeSIS Instrument Lab sidebars](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/v1.8.6/docs/images/instrument-lab-1.8.6.jpg)

## Download and run

Extract the Windows x64 ZIP and run **NemeSIS Sentinel.exe**. To upgrade, close the old version and keep your existing sentinel-settings.json beside the new executable.

## License

The proprietary Glassworks and Instrument Lab additions are free for personal, noncommercial use under the bundled Glassworks Personal Use License. The existing MIT grants and third-party licenses still apply to their respective components. See [the license scope](https://github.com/nemesis122/NemeSIS-Sentinel/blob/v1.8.6/LICENSE).

## Validation

42 automated tests passed. Layout checks covered all 433 designs on five demo PC profiles in every position, fullscreen, Essentials, 300 px width and the full-load sweep, with 0 problems. The settings window, the right-click menu and the first-start welcome were checked, including all 21 Instrument Lab cards. All 433 shipped previews match the live designs.

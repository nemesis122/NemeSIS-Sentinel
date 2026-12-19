NemeSIS Sentinel 1.9.1 dresses **NemeSIS Crystal** in black chrome and fixes memory use when browsing designs.

- **Black chrome:** Crystal 01–21 now come in black chrome as standard – dark polished metal with bright glints, so ice blue, amber and ruby glow even more.
- **Choose your glass:** under *Colours* → *Glass (NemeSIS Crystal)* pick black chrome, clear (as in 1.9.0), smoked glass, or black chrome with smoked glass. Classic Tank Dark and Chrome keep the look their names give them.
- **Less memory:** switching between Crystal designs – above all in the settings, where previews are drawn live – no longer piles up memory; pictures of earlier designs are freed.

![Five NemeSIS Crystal sidebars in black chrome](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/v1.9.1/docs/images/crystal-1.9.1.jpg)

## Download and run

Extract the Windows x64 ZIP and run **NemeSIS Sentinel.exe**. To upgrade, close the old version and keep your existing sentinel-settings.json beside the new executable. Your settings stay; Crystal starts in black chrome – switch *Glass* to *Clear* for the 1.9.0 look.

## License

The proprietary Glassworks, Instrument Lab and Crystal additions are free for personal, noncommercial use under the bundled Glassworks Personal Use License. The existing MIT grants and third-party licenses still apply to their respective components. See [the license scope](https://github.com/nemesis122/NemeSIS-Sentinel/blob/v1.9.1/LICENSE).

## Validation

49 automated tests passed. Layout checks covered all 458 designs on five demo PC profiles in every position, fullscreen and Essentials, with 0 problems; the 23 Crystal designs were also checked at 300 and 560 px width and in the full-load sweep. The settings window, the right-click menu, the first-start welcome and the phone view were checked. All 458 shipped previews match the live designs, and checking all of them stays below 760 MB of memory.

**Ultimate 1.6.2** – a fix release after an independent test of 1.6.0 and a check with real hardware (Ryzen 7 9800X3D, RX 9070 XT, ASUS ProArt X670E). Sensor and alarm fixes first, then the display.

![Ultimate](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/main/docs/images/clear-view.jpg)

## Fixed

**Overheat alarm and sensors**
- **CPU voltage shows the real core voltage.** On Ryzen it showed the VID of a sleeping core (about 0.3–0.4 V); now the board's Vcore comes first (about 1.0–1.1 V at idle), the VID is only the last resort.
- **A second overheat is announced again.** After an all-clear, a new alarm brings the notice and the warning sound again (at the earliest one minute after the last one). Before, a new alarm within five minutes only showed the red frame.
- **A sensor that drops out is no all-clear.** If the hot CPU or GPU stops reporting for a moment, the alarm stays on; it ends when the part is back and cool, or after a minute without a value.
- **Frozen values from HWiNFO or AIDA64** – when the external source is still there but no longer updates for 30 seconds, Sentinel switches back to its own sensors instead of showing frozen values.

**Display**
- **The red pulse of the top strip only runs while the overheat alarm is switched on.**
- **The design no longer moves when the administrator or PawnIO notice appears.** The notice is now a pulsing gold button in the header (click it as before); the design keeps its place and size.
- **"Colour by temperature" off really keeps the colours** – Tesla Coil, Molten Crucible, Liquid Orb, Lava Lamp, Horizontal Tank, Nested Cylinders and the comets around the glass cylinders no longer change colour with the temperature.
- **Text strips with a missing temperature** – CPU stays on the left and GPU on the right, the missing value shows "—" (before, the GPU label slid over the CPU half).
- **Design previews** are redrawn after switching *Text in own strips*, *Hardware names* or the CPU/GPU temperature sensor.
- **Isometric Core Red** – no overlapping values in a small sidebar with many sensors.
- Changing the design while the full-scale sweep runs no longer makes the old design jump.

## Start

1. Download **NemeSIS-Sentinel-1.6.2-Ultimate.zip**, unzip, double-click **NemeSIS Sentinel.exe** (portable, no installation). Settings and favourites from earlier versions are kept.
2. On the first start Windows asks once to run Sentinel as administrator. For all temperatures click the gold *PawnIO* button in the header.
3. To look around without sensors: `"NemeSIS Sentinel.exe" --demo`

Windows 10/11 x64.

## Tested

31 unit tests (5 new: second alarm, sensor drop-out, strips with a missing temperature, notice without layout shift, CPU voltage with real Ryzen readings) · layout check of all 296 designs on 5 PCs, at every edge, full screen and Essentials, and with the PawnIO notice · settings window check · alarm, sweep and phone view checked with simulated values.

**Live Phone** – the phone view now runs fluid: every animation of the sidebar plays live in your phone's browser, and the overheat alarm reaches your phone too. NemeSIS Sentinel 1.2.1 builds on 1.2.0 *Liquid Luxury* (211 designs, Essentials, soft design change, sweep).

![Live Phone](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/main/docs/images/live-phone.png)

## What's new

- **Phone view, live** – the sidebar comes to the phone as a live picture stream instead of one picture a second. Choose under *Extras → Motion*:
  - **Saving** – 1 picture a second
  - **Normal** – 12 pictures a second
  - **Smooth** – 30 pictures a second, as fluid as on the PC (standard; about 2–3 MB/s over your Wi-Fi)

  The stream only runs while the page is open on the phone, at most four phones at once.
- **Alarm on your phone** – when the overheat alarm goes off, the phone page shows a pulsing red frame and the notice *"CPU 97 °C – too hot"*, beeps every few seconds and vibrates on Android. Tap the page once to allow the sound (browsers need one tap); iPhones show the alarm and beep, but cannot vibrate from a browser. The alarm reaches the phone while the page is open.

Everything from 1.2.0 stays: 211 designs in 8 groups, 3D effects, Essentials, QR code under *Extras*, soft design change and sweep on design change.

![Essentials and phone view](https://raw.githubusercontent.com/nemesis122/NemeSIS-Sentinel/main/docs/images/essentials-phone.png)

## Start

1. Download **NemeSIS-Sentinel-1.2.1-Live-Phone.zip**, unzip, double-click **NemeSIS Sentinel.exe** (portable, no installation). Settings from 1.1.0 and 1.2.0 are kept.
2. Phone view: settings → *Extras* → switch *Phone view* on, choose *Smooth*, scan the QR code with your phone (same Wi-Fi). Windows may ask once to allow it.
3. On the first start Windows asks once to run Sentinel as administrator. For all temperatures click *Install the PawnIO driver*.
4. To look around without sensors: `"NemeSIS Sentinel.exe" --demo`

Windows 10/11 x64.

## Tested

23 unit tests · layout check of all 211 designs · phone view checked on this computer: page, live stream (1, 12 and 30 pictures a second measured), alarm state, only GET, private addresses only, closes when switched off · phone page checked in a mobile browser with and without alarm.

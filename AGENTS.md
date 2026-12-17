# Working on NemeSIS Sentinel

Rules for anyone working on this project, people and AI tools alike.

## Publishing
- Never push or make a release without the owner's explicit go. Commit locally.
- Before any exe or upload, run every check (below) and fix what they find.

## Checks
- Tests: `dotnet test tests/*/*.csproj -c Release`
- Layout of every design on every PC profile: `PNGONLY=zzz dotnet tools/Vitra.Shots/bin/Release/net8.0/Vitra.Shots.dll /tmp/chk --all`
  must report "0 problems"; run it again with `EDGES=all`, `FULL=1` and `ESS=1`.
- Settings window, quick menu and first-start wizard: `dotnet run -c Release --project tools/Vitra.UiShots -- /tmp/ui` must end with "ok".
- Design previews: after any change to how a design looks, run `dotnet run -c Release --project tools/Vitra.Thumbs -- write`;
  `dotnet run -c Release --project tools/Vitra.Thumbs -- check` must report "0 problems".
- Website (`docs/`, GitHub Pages): after `write`, also run `dotnet run -c Release --project tools/Vitra.Thumbs -- site`
  so the gallery shows every design with its current preview; `check` reports a gallery that is out of date.
  The site is published only with the owner's go, like a release.
- Moving parts: the checks above see still pictures only. After changing a moving part (fan, needle, pendulum, slider)
  or the picture it sits on, render the design in motion and look at several frames: a fan must turn about its hub,
  a needle about its pivot, and nothing may leave a double image behind.
- Exe: `dotnet publish src/Vitra.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none`

## Designs
- New designs are real 3D objects (real glass, chrome, gold, soft shadows), never flat painted shapes.
- Show new ideas as previews first; build them in only after the owner has picked them.
- Previews always show the whole sidebar, not a crop.
- Every text goes through the shared text functions (minimum readable size, small print dropped in narrow bars) so the layout check sees it.

## How the designs are made
- **Luxury 3D** (`src/Vitra.Render/Lux*`, `NewIdeas.cs`): drawn live with SkiaSharp.
- **Real 3D** (`tools/bake3d`, three.js): pre-rendered into webp layers plus a manifest in `src/Vitra.Render/Baked/<hero>`.
- **Path-traced 3D** (`tools/bake-cycles`, Blender Cycles): same baked format; moving parts are listed under `parts` in the manifest and moved by the app in the picture plane only (see its README).
  The app moves the layers only in the picture plane: fill slots, rotors, sliders, digits, bars, plasma, lava, pulses, hubs, balls.
- **Live effects** on top of every design: steam, frost, sparks from 88 % load, comets, soft glow, heat shimmer, bubbles,
  slosh/splash/pulse/freeze/boil-over, fill at start, soft design change, colour by temperature.

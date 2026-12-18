using SkiaSharp;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    private enum Motion { Spin, Slide, Swing, Liquid, Scope, Ray, Pulse, Tank, Chamber }
    /// <summary>A moving part. A swinging part turns about its hub (PX, PY, in the picture's fractions; the middle of its
    /// window when not given); with Reach set, only the circle of that radius (a fraction of the picture height)
    /// around the hub turns, so a needle moves without its dial. With Cut, only the bright part itself turns: it is lifted
    /// off its dark backdrop, so a pendulum, beam, lever or vane moves without dragging the wall behind it along.</summary>
    private readonly record struct MovingPart(Motion Kind, string Part, float X, float Y,
        float Width, float Height, float Level = .44f, float PX = -1, float PY = -1, float Reach = 0, bool Cut = false)
    {
        public SKRect Bounds(Artwork art) => SKRect.Intersect(art.Region,
            art.Box(X - Width / 2, Y - Height / 2, X + Width / 2, Y + Height / 2));
    }

    // Each window is measured in the coordinates of its own uncropped artwork plate.
    // The common Art transform applies the same fit and centering to the image and to these parts.
    private static readonly Dictionary<string, MovingPart[]> InstrumentMotion = new(StringComparer.Ordinal)
    {
        ["gravimeter"] =
        [
            new(Motion.Swing, "cpu", .5f, .46f, .19f, .83f, PX: .5f, PY: .02f, Cut: true),
            new(Motion.Swing, "gpu", .5f, .38f, .87f, .23f, PX: .5f, PY: .12f, Cut: true),
            new(Motion.Slide, "drive", .5f, .54f, .24f, .56f),
            new(Motion.Swing, "network", .27f, .48f, .30f, .70f, PX: .215f, PY: .62f, Cut: true),
            new(Motion.Swing, "network", .77f, .48f, .30f, .70f, PX: .72f, PY: .62f, Cut: true),
        ],
        ["diffraction-lab"] =
        [
            new(Motion.Swing, "cpu", .46f, .45f, .19f, .74f),
            new(Motion.Ray, "cpu", .49f, .41f, .43f, .58f),
            new(Motion.Ray, "gpu", .52f, .4f, .38f, .51f),
            new(Motion.Ray, "network", .49f, .34f, .66f, .31f),
            new(Motion.Ray, "network", .49f, .69f, .66f, .28f),
        ],
        ["pneumatic-rack"] =
        [
            new(Motion.Slide, "cpu", .68f, .58f, .37f, .49f),
            new(Motion.Slide, "gpu", .35f, .59f, .41f, .39f),
            new(Motion.Slide, "drive", .45f, .49f, .32f, .57f),
            new(Motion.Slide, "network", .61f, .34f, .37f, .29f),
            new(Motion.Slide, "network", .65f, .69f, .37f, .29f),
        ],
        ["pressure-bridge"] =
        [
            new(Motion.Slide, "cpu", .46f, .56f, .37f, .42f),
            new(Motion.Slide, "gpu", .51f, .62f, .36f, .34f),
            new(Motion.Liquid, "network", .28f, .63f, .3f, .42f),
            new(Motion.Liquid, "network", .76f, .63f, .29f, .42f),
            new(Motion.Slide, "drive", .49f, .52f, .27f, .58f),
        ],
        ["capacitor-pulse"] =
        [
            new(Motion.Pulse, "cpu", .52f, .5f, .85f, .61f),
            new(Motion.Pulse, "gpu", .47f, .55f, .81f, .72f),
            new(Motion.Pulse, "drive", .52f, .5f, .8f, .61f),
            new(Motion.Pulse, "network", .52f, .55f, .8f, .7f),
        ],
        ["thermal-vane"] =
        [
            // every vane flaps about its own hinge
            new(Motion.Swing, "cpu", .25f, .27f, .29f, .30f, PX: .36f, PY: .33f, Cut: true),
            new(Motion.Swing, "cpu", .25f, .52f, .29f, .22f, PX: .36f, PY: .58f, Cut: true),
            new(Motion.Swing, "cpu", .25f, .75f, .29f, .26f, PX: .36f, PY: .82f, Cut: true),
            new(Motion.Swing, "cpu", .75f, .27f, .29f, .30f, PX: .64f, PY: .33f, Cut: true),
            new(Motion.Swing, "cpu", .75f, .52f, .29f, .22f, PX: .64f, PY: .58f, Cut: true),
            new(Motion.Swing, "cpu", .75f, .75f, .29f, .26f, PX: .64f, PY: .82f, Cut: true),
            new(Motion.Slide, "gpu", .52f, .44f, .76f, .37f),
            new(Motion.Swing, "network", .26f, .48f, .26f, .53f, PX: .26f, PY: .25f, Cut: true),
            new(Motion.Swing, "network", .72f, .48f, .28f, .53f, PX: .72f, PY: .25f, Cut: true),
        ],
        ["rack-blade"] =
        [
            new(Motion.Chamber, "gpu", 0.7551f, 0.4623f, 0.1796f, 0.5878f),
            new(Motion.Pulse, "cpu", .51f, .55f, .34f, .57f),
            new(Motion.Pulse, "drive", .58f, .58f, .66f, .53f),
            new(Motion.Pulse, "network", .54f, .56f, .75f, .59f),
        ],
        ["cold-plate-split"] =
        [
            new(Motion.Liquid, "cpu", .49f, .54f, .4f, .48f),
            new(Motion.Pulse, "gpu", .52f, .58f, .74f, .5f),
            new(Motion.Pulse, "drive", .5f, .52f, .67f, .55f),
            new(Motion.Pulse, "network", .5f, .55f, .81f, .51f),
        ],
        ["rack-manometer"] =
        [
            new(Motion.Swing, "cpu", .69f, .44f, .27f, .5f, PX: .648f, PY: .475f, Reach: .075f),
            new(Motion.Liquid, "gpu", .25f, .58f, .32f, .42f),
            new(Motion.Liquid, "gpu", .75f, .58f, .3f, .42f),
            new(Motion.Swing, "network", .25f, .47f, .24f, .81f, PX: .218f, PY: .56f, Reach: .3f),
            new(Motion.Swing, "network", .76f, .47f, .24f, .81f, PX: .762f, PY: .56f, Reach: .3f),
        ],
        ["server-flow-cell"] =
        [
            new(Motion.Liquid, "cpu", .28f, .63f, .26f, .48f),
            new(Motion.Liquid, "cpu", .73f, .65f, .26f, .44f),
            new(Motion.Liquid, "gpu", .52f, .6f, .43f, .46f),
            new(Motion.Liquid, "drive", .51f, .57f, .45f, .57f),
            new(Motion.Pulse, "network", .58f, .56f, .77f, .55f),
        ],
        ["dual-reservoir-spine"] =
        [
            new(Motion.Liquid, "cpu", .16f, .61f, .21f, .51f),
            new(Motion.Liquid, "cpu", .83f, .61f, .22f, .5f),
            new(Motion.Chamber, "drive", 0.5000f, 0.4955f, 0.1506f, 0.5780f),
            new(Motion.Liquid, "network", .38f, .53f, .13f, .63f),
            new(Motion.Liquid, "network", .59f, .53f, .12f, .63f),
        ],
        ["flow-meter-rack"] =
        [
            new(Motion.Chamber, "cpu", 0.5122f, 0.5526f, 0.1466f, 0.3604f),
            new(Motion.Tank, "cpu", .176f, .53f, .1f, .57f, .83f),
            new(Motion.Chamber, "gpu", 0.2648f, 0.4530f, 0.1225f, 0.4456f),
            new(Motion.Tank, "gpu", .6f, .55f, .48f, .46f, .47f),
            new(Motion.Pulse, "drive", .57f, .54f, .56f, .44f),
            new(Motion.Chamber, "network", 0.3250f, 0.5000f, 0.1045f, 0.4342f),
            new(Motion.Chamber, "network", 0.6824f, 0.5000f, 0.1061f, 0.4405f),
        ],
        ["liquid-busbar"] =
        [
            new(Motion.Liquid, "cpu", .5f, .57f, .47f, .39f),
            new(Motion.Liquid, "gpu", .33f, .55f, .25f, .44f),
            new(Motion.Liquid, "gpu", .67f, .55f, .24f, .44f),
            new(Motion.Liquid, "drive", .26f, .55f, .24f, .43f),
            new(Motion.Liquid, "drive", .71f, .55f, .24f, .43f),
        ],
        ["fiber-polarity"] =
        [
            new(Motion.Ray, "cpu", .55f, .46f, .82f, .52f),
            new(Motion.Pulse, "gpu", .55f, .5f, .87f, .74f),
            new(Motion.Pulse, "drive", .67f, .49f, .5f, .52f),
            new(Motion.Pulse, "network", .5f, .5f, .89f, .65f),
        ],
        ["shutter-drive"] =
        [
            new(Motion.Slide, "cpu", .52f, .48f, .67f, .57f),
            new(Motion.Slide, "gpu", .45f, .48f, .67f, .52f),
            new(Motion.Slide, "drive", .5f, .48f, .5f, .42f),
        ],
        ["return-loop"] =
        [
            new(Motion.Chamber, "cpu", 0.4966f, 0.7333f, 0.1486f, 0.2598f),
            new(Motion.Liquid, "gpu", .27f, .59f, .29f, .45f),
            new(Motion.Liquid, "gpu", .72f, .59f, .29f, .45f),
            new(Motion.Liquid, "drive", .24f, .61f, .15f, .45f),
            new(Motion.Liquid, "drive", .73f, .61f, .16f, .45f),
        ],
        ["damped-rotor"] =
        [
            new(Motion.Chamber, "cpu", 0.5035f, 0.5165f, 0.3799f, 0.6480f),
            // the gyroscopes rock in their housing (a full turn would spin the whole gimbal upside down)
            new(Motion.Swing, "gpu", .32f, .52f, .33f, .68f, PX: .326f, PY: .52f, Reach: .31f),
            new(Motion.Swing, "gpu", .67f, .52f, .33f, .68f, PX: .676f, PY: .52f, Reach: .31f),
            new(Motion.Slide, "drive", .46f, .56f, .27f, .54f),
            new(Motion.Chamber, "network", 0.1763f, 0.5081f, 0.1626f, 0.5690f),
            new(Motion.Chamber, "network", 0.8272f, 0.5081f, 0.1626f, 0.5690f),
        ],
        ["diffusion-gauge"] =
        [
            new(Motion.Liquid, "cpu", .31f, .61f, .31f, .46f),
            new(Motion.Swing, "cpu", .79f, .48f, .27f, .76f, PX: .80f, PY: .50f, Reach: .3f),
            new(Motion.Liquid, "drive", .61f, .6f, .21f, .44f),
            new(Motion.Swing, "network", .31f, .49f, .21f, .72f, PX: .303f, PY: .46f, Reach: .3f),
            new(Motion.Swing, "network", .69f, .49f, .21f, .72f, PX: .70f, PY: .46f, Reach: .3f),
        ],
        ["bandwidth-comb"] =
        [
            new(Motion.Pulse, "cpu", .52f, .64f, .81f, .49f),
            new(Motion.Pulse, "gpu", .53f, .63f, .82f, .55f),
            new(Motion.Pulse, "network", .53f, .69f, .86f, .44f),
            new(Motion.Pulse, "drive", .51f, .62f, .86f, .52f),
        ],
        ["polar-duplex"] =
        [
            new(Motion.Chamber, "gpu", 0.3214f, 0.4600f, 0.1391f, 0.5035f),
            new(Motion.Chamber, "gpu", 0.6823f, 0.4600f, 0.1391f, 0.5035f),
            new(Motion.Pulse, "network", .52f, .54f, .84f, .52f),
            new(Motion.Pulse, "cpu", .61f, .53f, .6f, .45f),
            new(Motion.Pulse, "drive", .72f, .55f, .52f, .48f),
        ],
        ["magnetic-headstage"] =
        [
            new(Motion.Swing, "cpu", .65f, .4f, .31f, .53f),
            new(Motion.Slide, "gpu", .49f, .51f, .36f, .31f),
            new(Motion.Pulse, "network", .47f, .58f, .8f, .61f),
            new(Motion.Slide, "network", .47f, .5f, .27f, .34f),
        ],
        ["duplex-chiller"] =
        [
            new(Motion.Chamber, "cpu", 0.3054f, 0.4754f, 0.1205f, 0.4208f),
            new(Motion.Chamber, "cpu", 0.7097f, 0.4754f, 0.1205f, 0.4208f),
            new(Motion.Liquid, "gpu", .51f, .51f, .62f, .32f),
            new(Motion.Chamber, "network", 0.2883f, 0.4576f, 0.1007f, 0.4080f),
            new(Motion.Chamber, "network", 0.7213f, 0.4576f, 0.1007f, 0.4080f),
            new(Motion.Swing, "drive", .37f, .52f, .18f, .47f, PX: .36f, PY: .46f, Reach: .22f),
            new(Motion.Swing, "drive", .68f, .52f, .18f, .47f, PX: .62f, PY: .46f, Reach: .22f),
        ],
        ["capillary-bridge"] =
        [
            new(Motion.Liquid, "cpu", .505f, .615f, .73f, .45f, .29f),
            new(Motion.Liquid, "gpu", .25f, .61f, .28f, .49f),
            new(Motion.Liquid, "gpu", .74f, .61f, .28f, .49f),
            new(Motion.Liquid, "network", .39f, .6f, .12f, .39f),
            new(Motion.Liquid, "network", .61f, .6f, .12f, .39f),
            new(Motion.Pulse, "drive", .55f, .55f, .72f, .57f),
        ],
        ["optical-gimbal"] =
        [
            new(Motion.Swing, "cpu", .51f, .44f, .17f, .57f),
            new(Motion.Ray, "cpu", .6f, .39f, .43f, .45f),
            new(Motion.Swing, "gpu", .24f, .37f, .13f, .45f),
            new(Motion.Swing, "gpu", .51f, .37f, .13f, .45f),
            new(Motion.Swing, "gpu", .76f, .37f, .13f, .45f),
            new(Motion.Slide, "drive", .51f, .51f, .24f, .38f),
            new(Motion.Ray, "network", .28f, .51f, .25f, .62f),
            new(Motion.Ray, "network", .73f, .51f, .25f, .62f),
        ],
        ["meniscus-lens"] =
        [
            new(Motion.Liquid, "cpu", .5015f, .515f, .733f, .57f, .47f),
            new(Motion.Liquid, "gpu", .5f, .45f, .75f, .59f),
            new(Motion.Liquid, "drive", .56f, .58f, .55f, .29f),
            new(Motion.Liquid, "network", .41f, .6f, .22f, .41f),
            new(Motion.Liquid, "network", .66f, .6f, .22f, .41f),
        ],
        ["arc-relay"] =
        [
            new(Motion.Slide, "cpu", .8f, .4f, .18f, .52f),
            new(Motion.Slide, "gpu", .18f, .49f, .17f, .67f),
            new(Motion.Slide, "gpu", .69f, .49f, .17f, .67f),
            new(Motion.Slide, "network", .72f, .3f, .29f, .38f),
            new(Motion.Slide, "network", .73f, .72f, .27f, .34f),
        ],
        ["ceramic-weave"] =
        [
            new(Motion.Pulse, "cpu", .52f, .49f, .76f, .6f),
            new(Motion.Pulse, "gpu", .49f, .54f, .81f, .67f),
        ],
        ["fiber-matrix"] =
        [
            new(Motion.Pulse, "cpu", .5f, .5f, .96f, .8f),
            new(Motion.Pulse, "gpu", .52f, .53f, .9f, .85f),
            new(Motion.Pulse, "drive", .6f, .49f, .82f, .57f),
            new(Motion.Pulse, "network", .5f, .5f, .89f, .65f),
        ],
        ["cathode-lab"] =
        [
            new(Motion.Scope, "cpu", .5f, .37f, .83f, .56f),
            new(Motion.Scope, "gpu", .5f, .23f, .84f, .23f),
            new(Motion.Scope, "gpu", .5f, .54f, .84f, .23f),
            new(Motion.Scope, "network", .25f, .34f, .38f, .36f),
            new(Motion.Scope, "network", .74f, .34f, .38f, .36f),
        ],
        ["thermal-forge"] =
        [
            new(Motion.Pulse, "cpu", .5f, .5f, .95f, .7f),
            new(Motion.Pulse, "gpu", .5f, .55f, .93f, .75f),
            new(Motion.Pulse, "drive", .5f, .5f, .8f, .5f),
            new(Motion.Pulse, "network", .5f, .65f, .78f, .45f),
        ],
    };

    private static readonly SKColor FlowMeterRed = new(222, 58, 36);
    private static readonly SKColor CathodeGreen = new(86, 255, 120);

    private void DrawInstrumentParts(Artwork art, string part, string key, float load, float? outgoing,
        SKColor tint, float thermal)
    {
        if (!InstrumentMotion.TryGetValue(InstrumentTheme, out var parts)) return;
        int index = 0;
        foreach (var moving in parts)
        {
            if (moving.Part != part) continue;
            int slot = index++;
            var bounds = moving.Bounds(art);
            if (bounds.Width < 8 || bounds.Height < 6) continue;
            bool reverse = outgoing.HasValue && moving.X > .5f || !outgoing.HasValue && slot % 2 != 0;
            float activity = outgoing is float transfer && reverse ? transfer : load;
            string partKey = $"{key}:{slot}";
            var color = outgoing.HasValue && reverse ? InstrumentGold : tint;
            // Keep the photographed colours: red coolant in the Flow Meter Rack, green phosphor in the Cathode Lab.
            if (moving.Kind == Motion.Tank && InstrumentTheme == "flow-meter-rack")
                color = Palette.Mix(FlowMeterRed, BankHot, thermal * .92f);
            else if (moving.Kind == Motion.Scope && InstrumentTheme == "cathode-lab")
                color = CathodeGreen;

            switch (moving.Kind)
            {
                case Motion.Spin: SpinInstrument(art, bounds, partKey, activity, reverse); break;
                case Motion.Slide: MoveInstrument(art, bounds, partKey, activity, rotate: false); break;
                case Motion.Swing: MoveInstrument(art, bounds, partKey, activity, rotate: true, moving); break;
                case Motion.Liquid: InstrumentLiquid(art, bounds, moving.Level, partKey, color, activity); break;
                case Motion.Chamber: break;   // drawn last, over the living effects: DrawInstrumentChambers
                case Motion.Tank: DrawInstrumentTank(bounds, moving.Level, partKey, color, activity, thermal); break;
                case Motion.Scope: InstrumentScope(bounds, partKey, color, activity); break;
                case Motion.Ray: InstrumentRay(art, bounds, part, key, partKey, color, activity, reverse); break;
                case Motion.Pulse: InstrumentPulse(art, partKey, color, activity, reverse, false, bounds); break;
            }
        }
    }

    private void DrawInstrumentTank(SKRect glass, float surface, string key, SKColor tint, float load, float thermal)
    {
        using var state = new SKAutoCanvasRestore(canvas);
        using var rim = new SKRoundRect(glass, 3, 3);
        canvas.ClipRoundRect(rim, antialias: true);
        using var paint = new SKPaint { IsAntialias = true };
        using var chamber = SKShader.CreateLinearGradient(new(glass.Left, 0), new(glass.Right, 0),
            [new(26,29,32), new(8,10,12), new(13,14,16), new(32,29,25)], [0,.16f,.83f,1], SKShaderTileMode.Clamp);
        paint.Shader = chamber;
        canvas.DrawRect(glass, paint);

        float level = glass.Top + glass.Height * Math.Clamp(surface - load * .23f, .18f, .86f);
        float amplitude = settings.FxSlosh ? Math.Min(7.5f, glass.Height * (.06f + .065f * load)) : 0;
        float phase = Phase.Of(key + ":surface", time, .39f + .37f * load);
        var fluid = B(glass.Left, level, glass.Right, glass.Bottom);
        using var wave = new SKPath();
        TraceWaterline(wave, fluid, phase, amplitude);

        using (var liquid = new SKAutoCanvasRestore(canvas))
        {
            using var body = new SKPath(wave);
            body.LineTo(glass.Right, glass.Bottom);
            body.LineTo(glass.Left, glass.Bottom);
            body.Close();
            canvas.ClipPath(body, antialias: true);
            using var fill = SKShader.CreateLinearGradient(new(0, level - amplitude), new(0,glass.Bottom),
                [Palette.Mix(tint, SKColors.Black, .38), Palette.Mix(tint, SKColors.Black, .78),
                 Palette.Mix(tint, SKColors.Black, .42)], [0,.55f,1], SKShaderTileMode.Clamp);
            paint.Shader = fill;
            canvas.DrawRect(glass, paint);
            VesselBubbles(fluid, tint, load, glass.Width > 60 ? 16 : 10);
        }
        PaintWaterline(wave, tint, amplitude);
        using var sheen = SKShader.CreateLinearGradient(new(glass.Left, 0), new(glass.Right, 0),
            [SKColors.White.WithAlpha(47), SKColors.Transparent, SKColors.Transparent, SKColors.White.WithAlpha(31)],
            [0,.13f,.84f,1], SKShaderTileMode.Clamp);
        paint.Shader = sheen;
        canvas.DrawRect(glass, paint);

        if (glass.Height > glass.Width && settings.FxSlosh)
        {
            float jetY = glass.Top + .53f * glass.Height;
            using var jet = new SKPath();
            jet.MoveTo(glass.Left, jetY);
            jet.QuadTo(glass.MidX, jetY + MathF.Sin(phase * MathF.Tau), glass.Right - glass.Width * .18f, level);
            Line(jet, tint, 1.3f + .75f * load, .73f, SKBlendMode.Screen);
            using var flow = new SKPathMeasure(jet, false);
            PulsePath(flow, phase * 3.0f, load, tint, 1.05f + .5f * thermal);
        }
    }

    private void InstrumentScope(SKRect display, string key, SKColor tint, float load)
    {
        using var restore = new SKAutoCanvasRestore(canvas);
        using var clip = new SKRoundRect(display, 4, 4);
        canvas.ClipRoundRect(clip, antialias: true);
        using var phosphor = SKShader.CreateLinearGradient(new(0, display.Top), new(0, display.Bottom),
            [new(4,16,10,238), new(9,28,15,242), new(4,18,10,238)], [0,.55f,1], SKShaderTileMode.Clamp);
        using var glow = new SKPaint { Shader = phosphor, IsAntialias = true };
        canvas.DrawRect(display, glow);
        glow.Shader = null;
        glow.Color = tint.WithAlpha(38);
        glow.StrokeWidth = .55f;
        for (int i = 1; i < 8; i++)
        {
            float x = display.Left + display.Width * i / 8;
            canvas.DrawLine(x, display.Top, x, display.Bottom, glow);
        }
        for (int i = 1; i < 4; i++)
        {
            float y = display.Top + display.Height * i / 4;
            canvas.DrawLine(display.Left, y, display.Right, y, glow);
        }
        float phase = Phase.Of(key + ":signal", time, .44f + .37f * load);
        using var trace = new SKPath();
        for (int i = 0; i <= 64; i++)
        {
            float u = i / 64f;
            float signal = .52f * MathF.Sin(u * 22 - phase * 4) + .23f * MathF.Sin(u * 58 - phase * 7);
            float y = display.MidY + signal * display.Height * (.24f + .25f * load);
            float x = display.Left + u * display.Width;
            if (i == 0) trace.MoveTo(x, y);
            else trace.LineTo(x, y);
        }
        Line(trace, tint, 3.6f, .28f, SKBlendMode.Screen);
        Line(trace, Palette.Mix(tint, SKColors.White, .44), 1.1f, .97f, SKBlendMode.Screen);
    }

    private void InstrumentRay(Artwork art, SKRect region, string part, string key, string rayKey,
        SKColor tint, float load, bool reverse)
    {
        bool gimbal = InstrumentTheme == "optical-gimbal";
        if (gimbal && part == "network")
        {
            InstrumentPulse(art, rayKey, tint, load, reverse, false, region);
            return;
        }

        using var state = new SKAutoCanvasRestore(canvas);
        canvas.ClipRect(region, antialias: true);
        float phase = gimbal
            ? Phase.Of(key + ":0:mechanism", time, .39f + .54f * load)
            : Phase.Of(rayKey + ":beam", time, .32f + .38f * load);
        float swing = MathF.Sin(MathF.Tau * phase) * region.Height * (.10f + .12f * load);
        using var ray = new SKPath();
        if (gimbal)
        {
            var mirror = art.Point(.55f, .445f);
            var outlet = art.Point(.811f, .236f);
            using var baked = new SKPath();
            baked.MoveTo(mirror);
            baked.LineTo(outlet);
            Line(baked, new SKColor(4, 13, 24), Math.Max(2, art.Region.Height * .036f), .84f, SKBlendMode.SrcOver);
            ray.MoveTo(mirror);
            ray.LineTo(outlet.X, outlet.Y + swing);
        }
        else
        {
            ray.MoveTo(region.Left, region.MidY);
            ray.LineTo(region.Right, region.MidY + swing);
        }
        Line(ray, tint, 2.8f, .37f, SKBlendMode.Screen);
        Line(ray, Palette.Mix(tint, SKColors.White, .48), 1, .75f, SKBlendMode.Screen);
        using var measure = new SKPathMeasure(ray, false);
        PulsePath(measure, phase * 1.7f, load, tint, 1.2f, .90f, reverse);
    }
}

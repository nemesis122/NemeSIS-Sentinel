using SkiaSharp;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    // Colour of the slim core bars, as in the approved Instruments sidebars.
    private SKColor InstrumentCoreTint => InstrumentTheme switch
    {
        "cathode-lab" => new SKColor(86, 236, 120),
        "liquid-busbar" or "thermal-forge" => InstrumentGold,
        _ => InstrumentTint
    };

    /// <summary>One slim live bar per core in the design's colour, on a dark track.</summary>
    private void DrawInstrumentCore(SKRect well, float fill, int index)
    {
        float width = Math.Clamp(well.Width * .42f, 2.4f, 7f);
        var track = SKRect.Create(well.MidX - width / 2, well.Top + 2, width, well.Height - 4);
        if (track.Height < 6) return;
        float radius = Math.Min(width / 2, 2.2f);
        using var paint = new SKPaint { IsAntialias = true, Color = new SKColor(20, 22, 26) };
        canvas.DrawRoundRect(track, radius, radius, paint);
        paint.Style = SKPaintStyle.Stroke; paint.StrokeWidth = .7f; paint.Color = new SKColor(58, 60, 66);
        canvas.DrawRoundRect(track, radius, radius, paint);
        paint.Style = SKPaintStyle.Fill;

        float ripple = Moving ? MathF.Sin(time * 6.5f + index * .73f) * .012f : 0;
        float level = Unit(fill + ripple);
        if (level <= .01f) return;
        var tint = Palette.Mix(InstrumentCoreTint, BankHot, Sweep);
        var bar = new SKRect(track.Left + .8f, track.Bottom - (track.Height - 1.6f) * level - .8f, track.Right - .8f, track.Bottom - .8f);
        using var shader = SKShader.CreateLinearGradient(new SKPoint(0, bar.Top), new SKPoint(0, bar.Bottom),
            [Palette.Mix(tint, SKColors.White, .35).WithAlpha(255), tint.WithAlpha(235), tint.WithAlpha(150)],
            [0f, .25f, 1f], SKShaderTileMode.Clamp);
        paint.Shader = shader;
        canvas.DrawRoundRect(bar, radius * .7f, radius * .7f, paint);
        paint.Shader = null;
        // soft glow at the top of the bar
        using var glow = SKShader.CreateRadialGradient(new SKPoint(bar.MidX, bar.Top), width * 1.6f,
            [tint.WithAlpha(120), tint.WithAlpha(0)], [0f, 1f], SKShaderTileMode.Clamp);
        using var glowPaint = new SKPaint { Shader = glow, BlendMode = SKBlendMode.Screen };
        canvas.DrawCircle(bar.MidX, bar.Top, width * 1.6f, glowPaint);
    }

    /// <summary>Cathode Lab: the drive's live temperature and transfer rates on the green CRT screen.</summary>
    private void DrawCathodeScreen(Artwork art)
    {
        var screen = art.Box(.07f, .05f, .93f, .58f);
        if (!instrumentWell.IsEmpty) screen = SKRect.Intersect(screen, SKRect.Inflate(instrumentWell, -3, -3));
        if (screen.Height < 9) return;
        var drive = live.Drives.FirstOrDefault();
        string[] fields = [Temperature(drive?.Temp), $"R {drive?.Read ?? "—"}", $"W {drive?.Write ?? "—"}"];
        float column = screen.Width / 3;
        // One size for all three fields, measured against the widest possible reading so nothing jumps.
        float size = Math.Min(screen.Height * .62f, Fit("W 9999 MB/s", screen.Height, column - 6, Fonts.NumberMedium));
        float floor = 10.5f / (ink.TextBoundsTransform?.ScaleX ?? 1);
        if (size < floor) return;
        var green = new SKColor(96, 255, 132);
        using (var glow = new SKPaint { Color = green.WithAlpha(26), IsAntialias = true })
            canvas.DrawRoundRect(screen, 3, 3, glow);
        string owner = ink.Owner;
        ink.Owner = "drive-screen";
        for (int i = 0; i < fields.Length; i++)
            ink.Text(fields[i], screen.Left + column * (i + .5f), screen.MidY + size * .36f, Fonts.NumberMedium, size, green,
                Align.Center, maxWidth: column - 4);
        ink.Owner = owner;
    }
}

using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    private SKColor Liquid(float heat, SKColor cold) => Palette.Mix(cold, Palette.Mix(Heat, Palette.Red, Sweep), heat);

    private void Cylinders(Artwork art, float activity, float heat)
    {
        float phase = Moving ? Phase.Of("real-glass:cpu",time,.59f + activity*.75f) : 0;
        float ripple = Moving && settings.FxSlosh ? MathF.Sin(phase*MathF.Tau)*.012f : 0;
        float therm = settings.TempGradient ? heat : .46f;
        FillVessel(art,.093f,.286f,.297f,.517f,.823f,.671f-(.11f + therm*.20f)+ripple,Liquid(heat,Water));
        FillVessel(art,.665f,.883f,.306f,.541f,.823f,.735f-.285f*activity-ripple,Liquid(heat,Brass));
        if (!Trails) return;
        using var path = new SKPath();
        path.MoveTo(art.Point(.321f,.303f));
        path.CubicTo(art.Point(.322f,.082f),art.Point(.339f,.084f),art.Point(.435f,.079f));
        path.LineTo(art.Point(.583f,.079f));
        path.CubicTo(art.Point(.647f,.08f),art.Point(.664f,.14f),art.Point(.677f,.282f));
        CoolantFlow(path, phase, activity, Liquid(heat, Water));
    }

    private void FillVessel(Artwork art, float left, float right, float top, float original, float bottom,
        float level, SKColor colour)
    {
        level = Math.Clamp(level,top+.014f,bottom-.015f);
        var vessel = art.Box(left,top,right,bottom);
        using var paint = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.High };
        canvas.Save();
        canvas.ClipRoundRect(new SKRoundRect(vessel,Math.Min(3,vessel.Width/8),Math.Min(3,vessel.Width/8)),antialias:true);
        var filled = art.Box(left, level, right, bottom);
        float activity = Unit((.83f - level) / .61f);
        float amplitude = Moving && settings.FxSlosh && vessel.Width >= 24 && vessel.Height >= 35
            ? WaveHeight(filled, activity) : 0;
        var clear = art.Box(left, top, right, level);
        clear.Bottom = Math.Min(vessel.Bottom, clear.Bottom + amplitude);
        canvas.DrawImage(art.Image, art.Source(left, top, right, original - .012f), clear, paint);
        using var crest = amplitude > 0 ? new SKPath() : null;
        using (var waterState = new SKAutoCanvasRestore(canvas))
        {
            var water = filled;
            if (crest != null)
            {
                TraceWaterline(crest, filled, WaterPhase(filled, activity), amplitude);
                using var body = new SKPath(crest);
                body.LineTo(filled.Right, filled.Bottom);
                body.LineTo(filled.Left, filled.Bottom);
                body.Close();
                canvas.ClipPath(body, antialias: true);
                water.Top = Math.Max(vessel.Top, water.Top - amplitude);
            }
            canvas.DrawImage(art.Image, art.Source(left, original, right, bottom), water, paint);
            paint.Color = colour.WithAlpha(187);
            paint.BlendMode = SKBlendMode.Color;
            canvas.DrawRect(water, paint);
            VesselBubbles(filled, colour, activity, 22);
        }
        if (crest != null) PaintWaterline(crest, colour, amplitude);
        canvas.Restore();
    }

    private void Pipework(Artwork art, bool gpu, float activity, float heat)
    {
        using var first = new SKPath();
        using var second = new SKPath();
        if (gpu)
        {
            first.MoveTo(art.Point(.166f,.374f));
            first.QuadTo(art.Point(.174f,.336f),art.Point(.204f,.336f));
            first.LineTo(art.Point(.658f,.336f));
            second.MoveTo(art.Point(.613f,.660f));
            second.LineTo(art.Point(.205f,.660f));
            second.QuadTo(art.Point(.176f,.660f),art.Point(.164f,.624f));
        }
        else
        {
            first.MoveTo(art.Point(.175f,.719f));
            first.CubicTo(art.Point(.231f,.688f),art.Point(.191f,.290f),art.Point(.256f,.284f));
            first.LineTo(art.Point(.595f,.284f));
            first.CubicTo(art.Point(.639f,.284f),art.Point(.654f,.242f),art.Point(.660f,.148f));
            second.MoveTo(art.Point(.714f,.140f));
            second.CubicTo(art.Point(.714f,.475f),art.Point(.698f,.481f),art.Point(.592f,.496f));
            second.LineTo(art.Point(.386f,.496f));
            second.CubicTo(art.Point(.268f,.496f),art.Point(.274f,.756f),art.Point(.376f,.757f));
            second.LineTo(art.Point(.664f,.756f));
        }
        var colour = Liquid(heat,Water);
        if (heat > .025f)
        {
            float thickness = art.Region.Height * (gpu ? .11f : .077f);
            Line(first,colour,thickness,heat*.92f,SKBlendMode.Color);
            Line(second,colour,thickness,heat*.92f,SKBlendMode.Color);
        }
        if (!Trails) return;
        float phase = Phase.Of(gpu ? "real-glass:gpu" : "real-rack:cpu",time,.63f + activity*.90f);
        CoolantFlow(first, phase, activity, colour);
        CoolantFlow(second, phase + .41f, activity, colour);
    }

    private void Piston(Artwork art, float activity, float heat)
    {
        float phase = Moving ? Phase.Of("real-rack:gpu",time,.52f + activity*.62f) : 0;
        float displacement = Moving ? MathF.Sin(phase*MathF.Tau)*(.035f+activity*.072f) : 0;
        var chamber = art.Box(.181f,.173f,.829f,.826f);
        using var paint = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.High };
        canvas.Save();
        canvas.ClipRect(chamber,antialias:true);
        if (Moving)
            canvas.DrawImage(art.Image,art.Source(.222f,.178f,.333f,.821f),art.Box(.331f,.178f,.487f,.821f),paint);
        if (heat > .025f)
        {
            paint.BlendMode = SKBlendMode.Color;
            paint.Color = Liquid(heat,Water).WithAlpha((byte)(234*heat));
            canvas.DrawRect(chamber,paint);
            paint.BlendMode = SKBlendMode.SrcOver;
            paint.Color = SKColors.White;
        }
        if (Moving || heat > .025f)
            canvas.DrawImage(art.Image,art.Source(.343f,.178f,.476f,.821f),art.Box(.343f+displacement,.178f,.476f+displacement,.821f),paint);
        if (Trails)
        {
            using var flow = new SKPath();
            flow.MoveTo(art.Point(.489f+displacement,.317f));
            flow.LineTo(art.Point(.783f,.317f));
            CoolantFlow(flow, phase * 1.29f, activity, Liquid(heat, Water));
        }
        canvas.Restore();
    }

    private void Disk(Artwork art, float read, float write)
    {
        float activity = Math.Max(read,write);
        if (activity < .015f) return;
        float phase = Phase.Of(rack ? "real-rack:disk" : "real-glass:disk",time,.34f+.62f*activity);
        var platter = rack ? art.Box(.105f,.428f,.687f,.925f) : art.Box(.065f,.073f,.704f,.921f);
        // The head and mounting screws stay fixed above the moving specular reflection on the platter.
        canvas.Save();
        using var circle = new SKPath();
        circle.AddOval(platter);
        canvas.ClipPath(circle,antialias:true);
        var arm = rack ? art.Box(.460f,.633f,.840f,.814f) : art.Box(.399f,.583f,.861f,.790f);
        canvas.ClipRect(arm,SKClipOperation.Difference,antialias:true);
        using var reflection = new SKPath();
        reflection.AddArc(platter,phase*360,32+27*activity);
        Line(reflection,new SKColor(217,228,239),Math.Max(.8f,platter.Width*.020f),.23f+.42f*activity,SKBlendMode.Screen);
        canvas.Restore();
        if (settings.SmartEffects && settings.SmartPulse)
        {
            var readHead = rack ? art.Point(.481f,.761f) : art.Point(.408f,.610f);
            var writeHead = rack ? art.Point(.506f,.754f) : art.Point(.429f,.620f);
            Glint(readHead,Teal,Math.Min(1.8f,art.Region.Height*.023f),read*Wave(phase*3));
            Glint(writeHead,Brass,Math.Min(1.8f,art.Region.Height*.023f),write*Wave(phase*3+.4f));
        }
    }

    private void NetworkMotion(Artwork art, float down, float up)
    {
        string id = rack ? "real-rack:network" : "real-glass:network";
        if (!rack)
        {
            var loop = art.Box(.066f,.038f,.928f,.843f);
            canvas.Save();
            canvas.ClipRect(art.Box(.319f,.744f,.680f,.984f),SKClipOperation.Difference,antialias:true);
            using var route = new SKPath();
            if (down > .001f || settings.FxSlosh)
            {
                route.AddOval(loop, SKPathDirection.Clockwise);
                using var incoming = new SKPathMeasure(route, false);
                if (settings.FxSlosh) GlassReflection(incoming, 0, Teal);
                if (down > .001f) TrafficPulses(incoming, Phase.Of(id + ":in", time, .35f + down), down, Teal);
            }
            route.Reset();
            if (up > .001f)
            {
                route.AddOval(loop,SKPathDirection.CounterClockwise);
                using var outgoing = new SKPathMeasure(route, false);
                TrafficPulses(outgoing, Phase.Of(id + ":out", time, .35f + up) + .47f, up, Brass);
            }
            canvas.Restore();
            return;
        }

        if (down > .001f || settings.FxSlosh) Jumper(.165f,.363f,down,Teal,":in");
        if (up > .001f || settings.FxSlosh) Jumper(.629f,.834f,up,Brass,":out");
        void Jumper(float left, float right, float load, SKColor color, string channel)
        {
            using var path = new SKPath();
            path.MoveTo(art.Point(left,.360f));
            path.LineTo(art.Point(left,.540f));
            path.CubicTo(art.Point(left,.933f),art.Point(right,.974f),art.Point(right,.542f));
            path.LineTo(art.Point(right,.359f));
            using var measure = new SKPathMeasure(path, false);
            bool outgoing = channel == ":out";
            if (settings.FxSlosh) GlassReflection(measure, outgoing ? .42f : 0, color);
            if (load > .001f) TrafficPulses(measure, Phase.Of(id + channel, time, .4f + load), load, color, outgoing);
        }
    }

    private void PulsePath(SKPath path, float phase, float activity, SKColor color, float width)
    {
        using var measure = new SKPathMeasure(path,false);
        PulsePath(measure, phase, activity, color, width);
    }

    private void PulsePath(SKPathMeasure measure, float phase, float activity, SKColor color, float width, float opacity = 1, bool reverse = false)
    {
        float position = Fraction(phase), length = measure.Length;
        if (reverse) position = 1 - position;
        if (!measure.GetPositionAndTangent(position * length, out var point, out _)) return;
        float strength = opacity * (.60f + .38f * activity) * MathF.Sin(position * MathF.PI);
        using var tail = new SKPath();
        if (TraceTail(.12f + .08f * activity))
            Line(tail, color, width * 2.8f, .40f * strength, SKBlendMode.Screen);
        tail.Reset();
        if (TraceTail(.061f + .029f * activity))
            Line(tail, Palette.Mix(color, SKColors.White, .58), width, .90f * strength, SKBlendMode.Screen);
        Glint(point, color, width * .83f, strength);

        bool TraceTail(float span) => reverse
            ? measure.GetSegment(position * length, Math.Min(1, position + span) * length, tail, true)
            : measure.GetSegment(Math.Max(0, position - span) * length, position * length, tail, true);
    }

    // Additional pulses fade in with activity, keeping the existing pulses on their tracks.
    private void TrafficPulses(SKPathMeasure measure, float phase, float activity, SKColor color, bool reverse = false)
    {
        for (int i = 0; i < 4; i++)
        {
            float opacity = Unit(.83f + MathF.Sqrt(activity) * 3.4f - i) *
                (.39f + .61f * MathF.Sqrt(activity));
            if (opacity <= .01f) break;
            PulsePath(measure, phase + i * .25f, activity, color, 1.55f + activity * 1.05f, opacity, reverse);
        }
    }

    // A soft reflection moves back and forth, independent of the directional transfer pulses.
    private void GlassReflection(SKPathMeasure measure, float offset, SKColor color)
    {
        float length = measure.Length;
        if (length < 12) return;
        float center = .14f + .72f * Wave(time * (EnhancedLegacy ? .47f : .36f) + offset);
        using var ripple = new SKPath();
        if (!measure.GetSegment((center - .09f) * length, (center + .09f) * length, ripple, true)) return;
        Line(ripple, color, EnhancedLegacy ? 6.2f : 4.6f, EnhancedLegacy ? .44f : .32f, SKBlendMode.Screen);
        Line(ripple, Palette.Mix(color, SKColors.White, .67), EnhancedLegacy ? 1.85f : 1.4f, EnhancedLegacy ? .65f : .52f, SKBlendMode.Screen);
        if (measure.GetPositionAndTangent(center * length, out var point, out _))
            Glint(point, color, 1.55f, .77f);
    }

    private void CoolantFlow(SKPathMeasure measure, float phase, float activity, SKColor color)
    {
        for (int i = 0; i < 3; i++)
            PulsePath(measure, phase + i / 3f, .35f + activity * .65f, color, 1.85f + activity * .95f);
        if (settings.SmartEffects && settings.SmartBubbles)
            ChannelBubbles(measure, phase, activity, color);
    }

    private void CoolantFlow(SKPath path, float phase, float activity, SKColor color)
    {
        using var measure = new SKPathMeasure(path, false);
        CoolantFlow(measure, phase, activity, color);
    }

    private void Glint(SKPoint point, SKColor color, float radius, float strength)
    {
        if (strength <= .04f) return;
        using var paint = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Screen };
        if (settings.FxGlow)
        {
            using var halo = SKShader.CreateRadialGradient(point,radius*4,
                [color.WithAlpha((byte)(185*strength)),SKColors.Transparent],[0f,1f],SKShaderTileMode.Clamp);
            paint.Shader = halo;
            canvas.DrawCircle(point,radius*4,paint);
            paint.Shader = null;
        }
        paint.Color = Palette.Mix(color,SKColors.White,.67).WithAlpha((byte)(240*strength));
        canvas.DrawCircle(point,radius,paint);
    }

    private void Line(SKPath path, SKColor color, float width, float alpha, SKBlendMode blend)
    {
        using var paint = new SKPaint
        {
            IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = width, StrokeCap = SKStrokeCap.Round,
            Color = color.WithAlpha((byte)(255*Math.Clamp(alpha,0,1))), BlendMode = blend
        };
        canvas.DrawPath(path,paint);
    }

    private static float Wave(float cycle) => .5f+.5f*MathF.Sin(cycle*MathF.Tau);
}

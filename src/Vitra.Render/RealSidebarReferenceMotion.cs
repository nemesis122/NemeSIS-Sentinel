using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    private sealed record ReferenceRoutes(SKPoint[] Cpu, SKPoint[] Gpu, SKPoint[] Drive, SKPoint[] Down, SKPoint[] Up);

    private static SKPoint[] Route(params (int X, int Y)[] points) => points.Select(p => new SKPoint(p.X, p.Y)).ToArray();

    // Paths follow the visible glass channels in the same coordinates as the background.
    private static readonly ReferenceRoutes[] ReferenceMotion =
    [
        new(Route((139,128),(139,98),(152,84),(227,84),(241,97),(241,128)), Route((82,390),(248,390),(276,398),(346,393)), Route((140,563),(162,562),(179,543),(250,540)), Route((66,674),(85,670),(210,670)), Route((211,722),(85,722),(68,713))),
        new(Route((149,107),(158,96),(213,96),(224,111),(224,166),(214,178),(160,178)), Route((55,402),(158,402),(185,404),(309,402)), Route((76,534),(271,534)), Route((24,677),(109,677)), Route((350,677),(267,677))),
        new(Route((102,118),(112,107),(301,107),(311,101)), Route((92,437),(176,437),(200,434),(289,434)), Route((101,574),(119,553),(305,553)), Route((212,695),(234,680),(281,680),(299,695)), Route((174,701),(154,680),(109,680),(90,696))),
        new(Route((83,106),(233,106),(252,108),(323,108)), Route((156,348),(197,366),(214,406),(197,447),(156,466),(115,448),(99,407),(114,367),(156,348)), Route((144,586),(179,583),(183,572),(232,571)), Route((84,692),(228,692)), Route((228,716),(85,716))),
        new(Route((148,128),(151,140),(165,140),(173,133)), Route((85,371),(143,371),(194,369),(221,369)), Route((121,523),(292,523),(313,511),(315,484)), Route((156,631),(182,635),(206,655),(214,680)), Route((154,729),(127,722),(106,703),(101,680))),
        new(Route((145,122),(151,146),(187,149),(218,127)), Route((78,349),(264,349),(351,345)), Route((129,486),(204,486),(218,480),(245,480)), Route((74,651),(74,683),(88,704),(126,705),(143,687),(145,655)), Route((294,654),(294,685),(283,704),(249,706),(231,691),(231,654))),
        new(Route((112,108),(135,119),(244,119),(261,103)), Route((224,374),(69,372),(64,388),(87,400),(246,400)), Route((97,529),(126,528),(154,510),(220,509)), Route((287,602),(317,606),(346,627),(335,647),(291,655)), Route((88,680),(44,689),(26,706),(49,728),(97,735))),
        new(Route((131,113),(145,102),(171,102),(179,116),(178,144),(152,148)), Route((140,350),(273,350),(300,357),(351,354)), Route((162,514),(180,497),(231,496)), Route((23,182),(23,212),(25,237),(25,279),(25,338)), Route((25,687),(25,644),(26,612),(26,568))),
        new(Route((194,88),(228,105),(240,140),(225,175),(194,196),(166,180),(150,141),(165,105),(194,88)), Route((98,414),(265,414),(300,419),(336,419)), Route((112,546),(233,546)), Route((48,648),(103,648),(123,640),(241,640)), Route((257,671),(235,690),(134,690),(107,692),(47,692))),
        new(Route((146,119),(160,111),(212,111),(231,124)), Route((67,415),(220,415),(235,425),(293,426)), Route((146,550),(166,550),(179,525),(244,522)), Route((145,649),(207,649),(229,646),(251,634)), Route((249,675),(230,686),(203,689),(145,689))),
        new(Route((190,107),(190,150),(179,178),(177,218)), Route((86,478),(178,456),(322,419)), Route((73,615),(315,615)), Route((77,683),(180,683),(300,681)), Route((300,713),(181,710),(78,710))),
        new(Route((285,151),(300,155),(331,153),(347,150)), Route((251,431),(335,431)), Route((258,552),(314,552)), Route((104,658),(211,654),(266,657)), Route((268,700),(188,700),(108,700))),
        new(Route((87,196),(92,177),(141,167),(190,180),(230,170),(290,176)), Route((89,487),(174,479),(270,465)), Route((96,586),(127,586)), Route((117,679),(223,680),(302,678)), Route((305,712),(220,712),(115,711))),
        new(Route((53,152),(114,115),(167,137),(220,171),(269,142),(321,116)), Route((75,418),(153,414),(211,452),(271,462),(317,445)), Route((75,547),(272,547)), Route((73,683),(301,683)), Route((305,709),(76,709))),
        new([], Route((74,467),(170,465),(289,466)), Route((83,562),(300,562)), Route((302,712),(65,712)), Route((67,682),(302,681))),
        new(Route((93,122),(117,155),(149,176)), Route((81,440),(119,440)), Route((44,564),(75,564)), Route((120,660),(159,646),(197,668),(264,658)), Route((265,690),(213,702),(160,680),(118,693))),
        new(Route((85,180),(137,165),(189,149),(245,138),(296,114)), Route((82,434),(132,429),(150,407),(181,404)), Route((82,577),(163,577),(203,538),(278,538)), Route((92,651),(176,651),(228,665),(304,652)), Route((308,700),(222,702),(174,684),(82,698))),
        new(Route((60,117),(155,113),(302,113)), Route((194,397),(308,397)), Route((78,539),(174,539),(217,541),(247,538)), Route((72,654),(294,655)), Route((299,710),(71,710))),
        new(Route((104,154),(154,159),(231,158),(282,144)), Route((78,400),(180,396),(300,398)), Route((79,559),(293,559)), Route((227,650),(297,651),(323,674),(280,704),(185,707)), Route((181,654),(112,654),(63,678),(95,701),(153,701))),
        new(Route((87,105),(142,125),(198,155),(249,195),(296,199)), Route((62,457),(113,461),(154,443)), Route((105,566),(242,565)), Route((109,674),(209,673),(249,655),(307,656)), Route((308,700),(234,700),(195,719),(107,719)))
    ];

    private void DrawReferenceMotion()
    {
        var routes = ReferenceMotion[Variant - 1];
        var net = visual.Net;
        var drive = visual.Drives.FirstOrDefault();
        using (var restore = new SKAutoCanvasRestore(canvas))
        {
            if (Variant == 11) TransformCapillaryArtwork();
            Flow(routes.Cpu, ProcessorActivity(false), Water, "cpu", HeatLevel(visual.Cpu?.Temp));
            DrawReferenceVesselBubbles("cpu");
        }
        Flow(routes.Gpu, ProcessorActivity(true), Water, "gpu", HeatLevel(visual.Gpu?.Temp));
        DrawReferenceVesselBubbles("gpu");
        DriveFlow(routes.Drive, DriveLevel(drive, false), DriveLevel(drive, true));
        Flow(routes.Down, NetworkLevel(net?.DownBytesPerSecond, net?.LinkBitsPerSecond, net?.DownFill ?? 0), Teal, "rx");
        Flow(routes.Up, NetworkLevel(net?.UpBytesPerSecond, net?.LinkBitsPerSecond, net?.UpFill ?? 0), Brass, "tx");
    }

    private void DrawWorkshopArtMotion(Artwork art, string part, float activity, float heat = 0, float outActivity = 0)
    {
        if (HardwareConcept)
        {
            HardwareEffects(part, art.Region);
            return;
        }
        var bounds = ReferenceBounds(Variant, art.Image);
        var source = MapRect(ConceptCrop(part, Variant, art.Image), bounds, B(0, 0, 380, 760));
        var box = art.Region;
        if (box.IsEmpty) return;
        var routes = ReferenceMotion[Variant - 1];
        canvas.Save();
        canvas.ClipRect(box);
        canvas.Translate(box.Left, box.Top);
        canvas.Scale(box.Width / source.Width, box.Height / source.Height);
        canvas.Translate(-source.Left, -source.Top);
        DrawReferenceMechanisms(art.Image, bounds, part);
        switch (part)
        {
            case "cpu": Flow(routes.Cpu, activity, Water, part, heat); break;
            case "gpu": Flow(routes.Gpu, activity, Water, part, heat); break;
            case "drive": DriveFlow(routes.Drive, activity, outActivity); break;
            case "network":
                Flow(routes.Down, activity, Teal, "rx");
                Flow(routes.Up, outActivity, Brass, "tx");
                break;
        }
        DrawReferenceVesselBubbles(part);
        canvas.Restore();
    }

    private void DriveFlow(SKPoint[] points, float read, float write)
    {
        Flow(points, read, Teal, "read");
        Flow(points, write, Brass, "write", reverse: true);
    }

    private void Flow(SKPoint[] points, float activity, SKColor color, string part, float heat = 0, bool reverse = false)
    {
        if (points.Length < 2) return;
        bool sensorIdleAllowed = part is "cpu" or "gpu";
        // Drives and network keep a slow, faint pulse at rest, so an idle disk or link still looks alive.
        if (!sensorIdleAllowed) activity = Math.Max(activity, part is "read" or "rx" ? .07f : .04f);
        bool pulse = Moving;
        bool reflection = Moving && settings.FxSlosh && !sensorIdleAllowed && part != "write";
        if (!pulse && !reflection && heat <= 0) return;
        var panel = part switch
        {
            "read" or "write" => WidenedArtwork(Variant, "drive"),
            "rx" or "tx" => WidenedArtwork(Variant, "network"),
            _ => null
        };
        SKPoint Map(SKPoint point) => panel?.Map(point) ?? point;
        using var path = new SKPath();
        path.MoveTo(Map(points[0]));
        for (int i = 1; i < points.Length - 1; i++)
        {
            var point = Map(points[i]);
            var next = Map(points[i + 1]);
            path.QuadTo(point, new SKPoint((point.X + next.X) / 2, (point.Y + next.Y) / 2));
        }
        path.LineTo(Map(points[^1]));
        var routeBounds = path.Bounds;
        routeBounds.Inflate(8, 8);
        if (canvas.QuickReject(routeBounds)) return;
        SKColor liquid = Liquid(heat, color);
        if (heat > 0)
        {
            using var tint = new SKPaint
            {
                Color = liquid.WithAlpha((byte)(heat * 172)),
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 4.5f,
                StrokeCap = SKStrokeCap.Round,
                BlendMode = SKBlendMode.Color
            };
            canvas.DrawPath(path, tint);
        }
        if (!pulse && !reflection) return;
        using var measure = new SKPathMeasure(path, false);
        if (reflection) GlassReflection(measure, part == "tx" ? .42f : 0, liquid);
        if (Moving && EnhancedLegacy)
            DrawEnhancedLegacyRoute(measure, part, liquid, reverse || part == "tx");
        if (pulse)
        {
            // the graphics card's coolant runs calm at rest and clearly faster and brighter under load
            float speed = part == "gpu" ? .4f + 1.5f * activity : sensorIdleAllowed ? .54f + .86f * activity : .36f + 1.04f * activity;
            float phase = Phase.Of($"reference:{Variant}:{part}", time, speed);
            if (part == "gpu") { CoolantFlow(measure, phase, activity, liquid); if (activity > .3f) CoolantFlow(measure, phase + .17f, (activity - .3f) / .7f, liquid); }
            else if (sensorIdleAllowed) CoolantFlow(measure, phase, activity, liquid);
            else TrafficPulses(measure, phase + (reverse ? .42f : 0), activity, liquid, reverse);
        }
    }
}

using System.Collections.Concurrent;
using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>Wide hardware art uses the same layout, settings, readout and sweep as the other Mechanics cards.</summary>
internal static class HardwareHero
{
    private enum Reading { Temperature, Power, Drive, Network, Memory, Wafer, CpuLoad, CpuFan, Load }
    private sealed record DesignArt(Reading Reading, int Phases, bool Poster = true);
    private readonly record struct Value(string Label, string Text, Tone Tone, string Name = "", double Warning = 0,
        double? RealTemp = null, double? DisplayTemp = null);

    private static readonly Dictionary<string, DesignArt> Art = new(StringComparer.Ordinal)
    {
        ["rack"] = new(Reading.Temperature, 24, false), ["heatpipe"] = new(Reading.Temperature, 16, false),
        ["fiber-switch"] = new(Reading.Network, 16, false), ["server-psu"] = new(Reading.Power, 24),
        ["hot-swap-ssd"] = new(Reading.Drive, 16), ["hard-drive"] = new(Reading.Drive, 24),
        ["radial-blower"] = new(Reading.Temperature, 24), ["vapor-chamber"] = new(Reading.Temperature, 16),
        ["fiber-patch"] = new(Reading.Network, 16), ["gpu-vrm"] = new(Reading.Power, 16),
        ["ram-bank"] = new(Reading.Memory, 16), ["server-coolant"] = new(Reading.Temperature, 16),
        ["wafer-prober"] = new(Reading.Wafer, 16),
        ["liquid-metal-ring"] = new(Reading.CpuLoad, 16), ["fiber-splice"] = new(Reading.Network, 16),
        ["dual-tower-cooler"] = new(Reading.CpuFan, 16), ["sfp-transceiver"] = new(Reading.Network, 16),
        ["server-busbar"] = new(Reading.Power, 16),
        ["glass-twin"] = new(Reading.Temperature,16), ["glass-coil"] = new(Reading.CpuLoad,16),
        ["glass-u-ball"] = new(Reading.CpuLoad,16), ["glass-manifold"] = new(Reading.CpuLoad,16),
        ["glass-siphon"] = new(Reading.Temperature,16), ["glass-piston"] = new(Reading.CpuLoad,16),
        ["glass-coax"] = new(Reading.Temperature,16), ["glass-optical-ring"] = new(Reading.Network,16),
        ["glass-drop-ball"] = new(Reading.CpuLoad,16), ["glass-float"] = new(Reading.CpuLoad,16),
        ["bell-pendulum"] = new(Reading.CpuLoad,16), ["double-pendulum"] = new(Reading.Load,16),
        ["magnetic-pendulum"] = new(Reading.CpuLoad,16), ["newton-cradle"] = new(Reading.Load,16),
        ["pendulum-escape"] = new(Reading.CpuLoad,16)
    };
    private const string Prefix = "hardware-";
    private static readonly Dictionary<string, string> Resources = typeof(HardwareHero).Assembly.GetManifestResourceNames()
        .Where(x => x.StartsWith("hardware/", StringComparison.Ordinal))
        .ToDictionary(x => x.Replace('\\', '/'), StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<string, ReloadablePicture> Images = new(StringComparer.Ordinal);

    public static bool Has(string id)
    {
        if (!id.StartsWith(Prefix,StringComparison.Ordinal)) return false;
        string key = id[Prefix.Length..];
        return Art.TryGetValue(key,out var art) && Resources.ContainsKey(art.Poster
            ? $"hardware/{key}/poster.png" : $"hardware/{key}/0-00.webp");
    }

    private static SKImage Open(string name) => Images.GetOrAdd(name, key => new ReloadablePicture(() =>
    {
        using var stream = typeof(HardwareHero).Assembly.GetManifestResourceStream(Resources[key])
            ?? throw new InvalidDataException(key);
        using var data = SKData.Create(stream);
        return SKImage.FromEncodedData(data) ?? throw new InvalidDataException(key);
    })).Value;

    internal static SKImage Frame(string id, int level, int frame) => Open($"hardware/{id}/{level}-{frame:00}.webp");

    public static bool Draw(SKCanvas canvas, Ink ink, Palette palette, VitraSettings settings, Readout live,
        Readout visual, string hero, SKRect area, float time, float minText, Action<SKRect,bool> paintStrip)
    {
        string id = hero[Prefix.Length..];
        var definition = Art[id];
        float scale = Math.Min(area.Width / 356f, area.Height / 284f);
        if (!float.IsFinite(scale) || scale <= 0) return false;
        float cx = area.MidX, top = area.MidY - 142 * scale;
        bool motion = settings.Animation && settings.FxHeroMotion;
        var (left, right) = Readings(definition.Reading, palette, live, visual);
        bool strips = settings.TextStrips && !settings.Horizontal && area.Width >= 243 && area.Height >= 156;
        bool showNames = settings.ShowHardwareNames && (left.Name.Length>0 || right.Name.Length>0);
        SKRect artBounds = strips
            ? new(area.Left+11,area.Top+32,area.Right-11,area.Bottom-(showNames?27:12))
            : new(cx - 172 * scale, top + 33 * scale, cx + 172 * scale, top + 225 * scale);
        var (leftLoad, rightLoad) = Signals(definition.Reading, live, Unit(visual.DesignSweepAmount));
        float leftHeat = settings.TempGradient ? Thermal(visual.Cpu) : 0;
        float rightHeat = settings.TempGradient ? Thermal(visual.Gpu) : 0;

        using var paint = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.High };
        canvas.Save();
        canvas.ClipRect(area, antialias: true);
        if (definition.Poster)
        {
            var poster = Open($"hardware/{id}/poster.png");
            var fitted = Fit(poster, artBounds);
            canvas.DrawImage(poster, fitted, paint);
            if (motion)
                HardwareDetails.Draw(canvas, poster, fitted, id, time, leftLoad, rightLoad, leftHeat, rightHeat, settings, paint);
        }
        else
        {
            float leftLevel = id == "heatpipe" ? leftHeat : leftLoad;
            float rightLevel = id == "heatpipe" ? rightHeat : rightLoad;
            float bufferedLeft = motion ? Speed(id + ":L",time,id == "fiber-switch" ? Math.Max(leftLoad,rightLoad) : leftLoad) : 0;
            float bufferedRight = motion ? Speed(id + ":R",time,rightLoad) : 0;
            float baseSpeed = id == "fiber-switch" ? .59f : .58f;
            float lp = motion ? Phase.Of(id + ":L",time,baseSpeed+1.10f*bufferedLeft) : 0;
            float rp = motion ? Phase.Of(id + ":R",time,baseSpeed+1.10f*bufferedRight) : 0;
            var fit = Fit(Frame(id,0,0),artBounds);
            if (id == "fiber-switch")
                DrawBaked(canvas,id,definition.Phases,fit,paint,Math.Max(leftLevel,rightLevel),lp);
            else
            {
                DrawSide(false,leftLevel,lp);
                DrawSide(true,rightLevel,rp);
                void DrawSide(bool rightSide,float level,float phase)
                {
                    canvas.Save();
                    canvas.ClipRect(rightSide ? new SKRect(fit.MidX,fit.Top,fit.Right,fit.Bottom)
                        : new SKRect(fit.Left,fit.Top,fit.MidX,fit.Bottom));
                    DrawBaked(canvas,id,definition.Phases,fit,paint,level,phase);
                    canvas.Restore();
                }
            }
        }
        canvas.Restore();

        float readable = minText / Math.Max(.5f, ink.Scale);
        if (strips)
        {
            paintStrip(new SKRect(area.Left+7,area.Top+4,area.Right-7,area.Top+26),true);
            if(showNames)paintStrip(new SKRect(area.Left+7,area.Bottom-22,area.Right-7,area.Bottom-3),false);
            var glass=new Glass(canvas,time);
            void StripText(Value value,float x)
            {
                float headingSize=Math.Max(12.5f,readable),valueSize=Math.Max(15,readable);
                float half=area.Width*.5f, start=x+17;
                float baseline=area.Top+20;
                if(value.DisplayTemp!=null || value.RealTemp!=null)
                {
                    glass.Dot(start+1,baseline-5,value.RealTemp);
                    start+=12;
                }
                float headingWidth=Math.Min(Ink.Measure(value.Label,Fonts.LabelBold,headingSize),half*.39f);
                ink.Text(value.Label,start,baseline,Fonts.LabelBold,headingSize,palette.Heading(value.Tone),maxWidth:headingWidth);
                SKColor colour=settings.TempGradient && value.DisplayTemp is double t ? Fx.TempColour(t) : palette.Value;
                float leftValue=start+headingWidth+7;
                ink.Text(value.Text,leftValue,baseline,Fonts.NumberBold,valueSize,Palette.Warned(colour,value.Warning),
                    maxWidth:Math.Max(1,x+half-leftValue-9));
                if(showNames && value.Name.Length>0)
                    ink.Text(value.Name,x+half/2,area.Bottom-7.5f,Fonts.LabelSemi,Math.Max(12.5f,readable),palette.Label,Align.Center,maxWidth:half-20);
            }
            StripText(left,area.Left);
            StripText(right,area.MidX);
            return true;
        }
        float columnWidth = Math.Max(1,175*scale - 7);
        void Text(Value value, float x)
        {
            float labelSize = Math.Max(12.8f * scale, readable);
            ink.Text(value.Label,x,top+24*scale,Fonts.LabelBold,labelSize,palette.Heading(value.Tone),Align.Center,maxWidth:columnWidth);
            ink.Text(value.Text,x,top+252*scale,Fonts.NumberBold,Math.Max(22*scale,readable),
                Palette.Warned(palette.Value,value.Warning),Align.Center,maxWidth:columnWidth);
            if (settings.ShowHardwareNames && value.Name.Length > 0 && area.Height > 160 && columnWidth >= 55)
                ink.Text(value.Name,x,top+270*scale,Fonts.LabelSemi,Math.Max(11.7f*scale,readable),palette.Label,Align.Center,maxWidth:columnWidth);
        }
        Text(left,cx-89*scale);
        Text(right,cx+89*scale);
        return true;
    }

    private static SKRect Fit(SKImage image,SKRect box)
    {
        float s=Math.Min(box.Width/image.Width,box.Height/image.Height);
        float w=image.Width*s,h=image.Height*s;
        return SKRect.Create(box.MidX-w/2,box.MidY-h/2,w,h);
    }

    private static void DrawBaked(SKCanvas canvas,string id,int count,SKRect box,SKPaint paint,float level,float phase)
    {
        float p=(phase-MathF.Floor(phase))*count;
        int first=(int)p % count,second=(first+1)%count;
        Studio.DrawBlend(canvas,box,paint,(Frame(id,0,first),Frame(id,0,second),Frame(id,1,first),Frame(id,1,second)),p-MathF.Floor(p),level);
    }

    [ThreadStatic] private static Dictionary<string,(float Time,float Speed)>? rates;

    private static float Speed(string key,float time,float target)
    {
        rates ??= new();
        float speed=target;
        if (rates.TryGetValue(key,out var previous) && time>=previous.Time && time-previous.Time<1)
        {
            float response=target>previous.Speed ? .15f : .25f;
            speed=previous.Speed+(target-previous.Speed)*(1-MathF.Exp(-(time-previous.Time)/response));
        }
        rates[key]=(time,speed);
        return speed;
    }

    private static float Unit(double amount) => double.IsFinite(amount) ? (float)Math.Clamp(amount,0,1) : 0;
    private static float Thermal(Hero? hero) => Unit(((hero?.Temp ?? 40) - 40) / 50);

    private static (float Left,float Right) Signals(Reading reading,Readout r,float sweep)
    {
        double left, right;
        switch (reading)
        {
            case Reading.Network:
                left = NetworkLoad(r.Net?.DownBytesPerSecond,r.Net?.LinkBitsPerSecond,r.Net?.DownFill);
                right = NetworkLoad(r.Net?.UpBytesPerSecond,r.Net?.LinkBitsPerSecond,r.Net?.UpFill);
                break;
            case Reading.Drive:
                var drive = r.Drives.FirstOrDefault();
                left = drive?.ReadFill ?? 0;
                right = drive?.WriteFill ?? 0;
                break;
            case Reading.Power:
                left = Find(r.CpuRows,"cpu.power")?.Fill ?? 0;
                right = Find(r.GpuRows,".power")?.Fill ?? 0;
                break;
            case Reading.Memory:
                left = right = r.Ram?.Fill ?? 0;
                break;
            case Reading.CpuLoad:
                left = right = Find(r.CpuRows,"cpu.load")?.Fill ?? r.Cpu?.Fill ?? 0;
                break;
            case Reading.CpuFan:
                left = right = r.CpuRows.FirstOrDefault(x=>x.Tone==Tone.Fan)?.Fill ?? Find(r.CpuRows,"cpu.load")?.Fill ?? 0;
                break;
            default:
                left = Find(r.CpuRows,"cpu.load")?.Fill ?? r.Cpu?.Fill ?? 0;
                right = Find(r.GpuRows,".load")?.Fill ?? r.Gpu?.Fill ?? 0;
                break;
        }
        left = Unit(left);
        right = Unit(right);
        return (Unit(left+(1-left)*sweep),Unit(right+(1-right)*sweep));
    }

    private static double NetworkLoad(double? bytes,double? link,double? fill) => bytes is > 0
        ? link is > 0 ? bytes.Value*8/link.Value : fill ?? 0 : 0;

    private static Row? Find(IReadOnlyList<Row> rows,string suffix) => rows.FirstOrDefault(row => row.Key.EndsWith(suffix,StringComparison.Ordinal));
    private static string Label(string? value) => string.IsNullOrWhiteSpace(value) ? "—" : value;
    private static string Text(Row? row) => row is null ? "—" : $"{row.Value} {row.Unit}";
    private static string Metric(double? value,string format,string unit) => value is double n && double.IsFinite(n) ? $"{n.ToString(format)}{unit}" : "—";
    private static string ShortName(string name) => name.Replace("AMD ","").Replace("NVIDIA GeForce ","");

    private static (Value Left, Value Right) Readings(Reading mode,Palette palette,Readout live,Readout visual)
    {
        string cpu = ShortName(live.CpuName), gpu = ShortName(live.GpuName);
        var core = new Value("CPU",Metric(visual.Cpu?.Temp,"0","°C"),Tone.Cpu,cpu,palette.TempK(live.Cpu?.Temp),live.Cpu?.Temp,visual.Cpu?.Temp);
        var graphics = new Value("GPU",Metric(visual.Gpu?.Temp,"0","°C"),Tone.Gpu,gpu,palette.TempK(live.Gpu?.Temp),live.Gpu?.Temp,visual.Gpu?.Temp);
        var drive = live.Drives.FirstOrDefault();
        return mode switch
        {
            Reading.Power => (new("CPU",Text(Find(live.CpuRows,"cpu.power")),Tone.Cpu,cpu),new("GPU",Text(Find(live.GpuRows,".power")),Tone.Gpu,gpu)),
            Reading.Drive => (new("READ",Label(drive?.Read),Tone.Drive,drive?.Name??""),new("WRITE",Label(drive?.Write),Tone.Up,drive?.Letters??"")),
            Reading.Network => (new("DOWN",Metric(live.Net?.DownBytesPerSecond/125000,"0.#"," Mbit/s"),Tone.Down,live.Net?.Name??""),
                new("UP",Metric(live.Net?.UpBytesPerSecond/125000,"0.#"," Mbit/s"),Tone.Up)),
            Reading.Memory => (new("RAM",Text(live.Ram),Tone.Ram),new("FREE",Metric(live.RamAvailableGb,"0.0"," GB"),Tone.Drive)),
            Reading.Wafer => (new("CPU",Text(Find(live.CpuRows,"cpu.load")),Tone.Cpu,cpu),graphics),
            Reading.CpuLoad => (core,new("LOAD",Text(Find(live.CpuRows,"cpu.load")),Tone.Load)),
            Reading.CpuFan => (core,new("FAN",Text(live.CpuRows.FirstOrDefault(x=>x.Tone==Tone.Fan)),Tone.Fan)),
            Reading.Load => (new("CPU LOAD",Text(Find(live.CpuRows,"cpu.load")),Tone.Cpu),
                new("GPU LOAD",Text(Find(live.GpuRows,".load")),Tone.Gpu)),
            _ => (core,graphics)
        };
    }
}

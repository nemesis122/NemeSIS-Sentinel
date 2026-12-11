using Vitra.Core;
using Xunit;

public class BlendTests
{
    [Fact]
    public void Values_glide_and_texts_are_the_newest()
    {
        var a = new Readout { Cpu = new Hero("cpu", "CPU", "x", 40, .4, Tone.Cpu), CpuRows = new[] { new Row("cpu.load", "Load", "10", "%", .1, Tone.Load) }, Fans = new[] { new FanRow("f", "Fan", 600, .3) } };
        var b = new Readout { Cpu = new Hero("cpu", "CPU", "x", 80, .8, Tone.Cpu), CpuRows = new[] { new Row("cpu.load", "Load", "90", "%", .9, Tone.Load) }, Fans = new[] { new FanRow("f", "Fan", 1000, .7) } };
        var m = ReadoutBlend.Blend(a, b, .5);
        Assert.Equal(60, m.Cpu!.Temp!.Value, 3);
        Assert.Equal(.5, m.CpuRows[0].Fill, 3);
        Assert.Equal("90", m.CpuRows[0].Value);
        Assert.Equal(800, m.Fans[0].Rpm, 3);
        Assert.Same(b, ReadoutBlend.Blend(a, b, 1));
    }
    [Fact]
    public void Sweep_goes_to_full_scale_and_keeps_the_texts()
    {
        var set = new VitraSettings(); var rb = new ReadoutBuilder();
        rb.Build(Vitra.Render.Profiles.Get("amd-nvidia", 0), set); var r = rb.Build(Vitra.Render.Profiles.Get("amd-nvidia", 1), set);
        Assert.Same(r, ReadoutBlend.Sweep(r, 0));
        var full = ReadoutBlend.Sweep(r, 1);
        Assert.Equal(99, full.Cpu!.Temp);
        Assert.Equal(.99, full.Cpu.Fill, 3);
        Assert.All(full.CpuRows, x => Assert.True(x.Fill >= .99));
        Assert.Equal(r.CpuRows.Select(x => x.Value), full.CpuRows.Select(x => x.Value));
        Assert.Equal(r.Drives.Count, full.Drives.Count);
    }
}

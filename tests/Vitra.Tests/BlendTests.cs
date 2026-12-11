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
}

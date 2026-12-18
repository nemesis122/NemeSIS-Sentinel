using System.Collections.Generic;

namespace Vitra.Core;

public sealed record CpuInfo(string Name, double? Temperature, double? Load, IReadOnlyList<double> CoreLoads, double? ClockMhz, double? PowerW, double? Voltage, double? FanRpm)
{
    /// <summary>The core loads are per logical processor ("Thread #n") rather than per physical core.</summary>
    public bool CoreLoadsAreThreads { get; init; }
}

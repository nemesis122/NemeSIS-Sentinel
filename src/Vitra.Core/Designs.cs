namespace Vitra.Core;

/// <summary>The effect that moves inside the liquid of a design.</summary>
public enum LiquidEffect { Bubbles, Vortex, Jelly, Glitter, Snow, Fizz }

/// <summary>One Sentinel design. Every design shares the glass lower part; only the hero shape at the top
/// (CPU and GPU temperature) and the effect in the liquid differ.</summary>
public sealed record Design(string Id, string Name, string Hero, LiquidEffect Effect, string Family)
{
    /// <summary>The lower part this design brings along: "glass" or "rgb" (RGB hardware).</summary>
    public string Lower { get; init; } = "glass";
}

public static class Designs
{
    public static readonly IReadOnlyList<Design> All = new[]
    {
        new Design("glass-cylinders", "Glass Cylinders", "cylinder", LiquidEffect.Bubbles, "Lumen favourites"),
        new Design("vortex-tubes", "Vortex Tubes", "capsule", LiquidEffect.Vortex, "Lumen favourites"),
        new Design("jelly-tubes", "Jelly Tubes", "testtube", LiquidEffect.Jelly, "Lumen favourites"),
        new Design("glitter-tubes", "Glitter Tubes", "testtube", LiquidEffect.Glitter, "Lumen favourites"),
        new Design("ringed-planets", "Ringed Planets", "planet", LiquidEffect.Bubbles, "Lumen favourites"),
        new Design("snow-globe", "Snow Globe", "snowglobe", LiquidEffect.Snow, "New shapes"),
        new Design("perfume-flacon", "Perfume Flacon", "perfume", LiquidEffect.Glitter, "New shapes"),
        new Design("nautilus", "Nautilus", "nautilus", LiquidEffect.Bubbles, "New shapes"),
        new Design("fiber-optic", "Fiber Optic", "fiber", LiquidEffect.Glitter, "New shapes"),
        new Design("jellyfish", "Jellyfish", "jellyfish", LiquidEffect.Jelly, "New shapes"),
        new Design("geode", "Geode", "geode", LiquidEffect.Glitter, "New shapes"),
        new Design("crystal-chandelier", "Crystal Chandelier", "chandelier", LiquidEffect.Glitter, "New shapes"),
        new Design("iceberg", "Iceberg", "iceberg", LiquidEffect.Bubbles, "New shapes"),
        new Design("bubble-column", "Bubble Column", "bubblecolumn", LiquidEffect.Bubbles, "Water"),
        new Design("rotameter", "Rotameter", "rotameter", LiquidEffect.Bubbles, "Water"),
        new Design("spirit-level", "Spirit Level", "spiritlevel", LiquidEffect.Bubbles, "Water"),
        new Design("rainbow-layers", "Rainbow Layers", "rainbow", LiquidEffect.Bubbles, "Water"),
        new Design("gas-bubbler", "Gas Bubbler", "bubbler", LiquidEffect.Bubbles, "Water"),
        new Design("swan-neck", "Swan Neck", "swanneck", LiquidEffect.Bubbles, "Water"),
        new Design("fizz", "Fizz", "fizz", LiquidEffect.Fizz, "Water"),
        new Design("hydrometer", "Hydrometer", "hydrometer", LiquidEffect.Bubbles, "Water"),
        new Design("rgb-rig", "RGB Rig", "rig", LiquidEffect.Bubbles, "RGB hardware") { Lower = "rgb" },
        new Design("rgb-waterblock", "RGB Waterblock", "gpublock", LiquidEffect.Bubbles, "RGB hardware") { Lower = "rgb" },
        new Design("pump-head-infinity", "Pump Head Infinity", "pumphead", LiquidEffect.Bubbles, "RGB hardware") { Lower = "rgb" },
        new Design("glass-nvme", "Glass NVMe", "nvme", LiquidEffect.Bubbles, "RGB hardware") { Lower = "rgb" },
        new Design("rgb-fans", "RGB Fans", "fanhero", LiquidEffect.Bubbles, "RGB hardware") { Lower = "rgb" },
        new Design("distro-plate", "Distro Plate", "distro", LiquidEffect.Bubbles, "RGB hardware") { Lower = "rgb" },
        new Design("rgb-reservoir", "RGB Reservoir", "reservoir", LiquidEffect.Bubbles, "RGB hardware") { Lower = "rgb" },
        new Design("chip-dome", "Chip Dome", "chipdome", LiquidEffect.Bubbles, "RGB hardware") { Lower = "rgb" },
    };

    public static Design Get(string? id) => All.FirstOrDefault(d => d.Id == id) ?? All[0];
}

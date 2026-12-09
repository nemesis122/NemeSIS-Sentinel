namespace Vitra.Core;

/// <summary>The effect that moves inside the liquid of a design.</summary>
public enum LiquidEffect { Bubbles, Vortex, Jelly, Glitter, Snow, Fizz }

/// <summary>One Sentinel design. Every design shares the glass lower part; only the hero shape at the top
/// (CPU and GPU temperature) and the effect in the liquid differ.</summary>
public sealed record Design(string Id, string Name, string Hero, LiquidEffect Effect, string Family)
{
    /// <summary>The lower part this design brings along: "glass", "rgb" (RGB hardware) or "3d" (real 3D).</summary>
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
        new Design("3d-coolant-loop", "Coolant Loop", "res", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-immersion-tank", "Immersion Tank", "tank", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-waterblocks", "Waterblocks", "blocks", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-server-rack", "Server Rack", "rack", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-glass-tower", "Glass Tower", "tower", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-distro-plate", "Distro Plate 3D", "distro", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-pump-display", "Pump Display", "pump", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-test-tube-rack", "Test Tube Rack", "tubes", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-twin-turbines", "Twin Turbines", "turbines", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-nixie-tubes", "Nixie Tubes", "nixie", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-plasma-globes", "Plasma Globes", "plasma", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-edison-bulbs", "Edison Bulbs", "edison", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-glass-helix", "Glass Helix", "helix", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-lava-lamps", "Lava Lamps", "lava", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-lab-flasks", "Lab Flasks", "flask", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-crystal-orbs", "Crystal Orbs", "orbs", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-apothecary-jars", "Apothecary Jars", "jars", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-glass-cookpots", "Glass Cookpots", "pots", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-measuring-cylinders", "Measuring Cylinders", "measure", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-tube-organ", "Tube Organ", "organ", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-bulb-chain", "Bulb Chain", "chain", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-crystal-cylinders", "Crystal Cylinders", "crystal", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-hardline-loop", "Hardline Loop", "hardline", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-edge-lit-acrylic", "Edge-Lit Acrylic", "edgelit", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-flow-meter", "Flow Meter", "flowmeter", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-round-flask", "Round Flask Pro", "roundflask", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-hex-prism", "Hex Prism", "hexprism", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-glass-v8", "Glass V8", "v8", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-glass-leaf", "Glass Leaf", "leaf", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-mountain-lake", "Mountain Lake", "lake", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-flower-vase", "Flower Vase", "vase", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-water-drop", "Water Drop", "drop", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-glass-bottle", "Glass Bottle Pro", "bottle", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-capsule-pro", "Capsule Pro", "capsulepro", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-u-tube", "U-Tube", "utube", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-double-wall", "Double Wall", "doublewall", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-helix-pair", "Helix Pair", "helixpair", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-ampoule", "Ampoule", "ampoule", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-liquid-light", "Liquid Light", "liquidlight", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-floating-spheres", "Floating Spheres", "floating", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-glass-radiator", "Glass Radiator", "radiatorglass", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-vu-meter", "VU Meter", "vu", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-speaker-pulse", "Speaker Pulse", "speaker", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-battery-cells", "Battery Cells", "battery", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-crystal-cluster", "Crystal Cluster", "crystals", LiquidEffect.Glitter, "Real 3D") { Lower = "3d" },
        new Design("3d-galileo", "Galileo Thermometer", "galileo", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-bubble-column", "Bubble Column", "bubblecol", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-spirit-level", "Spirit Level", "level", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-vortex", "Vortex", "vortex", LiquidEffect.Vortex, "Real 3D") { Lower = "3d" },
        new Design("3d-coil-condenser", "Coil Condenser", "condenser", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-drip-timer", "Drip Timer", "drip", LiquidEffect.Bubbles, "Real 3D") { Lower = "3d" },
        new Design("3d-cut-crystal", "Cut Crystal", "cutcrystal", LiquidEffect.Glitter, "Real 3D") { Lower = "3d" },
        new Design("3d-ice-cylinder", "Ice Cylinder", "ice", LiquidEffect.Fizz, "Real 3D") { Lower = "3d" },
    };

    public static Design Get(string? id) => All.FirstOrDefault(d => d.Id == id) ?? All[0];
    public static bool Is3D(this Design d) => d.Family == "Real 3D";
}

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    private sealed record BankSurfaceLevels(float[] Cpu, float[] Gpu, float[] Drive, float[] Network);

    // The photographed waterline in each glass window, measured from its top edge.
    private static readonly Dictionary<string, BankSurfaceLevels> BankSurfaces = new(StringComparer.Ordinal)
    {
        ["glassworks-coolant-twin-columns"] = new([0.438f, 0.672f], [0.296f], [0.348f], [0.300f, 0.540f]),
        ["glassworks-coolant-horizontal-loop"] = new([0.241f, 0.464f], [0.194f], [0.263f], [0.235f, 0.353f]),
        ["glassworks-coolant-copper-foundry"] = new([0.433f, 0.694f], [0.278f], [0.348f], [0.308f, 0.519f]),
        ["glassworks-coolant-cryogenic-array"] = new([0.370f, 0.593f], [0.436f], [0.400f], [0.286f, 0.472f]),
        ["glassworks-coolant-prism-reservoir"] = new([0.400f, 0.620f], [0.313f], [0.323f], [0.375f, 0.458f]),
        ["glassworks-coolant-triple-canister"] = new([0.449f, 0.448f, 0.612f], [0.222f], [0.348f], [0.176f, 0.368f]),
        ["glassworks-coolant-pressure-station"] = new([0.390f, 0.695f], [0.390f], [0.360f], [0.250f, 0.625f]),
        ["glassworks-coolant-vapor-vault"] = new([0.448f, 0.638f], [0.242f], [0.379f], [0.300f, 0.419f]),
        ["glassworks-coolant-tidal-duplex"] = new([0.511f, 0.682f], [0.333f, 0.350f], [0.444f], [0.222f, 0.389f]),
        ["glassworks-coolant-reservoir-rack"] = new([0.412f, 0.603f], [0.222f, 0.222f], [0.379f], [0.333f, 0.583f]),
        ["glassworks-coolant-socket-block"] = new([0.487f], [0.413f], [0.162f], [0.310f, 0.345f]),
        ["glassworks-coolant-immersion-slot"] = new([0.455f], [0.443f, 0.443f, 0.430f], [0.250f], [0.600f, 0.600f]),
        ["glassworks-coolant-manifold-grid"] = new([0.271f, 0.292f], [0.257f, 0.257f], [0.267f, 0.267f], [0.217f, 0.269f]),
    };

    private float? BankSurface(string part, int index)
    {
        if (!BankSurfaces.TryGetValue(design.Id, out var levels)) return null;
        return part switch
        {
            "cpu" => levels.Cpu[index],
            "gpu" => levels.Gpu[index],
            "drive" => levels.Drive[index],
            _ => levels.Network[index]
        };
    }
}

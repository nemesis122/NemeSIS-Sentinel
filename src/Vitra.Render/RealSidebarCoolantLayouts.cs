using SkiaSharp;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    // Pixel bounds in each art plate, in CPU, cores, GPU, drive and network order.
    private sealed record BankLayout(SKRect[] Cpu, SKRect[] Core, SKRect[] Gpu, SKRect[] Drive, SKRect[] Network);

    private static readonly Dictionary<string, BankLayout> BankLayouts = new(StringComparer.Ordinal)
    {
        ["glassworks-coolant-twin-columns"] = new([new(96, 141, 268, 362), new(458, 141, 627, 362)], [new(11, 31, 30, 161)], [new(106, 55, 616, 148)], [new(182, 41, 489, 121)], [new(186, 48, 261, 220), new(461, 48, 530, 220)]),
        ["glassworks-coolant-horizontal-loop"] = new([new(110, 55, 293, 155), new(434, 58, 613, 155)], [new(11, 33, 30, 170)], [new(131, 72, 596, 196)], [new(162, 45, 572, 110)], [new(165, 38, 558, 97), new(165, 155, 558, 214)]),
        ["glassworks-coolant-copper-foundry"] = new([new(79, 107, 241, 314), new(475, 107, 641, 321)], [new(11, 31, 30, 158)], [new(169, 58, 551, 183)], [new(155, 35, 499, 114)], [new(144, 56, 286, 145), new(448, 56, 565, 149)]),
        ["glassworks-coolant-cryogenic-array"] = new([new(93, 145, 282, 331), new(441, 145, 623, 331)], [new(11, 31, 30, 161)], [new(172, 48, 548, 183)], [new(182, 34, 503, 121)], [new(158, 76, 306, 196), new(413, 76, 561, 200)]),
        ["glassworks-coolant-prism-reservoir"] = new([new(76, 141, 262, 314), new(462, 141, 648, 314)], [new(11, 31, 30, 158)], [new(141, 69, 589, 180)], [new(193, 41, 548, 148)], [new(120, 69, 269, 152), new(444, 69, 596, 152)]),
        ["glassworks-coolant-triple-canister"] = new([new(89, 137, 206, 306), new(296, 79, 420, 310), new(520, 137, 637, 306)], [new(11, 32, 30, 164)], [new(155, 65, 565, 190)], [new(179, 38, 541, 117)], [new(203, 35, 513, 93), new(200, 152, 513, 217)]),
        ["glassworks-coolant-pressure-station"] = new([new(86, 155, 244, 359), new(489, 155, 627, 359)], [new(11, 32, 30, 166)], [new(144, 55, 579, 196)], [new(175, 34, 568, 120)], [new(134, 52, 279, 162), new(437, 52, 582, 162)]),
        ["glassworks-coolant-vapor-vault"] = new([new(110, 134, 213, 334), new(503, 134, 606, 334)], [new(11, 33, 30, 170)], [new(144, 49, 586, 162)], [new(172, 34, 551, 134)], [new(162, 52, 310, 155), new(420, 45, 561, 152)]),
        ["glassworks-coolant-tidal-duplex"] = new([new(62, 94, 310, 249), new(413, 94, 651, 245)], [new(11, 31, 30, 161)], [new(175, 38, 541, 111), new(175, 149, 541, 217)], [new(169, 42, 489, 135)], [new(72, 107, 303, 169), new(417, 107, 648, 169)]),
        ["glassworks-coolant-reservoir-rack"] = new([new(189, 96, 324, 330), new(413, 96, 527, 330)], [new(11, 31, 30, 160)], [new(169, 65, 537, 127), new(169, 158, 537, 220)], [new(182, 38, 530, 138)], [new(148, 59, 269, 183), new(444, 59, 565, 183)]),
        ["glassworks-coolant-socket-block"] = new([new(166, 51, 331, 168)], [new(5, 17, 19, 83)], [new(102, 51, 396, 114)], [new(137, 20, 320, 57)], [new(127, 27, 203, 56), new(305, 27, 382, 56)]),
        ["glassworks-coolant-immersion-slot"] = new([new(128, 39, 353, 173)], [new(5, 17, 19, 83)], [new(127, 37, 185, 116), new(224, 37, 283, 116), new(320, 37, 378, 116)], [new(163, 15, 373, 51)], [new(153, 14, 193, 74), new(214, 14, 254, 74)]),
        ["glassworks-coolant-manifold-grid"] = new([new(134, 122, 237, 170), new(259, 122, 359, 170)], [new(5, 17, 21, 83)], [new(167, 33, 315, 68), new(238, 80, 381, 115)], [new(131, 21, 236, 51), new(273, 21, 377, 51)], [new(129, 29, 341, 52), new(129, 71, 342, 97)]),
    };
}

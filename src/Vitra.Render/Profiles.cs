using Vitra.Core;

namespace Vitra.Render;

/// <summary>Demo PCs for screenshots, thumbnails and the layout tests. Never real user values.</summary>
public static class Profiles
{
    public static readonly string[] Names = { "amd-nvidia", "intel-laptop", "two-gpus", "many-sensors", "limited" };

    public static Snapshot Get(string name, int tick = 0)
    {
        double w = Math.Sin(tick / 7.0);
        double[] Cores(int n) => Enumerable.Range(0, n).Select(i => Math.Clamp(30 + 30 * Math.Sin(i * 1.7 + tick / 3.0) + (i % 5 == 0 ? 25 : 0), 1, 100)).ToArray();
        var time = new DateTime(2026, 12, 9, 21, 47, 0).AddSeconds(tick);
        switch (name)
        {
            case "intel-laptop":
                return new Snapshot(time, new CpuInfo("Intel Core Ultra 7 155H", 71 + w * 3, 38, Cores(8), 3120, 28, 0.98, null),
                    new[] { new GpuInfo("igpu", "Intel Arc Graphics", 64, null, 22, 1650, 9.5, null, 1400, 8192) { Integrated = true } },
                    new MemoryInfo(11.2, 16), new[] { new DiskInfo("c", "Samsung PM9A1", 44, 71, 2.1e6, 0.3e6) { Letters = "C:" } },
                    new NetworkInfo("Wi-Fi", 3.2e6, 0.4e6, 1.2e9, "192.0.2.4"), SensorAccess.Full)
                { Fans = new[] { new FanInfo("CPU", 3100, null) } };
            case "two-gpus":
                return new Snapshot(time, new CpuInfo("Intel Core i9-14900K", 74 + w * 4, 63, Cores(24), 5480, 212, 1.32, 1480),
                    new[]
                    {
                        new GpuInfo("g0", "NVIDIA GeForce RTX 4090", 69, 81, 97, 2745, 412, 1890, 18.2 * 1024, 24 * 1024) { MemoryJunction = 84 },
                        new GpuInfo("g1", "NVIDIA GeForce RTX 3060", 48, 57, 12, 1410, 41, 0, 1.1 * 1024, 12 * 1024),
                        new GpuInfo("ig", "Intel UHD Graphics 770", 51, null, 3, 300, 2, null, 200, 2048) { Integrated = true },
                    },
                    new MemoryInfo(41.6, 64),
                    new[]
                    {
                        new DiskInfo("c", "Samsung 990 Pro 2TB", 46, 41, 120e6, 30e6) { Letters = "C:" },
                        new DiskInfo("d", "WD Black SN850X 4TB", 41, 77, 0, 0) { Letters = "D:" },
                        new DiskInfo("e", "Crucial MX500", 35, 60, 0, 1.2e6) { Letters = "E:" },
                        new DiskInfo("f", "Seagate Barracuda", 38, 88, 0, 0) { Letters = "F:" },
                    },
                    new NetworkInfo("Ethernet 10G", 410e6, 22e6, 1e10, "192.0.2.9"), SensorAccess.Full)
                { Fans = new[] { new FanInfo("CPU", 1480, 55), new FanInfo("Pump", 2900, 100), new FanInfo("Sys 1", 980, 40), new FanInfo("Sys 2", 1010, 40), new FanInfo("Sys 3", 0, 0), new FanInfo("Sys 4", 760, 30), new FanInfo("Sys 5", 640, 25) } };
            case "many-sensors":
            {
                var s = Get("two-gpus", tick);
                return s with
                {
                    Cpu = new CpuInfo("AMD Ryzen Threadripper 7980X", 68, 81, Cores(64), 4900, 350, 1.21, 1600),
                    Disks = Enumerable.Range(0, 6).Select(i => new DiskInfo("d" + i, "NVMe Drive " + (i + 1), 40 + i, 30 + i * 10, i == 0 ? 80e6 : 0, 0) { Letters = (char)('C' + i) + ":" }).ToList(),
                    Fans = Enumerable.Range(1, 10).Select(i => new FanInfo(i == 1 ? "CPU" : i == 2 ? "Pump" : "Sys " + (i - 2), i == 10 ? 0 : 600 + i * 90, null)).ToList(),
                    BoardTemps = new[] { new TempReading("System", 38), new TempReading("Chipset", 52), new TempReading("VRM MOS", 61) },
                };
            }
            case "limited":
                return new Snapshot(time, new CpuInfo("AMD Ryzen 5 5600", null, 12, Cores(12), 3700, null, null, null),
                    new[] { new GpuInfo("g0", "AMD Radeon RX 6600", null, null, 4, 500, null, null, 900, 8192) },
                    new MemoryInfo(7.9, 16), new[] { new DiskInfo("c", "Kingston A2000", null, 55, 0, 0) { Letters = "C:" } },
                    new NetworkInfo("Ethernet", 12e3, 4e3, 1e9, null), SensorAccess.Limited);
            default:
                return new Snapshot(time, new CpuInfo("AMD Ryzen 9 7950X", 62 + w * 3, 47, Cores(16), 4820, 118, 1.184, 1240),
                    new[]
                    {
                        new GpuInfo("g0", "NVIDIA GeForce RTX 4080", 71 + w * 2, 84, 88, 2610, 284, 1680, 9.4 * 1024, 16 * 1024) { MemoryJunction = 76 },
                        new GpuInfo("ig", "AMD Radeon Graphics", 48, null, 6, 2200, 4, null, 512, 2048) { Integrated = true },
                    },
                    new MemoryInfo(14.7, 32),
                    new[] { new DiskInfo("c", "Samsung 990 Pro", 41, 58, 212e6, 38e6) { Letters = "C:" }, new DiskInfo("d", "WD Black SN850", 36, 81, 0, 0) { Letters = "D:" } },
                    new NetworkInfo("Ethernet", 48.2 * 1048576, 3.1 * 1048576, 2.5e9, "192.0.2.1"), SensorAccess.Full)
                { Fans = new[] { new FanInfo("CPU", 1240, 52), new FanInfo("Pump", 2810, 90), new FanInfo("Sys 1", 860, 36), new FanInfo("Sys 2", 0, 0) } };
        }
    }
}

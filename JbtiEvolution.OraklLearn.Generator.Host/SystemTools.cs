using System.Runtime.InteropServices;

namespace JbtiEvolution.OraklLearn.Generator.Host
{
    internal class SystemTools
    {
        public static string GetSystemInfo()
        {
            int cpuCount = Environment.ProcessorCount;
            double totalMemoryMB = 0;
            double availableMemoryMB = 0;

            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                // Windows implementation using native API
                GetWindowsMemoryInfo(out totalMemoryMB, out availableMemoryMB);
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                GetLinuxMemoryInfo(out totalMemoryMB, out availableMemoryMB);
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                // macOS implementation (partial support)
                totalMemoryMB = GetMacTotalMemory();
                availableMemoryMB = -1; // Not easily retrieved in userland
            }

            string total = totalMemoryMB.ToString("N0");
            string free = availableMemoryMB >= 0 ? availableMemoryMB.ToString("N0") + " MB" : HostMessages.Unavailable;

            return string.Format(HostMessages.SystemInfo1, total, free, cpuCount);
        }

        // Windows native memory info
        private static void GetWindowsMemoryInfo(out double totalMB, out double availableMB)
        {
            MEMORYSTATUSEX memStatus = new MEMORYSTATUSEX();
            if (GlobalMemoryStatusEx(memStatus))
            {
                totalMB = memStatus.ullTotalPhys / 1024.0 / 1024.0;
                availableMB = memStatus.ullAvailPhys / 1024.0 / 1024.0;
            }
            else
            {
                totalMB = availableMB = -1;
            }
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private class MEMORYSTATUSEX
        {
            public uint dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        // Linux implementation (using /proc/meminfo)
        private static void GetLinuxMemoryInfo(out double totalMB, out double availableMB)
        {
            totalMB = availableMB = 0;
            try
            {
                string[] lines = File.ReadAllLines("/proc/meminfo");
                foreach (var line in lines)
                {
                    if (line.StartsWith("MemTotal:"))
                    {
                        totalMB = ParseMemInfoLine(line) / 1024.0;
                    }
                    else if (line.StartsWith("MemAvailable:"))
                    {
                        availableMB = ParseMemInfoLine(line) / 1024.0;
                    }
                }
            }
            catch
            {
                totalMB = availableMB = -1;
            }
        }

        private static ulong ParseMemInfoLine(string line)
        {
            var parts = line.Split(':', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2 &&
                ulong.TryParse(parts[1].Trim().Split(' ')[0], out ulong kB))
            {
                return kB;
            }
            return 0;
        }

        // Minimal macOS RAM reporting
        private static double GetMacTotalMemory()
        {
            try
            {
                var output = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "sysctl",
                    Arguments = "hw.memsize",
                    RedirectStandardOutput = true,
                    UseShellExecute = false
                });

                string result = output!.StandardOutput.ReadToEnd();
                output.WaitForExit();

                if (result.Contains(":") &&
                    ulong.TryParse(result.Split(':')[1].Trim(), out ulong bytes))
                {
                    return bytes / 1024.0 / 1024.0;
                }
            }
            catch { }

            return -1;
        }
    }
}

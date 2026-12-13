using System.Diagnostics;
using System.Globalization;

namespace Viernes.ResourceProfile;

/// <summary>
/// Reads memory and processor time of this process (VIERNES services), Piper and Ollama, plus GPU memory via nvidia-smi.
/// </summary>
internal static class ResourceSampler
{
    private const double BytesPerMegabyte = 1024 * 1024;
    // Ollama 0.40 runs each loaded model in a child "llama-server" process; older versions used "ollama_llama_server".
    private static readonly string[] OllamaNames = ["ollama", "llama-server", "ollama_llama_server"];

    public static ResourceSnapshot Take()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        using var self = Process.GetCurrentProcess();

        return new ResourceSnapshot(
            self.PrivateMemorySize64 / BytesPerMegabyte,
            Sum(["piper"], process => process.PrivateMemorySize64) / BytesPerMegabyte,
            Sum(OllamaNames, process => process.PrivateMemorySize64) / BytesPerMegabyte,
            ReadGpuUsedMb());
    }

    /// <summary>Processor time used so far by each VIERNES, Piper and Ollama process, by process id.</summary>
    public static Dictionary<int, TimeSpan> ProcessorTimes()
    {
        var times = new Dictionary<int, TimeSpan>();
        using var self = Process.GetCurrentProcess();

        foreach (var name in (string[])[self.ProcessName, "piper", .. OllamaNames])
        {
            foreach (var process in Process.GetProcessesByName(name))
            {
                using (process)
                {
                    try
                    {
                        times[process.Id] = process.TotalProcessorTime;
                    }
                    catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception)
                    {
                        // Exited or not accessible.
                    }
                }
            }
        }

        return times;
    }

    // Processes started during the stage count in full; processes that exited during it are lost (Piper restarts are short).
    private static TimeSpan Used(Dictionary<int, TimeSpan> before, Dictionary<int, TimeSpan> after) =>
        after.Aggregate(TimeSpan.Zero, (total, entry) => total + entry.Value - before.GetValueOrDefault(entry.Key));

    public static async Task<(T Result, double DurationMs, double CpuPercent)> MeasureAsync<T>(Func<Task<T>> stage)
    {
        var cpuBefore = ProcessorTimes();
        var watch = Stopwatch.StartNew();
        var result = await stage();
        watch.Stop();
        var cpu = Used(cpuBefore, ProcessorTimes()).TotalMilliseconds / (watch.Elapsed.TotalMilliseconds * Environment.ProcessorCount) * 100;
        return (result, watch.Elapsed.TotalMilliseconds, cpu);
    }

    private static long Sum(IEnumerable<string> names, Func<Process, long> value)
    {
        long total = 0;

        foreach (var name in names)
        {
            foreach (var process in Process.GetProcessesByName(name))
            {
                using (process)
                {
                    try
                    {
                        total += value(process);
                    }
                    catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception)
                    {
                        // The process exited or is not accessible; it no longer uses memory.
                    }
                }
            }
        }

        return total;
    }

    private static double? ReadGpuUsedMb()
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo("nvidia-smi", "--query-gpu=memory.used --format=csv,noheader,nounits")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            });

            if (process is null)
            {
                return null;
            }

            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return double.TryParse(output.Split('\n')[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var used) ? used : null;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }
}

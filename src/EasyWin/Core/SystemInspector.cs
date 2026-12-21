using System.Diagnostics;
using EasyWin.Models;

namespace EasyWin.Core;

public sealed class SystemInspector
{
    private readonly Dictionary<int, (TimeSpan CpuTime, DateTime SampledAt)> _prevCpu = new();
    private readonly List<SpikeEvent> _spikes = new();
    private readonly int _processorCount = Math.Max(1, Environment.ProcessorCount);

    public SystemSnapshot Capture(IReadOnlySet<int> suspendedPids, double reclaimedRamMb)
    {
        var (totalGb, usedGb, ramPercent) = NativeInterop.GetMemoryStatus();
        DateTime now = DateTime.UtcNow;

        Process[] rawProcesses = Process.GetProcesses();
        var activePids = new HashSet<int>(rawProcesses.Length);
        var grouped = new Dictionary<string, List<(int Pid, double MemMb, double Cpu)>>(StringComparer.OrdinalIgnoreCase);

        double totalCpu = 0;

        foreach (var proc in rawProcesses)
        {
            using (proc)
            {
                try
                {
                    int pid = proc.Id;
                    if (pid == 0) continue;
                    activePids.Add(pid);

                    string name = proc.ProcessName;
                    double memMb = proc.WorkingSet64 / (1024.0 * 1024.0);
                    double cpuPct = 0;

                    try
                    {
                        TimeSpan cpuTime = proc.TotalProcessorTime;
                        if (_prevCpu.TryGetValue(pid, out var prev))
                        {
                            double elapsedMs = (now - prev.SampledAt).TotalMilliseconds;
                            if (elapsedMs > 250)
                            {
                                double deltaCpuMs = (cpuTime - prev.CpuTime).TotalMilliseconds;
                                cpuPct = Math.Clamp((deltaCpuMs / (elapsedMs * _processorCount)) * 100.0, 0, 100);
                            }
                        }
                        _prevCpu[pid] = (cpuTime, now);
                    }
                    catch
                    {
                        // Processos protegidos pelo kernel podem recusar leitura de TotalProcessorTime
                    }

                    totalCpu += cpuPct;

                    if (!grouped.TryGetValue(name, out var list))
                    {
                        list = [];
                        grouped[name] = list;
                    }
                    list.Add((pid, memMb, cpuPct));
                }
                catch
                {
                    // Processo encerrado durante a varredura
                }
            }
        }

        // Remove PIDs que já encerraram do cache de CPU
        foreach (int oldPid in _prevCpu.Keys.Where(p => !activePids.Contains(p)).ToList())
        {
            _prevCpu.Remove(oldPid);
        }

        var items = new List<ProcessItem>(grouped.Count);
        foreach (var (rawName, list) in grouped)
        {
            var info = ProcessKnowledgeBase.Describe(rawName);
            double sumMem = list.Sum(x => x.MemMb);
            double sumCpu = Math.Min(100.0, list.Sum(x => x.Cpu));
            int[] pids = list.Select(x => x.Pid).ToArray();
            bool isSuspended = pids.Any(suspendedPids.Contains);

            var item = new ProcessItem
            {
                Pid = pids[0],
                RawName = rawName,
                FriendlyName = list.Count > 1 ? $"{info.FriendlyName} (×{list.Count})" : info.FriendlyName,
                Category = info.Category,
                Description = info.Description,
                Safety = info.Safety,
                MemoryMb = sumMem,
                CpuPercent = sumCpu,
                InstanceCount = list.Count,
                Pids = pids,
                IsSuspended = isSuspended,
                EligibleForFocusMode = info.EligibleForFocusMode
            };
            items.Add(item);

            // Detecta picos de CPU (> 25% num único grupo) ou consumo extremo de RAM (> 2500 MB)
            if (sumCpu >= 25.0)
            {
                RecordSpike(info.FriendlyName, rawName, "Pico de CPU em execução", sumCpu, "%");
            }
        }

        items.Sort((a, b) =>
        {
            int suspCmp = b.IsSuspended.CompareTo(a.IsSuspended);
            if (suspCmp != 0) return suspCmp;
            return b.MemoryMb.CompareTo(a.MemoryMb);
        });

        return new SystemSnapshot(
            TotalRamGb: totalGb,
            UsedRamGb: usedGb,
            RamPercent: ramPercent,
            TotalCpuPercent: Math.Clamp(totalCpu, 0, 100),
            TotalProcesses: rawProcesses.Length,
            SuspendedCount: suspendedPids.Count,
            ReclaimedRamMb: reclaimedRamMb,
            Processes: items,
            RecentSpikes: _spikes.AsReadOnly()
        );
    }

    private void RecordSpike(string friendly, string rawName, string reason, double peak, string unit)
    {
        // Evita duplicar o mesmo evento em menos de 15 segundos
        var recent = _spikes.FirstOrDefault(s =>
            s.RawName.Equals(rawName, StringComparison.OrdinalIgnoreCase) &&
            (DateTime.Now - s.Timestamp).TotalSeconds < 15);
        if (recent is not null) return;

        _spikes.Insert(0, new SpikeEvent(DateTime.Now, friendly, rawName, reason, peak, unit));
        if (_spikes.Count > 25)
        {
            _spikes.RemoveRange(25, _spikes.Count - 25);
        }
    }
}

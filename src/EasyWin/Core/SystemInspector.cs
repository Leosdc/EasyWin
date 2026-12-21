using System.Diagnostics;
using EasyWin.Models;

namespace EasyWin.Core;

public sealed class SystemInspector
{
    private readonly Dictionary<int, (TimeSpan CpuTime, DateTime SampledAt)> _prevCpu = new();
    private readonly List<SpikeEvent> _spikes = new();
    private readonly int _processorCount = Math.Max(1, Environment.ProcessorCount);

    public SystemSnapshot Capture(
        IReadOnlySet<int> suspendedPids,
        double reclaimedRamMb,
        IReadOnlySet<string>? expandedGroups = null)
    {
        var (totalGb, usedGb, ramPercent) = NativeInterop.GetMemoryStatus();
        var parentMap = NativeInterop.GetProcessParentMap();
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
                    // Usa RAM Privada real (sem contar DLLs compartilhadas repetidas vezes)
                    long rawBytes = proc.PrivateMemorySize64 > 0 ? proc.PrivateMemorySize64 : proc.WorkingSet64;
                    double memMb = rawBytes / (1024.0 * 1024.0);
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

            var breakdown = list.Count > 1
                ? BuildBreakdown(rawName, info.Safety, list, parentMap, suspendedPids)
                : [];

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
                EligibleForFocusMode = info.EligibleForFocusMode,
                Breakdown = breakdown,
                IsExpanded = expandedGroups?.Contains(rawName) == true
            };
            items.Add(item);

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

    private static IReadOnlyList<ProcessBreakdownItem> BuildBreakdown(
        string childRawName,
        SafetyLevel childSafety,
        List<(int Pid, double MemMb, double Cpu)> instances,
        Dictionary<int, (int ParentPid, string ExeName)> parentMap,
        IReadOnlySet<int> suspendedPids)
    {
        var byOwner = new Dictionary<string, List<(int Pid, double MemMb, double Cpu)>>(StringComparer.OrdinalIgnoreCase);

        foreach (var inst in instances)
        {
            string owner = ResolveOwnerName(inst.Pid, childRawName, parentMap);
            if (!byOwner.TryGetValue(owner, out var bucket))
            {
                bucket = [];
                byOwner[owner] = bucket;
            }
            bucket.Add(inst);
        }

        var result = new List<ProcessBreakdownItem>(byOwner.Count);
        foreach (var (ownerRaw, bucket) in byOwner)
        {
            var ownerInfo = string.IsNullOrEmpty(ownerRaw)
                ? new ProcessKnowledge("Processo Órfão / Sistema", "Sistema", "Processo pai já encerrou ou pertence ao gerenciador de sessão.", childSafety)
                : ProcessKnowledgeBase.Describe(ownerRaw);

            int[] bucketPids = bucket.Select(x => x.Pid).ToArray();
            SafetyLevel effectiveSafety = childSafety == SafetyLevel.SystemCritical || ownerInfo.Safety == SafetyLevel.SystemCritical
                ? SafetyLevel.SystemCritical
                : ownerInfo.Safety;

            result.Add(new ProcessBreakdownItem
            {
                OwnerRawName = ownerRaw,
                OwnerFriendlyName = ownerInfo.FriendlyName,
                OwnerDescription = ownerInfo.Description,
                ChildRawName = childRawName,
                InstanceCount = bucket.Count,
                MemoryMb = bucket.Sum(x => x.MemMb),
                CpuPercent = Math.Min(100.0, bucket.Sum(x => x.Cpu)),
                Pids = bucketPids,
                Safety = effectiveSafety,
                IsSuspended = bucketPids.Any(suspendedPids.Contains)
            });
        }

        result.Sort((a, b) => b.MemoryMb.CompareTo(a.MemoryMb));
        return result;
    }

    private static string ResolveOwnerName(
        int pid,
        string childRawName,
        Dictionary<int, (int ParentPid, string ExeName)> parentMap)
    {
        int current = pid;
        var visited = new HashSet<int> { current };

        for (int depth = 0; depth < 8; depth++)
        {
            if (!parentMap.TryGetValue(current, out var info)) break;
            int parentPid = info.ParentPid;
            if (parentPid <= 4 || !visited.Add(parentPid)) break;
            if (!parentMap.TryGetValue(parentPid, out var parentInfo)) break;

            // Pula ancestrais com o mesmo nome (ex: árvore interna de msedgewebview2 -> msedgewebview2 -> Widgets)
            if (!string.IsNullOrWhiteSpace(parentInfo.ExeName) &&
                !parentInfo.ExeName.Equals(childRawName, StringComparison.OrdinalIgnoreCase))
            {
                return parentInfo.ExeName;
            }
            current = parentPid;
        }

        return string.Empty;
    }

    private void RecordSpike(string friendly, string rawName, string reason, double peak, string unit)
    {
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

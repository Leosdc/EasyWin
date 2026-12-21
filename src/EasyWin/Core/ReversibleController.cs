using EasyWin.Models;

namespace EasyWin.Core;

public sealed class ReversibleController
{
    private readonly HashSet<int> _suspendedPids = new();
    private readonly Dictionary<string, int[]> _suspendedGroups = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<ActionHistoryEntry> _history = new();
    private readonly Dictionary<string, Action> _undoActions = new();
    private double _reclaimedRamMb;

    public IReadOnlySet<int> SuspendedPids => _suspendedPids;
    public IReadOnlyList<ActionHistoryEntry> History => _history.AsReadOnly();
    public double ReclaimedRamMb => _reclaimedRamMb;
    public bool FocusModeActive { get; private set; }

    public (bool Success, string Message) SuspendGroup(ProcessItem item)
    {
        if (item.Safety == SafetyLevel.SystemCritical)
        {
            return (false, $"Bloqueado por segurança: '{item.FriendlyName}' é crítico para o Windows.");
        }

        var suspendedNow = new List<int>();
        foreach (int pid in item.Pids)
        {
            if (pid == Environment.ProcessId) continue;
            if (NativeInterop.SuspendProcess(pid))
            {
                _suspendedPids.Add(pid);
                suspendedNow.Add(pid);
                _ = NativeInterop.TrimProcessMemory(pid);
            }
        }

        if (suspendedNow.Count == 0)
        {
            return (false, $"Sem permissão para congelar '{item.FriendlyName}' (pode exigir Administrador).");
        }

        _suspendedGroups[item.RawName] = suspendedNow.ToArray();
        _reclaimedRamMb += item.MemoryMb * 0.65;

        string id = Guid.NewGuid().ToString("N")[..8];
        AddHistory(
            new ActionHistoryEntry(
                id,
                DateTime.Now,
                "Congelar",
                item.FriendlyName,
                $"{suspendedNow.Count} processo(s) congelado(s) ({item.MemoryDisplay} em espera).",
                CanUndo: true),
            () => ResumePids(item.RawName, suspendedNow.ToArray(), item.FriendlyName, item.MemoryMb)
        );

        return (true, $"'{item.FriendlyName}' congelado com segurança ({suspendedNow.Count} processo(s)).");
    }

    public (bool Success, string Message) ResumeGroup(ProcessItem item)
    {
        int[] pids = _suspendedGroups.TryGetValue(item.RawName, out var stored)
            ? stored
            : item.Pids.Where(_suspendedPids.Contains).ToArray();

        if (pids.Length == 0)
        {
            return (false, $"'{item.FriendlyName}' não possui processos congelados.");
        }

        int resumed = ResumePids(item.RawName, pids, item.FriendlyName, item.MemoryMb);
        return (resumed > 0, $"'{item.FriendlyName}' retomado ({resumed} processo(s) restaurado(s)).");
    }

    public (bool Success, string Message) SuspendBreakdown(ProcessBreakdownItem sub)
    {
        if (sub.Safety == SafetyLevel.SystemCritical)
        {
            return (false, $"Bloqueado por segurança: '{sub.OwnerFriendlyName}' é crítico para o Windows.");
        }

        var suspendedNow = new List<int>();
        foreach (int pid in sub.Pids)
        {
            if (pid == Environment.ProcessId) continue;
            if (NativeInterop.SuspendProcess(pid))
            {
                _suspendedPids.Add(pid);
                suspendedNow.Add(pid);
                _ = NativeInterop.TrimProcessMemory(pid);
            }
        }

        if (suspendedNow.Count == 0)
        {
            return (false, $"Sem permissão para congelar '{sub.OwnerFriendlyName}' (tente como Administrador).");
        }

        _suspendedGroups[sub.Key] = suspendedNow.ToArray();
        _reclaimedRamMb += sub.MemoryMb * 0.65;

        string id = Guid.NewGuid().ToString("N")[..8];
        AddHistory(
            new ActionHistoryEntry(
                id,
                DateTime.Now,
                "Congelar Subgrupo",
                $"{sub.ChildRawName} ({sub.OwnerFriendlyName})",
                $"{suspendedNow.Count} processo(s) congelado(s) ({sub.MemoryDisplay}).",
                CanUndo: true),
            () => ResumePids(sub.Key, suspendedNow.ToArray(), sub.OwnerFriendlyName, sub.MemoryMb)
        );

        return (true, $"Subgrupo '{sub.OwnerFriendlyName}' congelado ({suspendedNow.Count} processo(s)).");
    }

    public (bool Success, string Message) ResumeBreakdown(ProcessBreakdownItem sub)
    {
        int[] pids = _suspendedGroups.TryGetValue(sub.Key, out var stored)
            ? stored
            : sub.Pids.Where(_suspendedPids.Contains).ToArray();

        if (pids.Length == 0)
        {
            return (false, $"'{sub.OwnerFriendlyName}' não possui processos congelados.");
        }

        int resumed = ResumePids(sub.Key, pids, sub.OwnerFriendlyName, sub.MemoryMb);
        return (resumed > 0, $"Subgrupo '{sub.OwnerFriendlyName}' retomado ({resumed} processo(s)).");
    }

    public (int Count, string Message) ToggleFocusMode(IReadOnlyList<ProcessItem> currentProcesses)
    {
        if (FocusModeActive)
        {
            int resumed = ResumeAll();
            FocusModeActive = false;
            return (resumed, $"Modo Foco desativado — {resumed} processo(s) devolvido(s) intacto(s).");
        }

        int totalGroups = 0;
        int totalPids = 0;
        var batchPids = new List<(string RawName, string Friendly, int[] Pids, double MemMb)>();

        foreach (var proc in currentProcesses)
        {
            if (!proc.EligibleForFocusMode || proc.Safety != SafetyLevel.Safe || proc.IsSuspended)
            {
                continue;
            }
            if (proc.MemoryMb < 25) continue;

            var frozen = new List<int>();
            foreach (int pid in proc.Pids)
            {
                if (pid == Environment.ProcessId) continue;
                if (NativeInterop.SuspendProcess(pid))
                {
                    _suspendedPids.Add(pid);
                    frozen.Add(pid);
                    _ = NativeInterop.TrimProcessMemory(pid);
                }
            }

            if (frozen.Count > 0)
            {
                _suspendedGroups[proc.RawName] = frozen.ToArray();
                batchPids.Add((proc.RawName, proc.FriendlyName, frozen.ToArray(), proc.MemoryMb));
                _reclaimedRamMb += proc.MemoryMb * 0.65;
                totalGroups++;
                totalPids += frozen.Count;
            }
        }

        if (totalPids == 0)
        {
            return (0, "Nenhum aplicativo pesado de fundo elegível para congelar agora.");
        }

        FocusModeActive = true;
        string id = Guid.NewGuid().ToString("N")[..8];
        AddHistory(
            new ActionHistoryEntry(
                id,
                DateTime.Now,
                "Modo Foco",
                $"{totalGroups} app(s) de fundo",
                $"{totalPids} processo(s) congelado(s) temporariamente com retorno em 1 clique.",
                CanUndo: true),
            () =>
            {
                foreach (var b in batchPids)
                {
                    ResumePids(b.RawName, b.Pids, b.Friendly, b.MemMb);
                }
                FocusModeActive = false;
            }
        );

        return (totalPids, $"Modo Foco ativo: {totalGroups} app(s) ({totalPids} processos) congelados com segurança.");
    }

    public (bool Success, string Message) UndoById(string id)
    {
        int idx = _history.FindIndex(h => h.Id == id);
        if (idx < 0 || !_undoActions.TryGetValue(id, out var undo))
        {
            return (false, "Ação não encontrada ou já desfeita.");
        }

        undo();
        _undoActions.Remove(id);
        var entry = _history[idx];
        _history[idx] = entry with { CanUndo = false, Undone = true };
        return (true, $"Desfeito: {entry.ActionType} em '{entry.TargetName}'.");
    }

    public int ResumeAll()
    {
        int resumed = 0;
        foreach (int pid in _suspendedPids.ToList())
        {
            if (NativeInterop.ResumeProcess(pid))
            {
                resumed++;
            }
            _suspendedPids.Remove(pid);
        }
        _suspendedGroups.Clear();
        _reclaimedRamMb = 0;
        FocusModeActive = false;
        return resumed;
    }

    public void RecordStartupAction(StartupItem item, StartupInspector inspector)
    {
        string id = Guid.NewGuid().ToString("N")[..8];
        string actionName = item.IsEnabled ? "Reativar Startup" : "Pausar Startup";
        AddHistory(
            new ActionHistoryEntry(
                id,
                DateTime.Now,
                actionName,
                item.Name,
                item.IsEnabled ? "Restaurado na inicialização do Windows." : "Pausado com backup reversível no registro.",
                CanUndo: true),
            () => _ = inspector.ToggleStartupItem(item)
        );
    }

    public void RecordTweakAction(TweakItemView item, bool appliedNow, TweakEngine engine)
    {
        string id = Guid.NewGuid().ToString("N")[..8];
        string actionName = appliedNow ? "Aplicar Ajuste" : "Restaurar Padrão";
        AddHistory(
            new ActionHistoryEntry(
                id,
                DateTime.Now,
                actionName,
                item.Title,
                appliedNow ? $"Snapshot salvo ({item.TechnicalPath})." : "Restaurado ao valor original do Windows.",
                CanUndo: true),
            () => _ = appliedNow ? engine.RestoreTweak(item.Id) : engine.ApplyTweak(item.Id)
        );
    }

    public void RecordServiceAction(WindowsServiceItem item, bool disabledNow, ServicesInspector inspector, bool isAdmin)
    {
        string id = Guid.NewGuid().ToString("N")[..8];
        string actionName = disabledNow ? "Desativar Serviço" : "Reativar Serviço";
        AddHistory(
            new ActionHistoryEntry(
                id,
                DateTime.Now,
                actionName,
                item.FriendlyName,
                disabledNow ? $"Serviço '{item.ServiceName}' desativado." : $"Serviço '{item.ServiceName}' reativado (Manual).",
                CanUndo: true),
            () => _ = inspector.ToggleDisableService(item, isAdmin)
        );
    }

    private int ResumePids(string rawName, int[] pids, string friendly, double memMb)
    {
        int resumed = 0;
        foreach (int pid in pids)
        {
            if (NativeInterop.ResumeProcess(pid))
            {
                resumed++;
            }
            _suspendedPids.Remove(pid);
        }
        _suspendedGroups.Remove(rawName);
        _reclaimedRamMb = Math.Max(0, _reclaimedRamMb - memMb * 0.65);

        if (resumed > 0)
        {
            _history.Insert(0, new ActionHistoryEntry(
                Guid.NewGuid().ToString("N")[..8],
                DateTime.Now,
                "Retomar",
                friendly,
                $"{resumed} processo(s) retomado(s) normalmente.",
                CanUndo: false));
        }
        return resumed;
    }

    private void AddHistory(ActionHistoryEntry entry, Action undoAction)
    {
        _history.Insert(0, entry);
        _undoActions[entry.Id] = undoAction;
        if (_history.Count > 50)
        {
            var removed = _history[^1];
            _history.RemoveAt(_history.Count - 1);
            _undoActions.Remove(removed.Id);
        }
    }
}

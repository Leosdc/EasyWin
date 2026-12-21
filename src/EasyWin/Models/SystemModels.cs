namespace EasyWin.Models;

public enum SafetyLevel
{
    Safe,
    Caution,
    SystemCritical
}

public sealed record ProcessKnowledge(
    string FriendlyName,
    string Category,
    string Description,
    SafetyLevel Safety,
    bool EligibleForFocusMode = false
);

public sealed class ProcessBreakdownItem
{
    public string OwnerRawName { get; init; } = string.Empty;
    public string OwnerFriendlyName { get; init; } = string.Empty;
    public string OwnerDescription { get; init; } = string.Empty;
    public string ChildRawName { get; init; } = string.Empty;
    public int InstanceCount { get; init; }
    public double MemoryMb { get; init; }
    public double CpuPercent { get; init; }
    public int[] Pids { get; init; } = [];
    public SafetyLevel Safety { get; init; } = SafetyLevel.Caution;
    public bool IsSuspended { get; init; }

    public string Key => $"{ChildRawName}::{OwnerRawName}";
    public string TitleDisplay => InstanceCount > 1
        ? $"{OwnerFriendlyName} (×{InstanceCount})"
        : $"{OwnerFriendlyName} (PID {(Pids.Length > 0 ? Pids[0] : 0)})";
    public string MetaDisplay => string.IsNullOrEmpty(OwnerRawName)
        ? $"Instância direta • {OwnerDescription}"
        : $"Aberto por {OwnerRawName}.exe • {OwnerDescription}";
    public string MemoryDisplay => MemoryMb >= 1024 ? $"{MemoryMb / 1024.0:F2} GB" : $"{MemoryMb:F0} MB";
    public string CpuDisplay => $"{CpuPercent:F1}% CPU";
    public bool CanToggleSuspend => Safety != SafetyLevel.SystemCritical;
    public string ActionButtonLabel => IsSuspended ? "Retomar" : "Congelar";
}

public sealed class ProcessItem
{
    public int Pid { get; init; }
    public string RawName { get; init; } = string.Empty;
    public string FriendlyName { get; init; } = string.Empty;
    public string Category { get; init; } = "Aplicativo";
    public string Description { get; init; } = string.Empty;
    public SafetyLevel Safety { get; init; } = SafetyLevel.Caution;
    public double MemoryMb { get; init; }
    public double CpuPercent { get; init; }
    public int InstanceCount { get; init; } = 1;
    public int[] Pids { get; init; } = [];
    public bool IsSuspended { get; init; }
    public bool EligibleForFocusMode { get; init; }
    public IReadOnlyList<ProcessBreakdownItem> Breakdown { get; init; } = [];
    public bool IsExpanded { get; init; }

    public bool HasBreakdown => Breakdown.Count > 0;
    public string ExpandChevron => IsExpanded ? "\uE70E" : "\uE70D";
    public string ExpandTooltip => IsExpanded ? "Recolher detalhes" : "Destrinchar quem abriu estes processos";
    public string MemoryDisplay => MemoryMb >= 1024 ? $"{MemoryMb / 1024.0:F2} GB" : $"{MemoryMb:F0} MB";
    public string CpuDisplay => $"{CpuPercent:F1}% CPU";
    public string RawMeta => InstanceCount > 1 ? $"{RawName}.exe • {InstanceCount} processos • {Category}" : $"{RawName}.exe • {Category}";

    public string CategoryGlyph => Category switch
    {
        "Sistema" => "\uE770",
        "Segurança" => "\uE83D",
        "Background" => "\uE9D9",
        "Nuvem" => "\uE753",
        "Navegador" => "\uE774",
        "Comunicação" => "\uE8BD",
        "Jogos" => "\uE7FC",
        "Periféricos" => "\uE964",
        "Desenvolvimento" => "\uE943",
        "GPU / Vídeo" => "\uE7F4",
        "Mídia" => "\uE8D6",
        "Utilitário" => "\uE90F",
        _ => "\uE737"
    };

    public string SafetyBadge => Safety switch
    {
        SafetyLevel.Safe => "Seguro",
        SafetyLevel.Caution => "Atenção",
        _ => "Crítico"
    };

    public string SafetyBgHex => Safety switch
    {
        SafetyLevel.Safe => "#2210B981",
        SafetyLevel.Caution => "#22F59E0B",
        _ => "#22EF4444"
    };

    public string SafetyFgHex => Safety switch
    {
        SafetyLevel.Safe => "#34D399",
        SafetyLevel.Caution => "#FBBF24",
        _ => "#F87171"
    };

    public string StatusDisplay => IsSuspended ? "Congelado" : "Ativo";
    public bool CanToggleSuspend => Safety != SafetyLevel.SystemCritical;
    public string ActionButtonLabel => IsSuspended ? "Retomar" : "Congelar";
}

public sealed record SpikeEvent(
    DateTime Timestamp,
    string ProcessFriendlyName,
    string RawName,
    string Reason,
    double PeakValue,
    string Unit
)
{
    public string TimeDisplay => Timestamp.ToString("HH:mm:ss");
    public string Summary => $"{ProcessFriendlyName} ({RawName}) — {Reason} ({PeakValue:F1}{Unit})";
}

public sealed class StartupItem
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Command { get; init; } = string.Empty;
    public string Source { get; init; } = string.Empty;
    public string RegistrySubKey { get; init; } = string.Empty;
    public bool IsCurrentUser { get; init; }
    public bool IsEnabled { get; set; } = true;
    public string Description { get; init; } = string.Empty;
    public string StatusDisplay => IsEnabled ? "Ativo no Boot" : "Pausado";
    public string StatusBgHex => IsEnabled ? "#223B82F6" : "#2210B981";
    public string StatusFgHex => IsEnabled ? "#60A5FA" : "#34D399";
    public string ActionLabel => IsEnabled ? "Pausar" : "Reativar";
}

public sealed record ActionHistoryEntry(
    string Id,
    DateTime Timestamp,
    string ActionType,
    string TargetName,
    string Details,
    bool CanUndo,
    bool Undone = false
)
{
    public string TimeDisplay => Timestamp.ToString("HH:mm:ss");
    public string StatusLabel => Undone ? "Desfeito" : (CanUndo ? "Reversível" : "Concluído");
}

public sealed record SystemSnapshot(
    double TotalRamGb,
    double UsedRamGb,
    double RamPercent,
    double TotalCpuPercent,
    int TotalProcesses,
    int SuspendedCount,
    double ReclaimedRamMb,
    IReadOnlyList<ProcessItem> Processes,
    IReadOnlyList<SpikeEvent> RecentSpikes
);

using Microsoft.Win32;

namespace EasyWin.Models;

public sealed record RegistryRule(
    bool IsLocalMachine,
    string SubKey,
    string ValueName,
    object OptimizedValue,
    RegistryValueKind ValueKind
);

public sealed record TweakDefinition(
    string Id,
    string Title,
    string Category,
    string Glyph,
    string Description,
    string Impact,
    SafetyLevel Safety,
    bool RecommendedProfile,
    IReadOnlyList<RegistryRule> Rules
)
{
    public string TechnicalPath => Rules.Count > 0
        ? $"{(Rules[0].IsLocalMachine ? "HKLM" : "HKCU")}\\{Rules[0].SubKey} → {Rules[0].ValueName}"
        : string.Empty;
}

public sealed class TweakItemView
{
    public string Id { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string Glyph { get; init; } = "\uE713";
    public string Description { get; init; } = string.Empty;
    public string Impact { get; init; } = string.Empty;
    public string TechnicalPath { get; init; } = string.Empty;
    public SafetyLevel Safety { get; init; } = SafetyLevel.Safe;
    public bool IsApplied { get; init; }
    public bool HasDrift { get; init; }

    public string StatusBadge => HasDrift
        ? "Religado pelo Update"
        : (IsApplied ? "Otimizado" : "Padrão Windows");

    public string StatusBgHex => HasDrift
        ? "#26EF4444"
        : (IsApplied ? "#2210B981" : "#2264748B");

    public string StatusFgHex => HasDrift
        ? "#F87171"
        : (IsApplied ? "#34D399" : "#94A3B8");

    public string ActionLabel => IsApplied ? "Restaurar" : "Aplicar";
}

public sealed class RegistryBackupValue
{
    public bool IsLocalMachine { get; set; }
    public string SubKey { get; set; } = string.Empty;
    public string ValueName { get; set; } = string.Empty;
    public bool Existed { get; set; }
    public string? OriginalValue { get; set; }
    public RegistryValueKind ValueKind { get; set; }
}

public sealed class TweakSnapshotStore
{
    public Dictionary<string, List<RegistryBackupValue>> Backups { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> DesiredAppliedIds { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

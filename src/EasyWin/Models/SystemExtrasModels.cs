namespace EasyWin.Models;

public sealed class WindowsServiceItem
{
    public string ServiceName { get; init; } = string.Empty;
    public string FriendlyName { get; init; } = string.Empty;
    public string Category { get; init; } = "Sistema";
    public string Description { get; init; } = string.Empty;
    public string ImpactIfDisabled { get; init; } = string.Empty;
    public SafetyLevel Safety { get; init; } = SafetyLevel.Caution;
    public string CurrentState { get; init; } = "Desconhecido";
    public string StartMode { get; init; } = "Manual";
    public bool IsRunning => CurrentState.Equals("Rodando", StringComparison.OrdinalIgnoreCase);
    public bool IsDisabled => StartMode.Equals("Desativado", StringComparison.OrdinalIgnoreCase);
    public bool CanModify => Safety != SafetyLevel.SystemCritical;

    public string MetaLine => $"{ServiceName} • Início: {StartMode}";
    public string StatusBgHex => IsRunning ? "#223B82F6" : (IsDisabled ? "#2210B981" : "#2264748B");
    public string StatusFgHex => IsRunning ? "#60A5FA" : (IsDisabled ? "#34D399" : "#94A3B8");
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
    public string ToggleLabel => IsDisabled ? "Reativar" : "Desativar";
}

public sealed class AppxAppItem
{
    public string Name { get; init; } = string.Empty;
    public string PackageFullName { get; init; } = string.Empty;
    public string FriendlyName { get; init; } = string.Empty;
    public string Category { get; init; } = "App Store";
    public string Description { get; init; } = string.Empty;
    public SafetyLevel Safety { get; init; } = SafetyLevel.Caution;
    public bool IsBloatware { get; init; }
    public bool CanUninstall => Safety != SafetyLevel.SystemCritical;

    public string SafetyBadge => IsBloatware ? "Bloatware" : (Safety == SafetyLevel.SystemCritical ? "Essencial" : "Opcional");
    public string SafetyBgHex => IsBloatware ? "#22F59E0B" : (Safety == SafetyLevel.SystemCritical ? "#22EF4444" : "#223B82F6");
    public string SafetyFgHex => IsBloatware ? "#FBBF24" : (Safety == SafetyLevel.SystemCritical ? "#F87171" : "#60A5FA");
}

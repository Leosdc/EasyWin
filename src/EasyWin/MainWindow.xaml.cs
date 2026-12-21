using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using EasyWin.Core;
using EasyWin.Models;

namespace EasyWin;

public partial class MainWindow : Window
{
    private readonly SystemInspector _inspector = new();
    private readonly StartupInspector _startupInspector = new();
    private readonly TweakEngine _tweakEngine = new();
    private readonly ServicesInspector _servicesInspector = new();
    private readonly BloatwareInspector _bloatwareInspector = new();
    private readonly AutoGameWatcher _autoGameWatcher = new();
    private readonly ReversibleController _controller = new();
    private readonly HashSet<string> _expandedProcessGroups = new(StringComparer.OrdinalIgnoreCase);
    private readonly bool _isAdmin = ElevationHelper.IsAdministrator();
    private readonly DispatcherTimer _timer;
    private SystemSnapshot? _latestSnapshot;
    private IReadOnlyList<TweakItemView> _latestTweaks = [];
    private IReadOnlyList<WindowsServiceItem> _latestServices = [];
    private IReadOnlyList<AppxAppItem> _latestApps = [];
    private bool _appsLoaded;

    public MainWindow()
    {
        InitializeComponent();

        SourceInitialized += (_, _) =>
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            NativeInterop.TryEnableMicaBackdrop(hwnd);
        };

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _timer.Tick += (_, _) => RefreshSystemView();

        Loaded += (_, _) =>
        {
            UpdateAdminBanner();
            RefreshSystemView();
            RefreshStartupView();
            RefreshTweaksView();
            RefreshServicesView();
            _timer.Start();
        };
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        _timer.Stop();
        // Fail-safe: garante que nenhum processo fique congelado ao encerrar o EasyWin
        _ = _controller.ResumeAll();
        base.OnClosing(e);
    }

    private void RefreshSystemView()
    {
        _latestSnapshot = _inspector.Capture(_controller.SuspendedPids, _controller.ReclaimedRamMb, _expandedProcessGroups);
        var snap = _latestSnapshot;

        TxtRamPercent.Text = $"{snap.RamPercent:F0}%";
        TxtRamDetail.Text = $"{snap.UsedRamGb:F1} / {snap.TotalRamGb:F1} GB";
        BarRam.Value = snap.RamPercent;

        TxtCpuPercent.Text = $"{snap.TotalCpuPercent:F1}%";
        TxtProcCount.Text = $"{snap.TotalProcesses} processos ativos";
        BarCpu.Value = snap.TotalCpuPercent;

        TxtSuspendedCount.Text = snap.SuspendedCount.ToString();
        TxtFocusState.Text = _controller.FocusModeActive ? "Modo Foco ativo" : "Modo Foco inativo";
        BtnFocusMode.Content = _controller.FocusModeActive ? "Desativar Modo Foco" : "Ativar Modo Foco";
        TxtReclaimedRam.Text = $"{snap.ReclaimedRamMb:F0} MB";

        ListTopConsumers.ItemsSource = snap.Processes.Take(6).ToList();
        ListSpikes.ItemsSource = snap.RecentSpikes;
        TxtSpikeHint.Visibility = snap.RecentSpikes.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        ApplyProcessFilters();
        ListHistory.ItemsSource = _controller.History.ToList();

        string? gameEvent = _autoGameWatcher.Evaluate(snap.Processes, _controller);
        if (gameEvent is not null)
        {
            SetStatus(gameEvent);
        }
        UpdateAutoGameText();
    }

    private void UpdateAdminBanner()
    {
        if (_isAdmin)
        {
            TxtAdminStatus.Text = "Modo Administrador";
            TxtAdminHint.Text = "Controle completo liberado para Serviços, HKLM e processos elevados.";
            BtnElevateAdmin.Visibility = Visibility.Collapsed;
        }
        else
        {
            TxtAdminStatus.Text = "Modo Usuário";
            TxtAdminHint.Text = "Para alterar Serviços ou HKLM, reinicie como Administrador.";
            BtnElevateAdmin.Visibility = Visibility.Visible;
        }
    }

    private void UpdateAutoGameText()
    {
        if (TxtAutoGameStatus is null) return;
        if (!_autoGameWatcher.Enabled)
        {
            TxtAutoGameStatus.Text = "Desativado — ative para congelar apps de fundo automaticamente ao abrir jogos.";
        }
        else if (_autoGameWatcher.ActiveGameName is not null)
        {
            TxtAutoGameStatus.Text = $"Jogo detectado: {_autoGameWatcher.ActiveGameName} — Modo Foco automático em ação.";
        }
        else
        {
            TxtAutoGameStatus.Text = "Ativo — ao detectar um jogo abrindo, congela apps de fundo e restaura tudo ao fechar.";
        }
    }

    private void ApplyProcessFilters()
    {
        if (_latestSnapshot is null || ListAllProcesses is null) return;

        string query = (TxtProcessSearch?.Text ?? string.Empty).Trim();
        if (TxtSearchPlaceholder is not null)
        {
            TxtSearchPlaceholder.Visibility = string.IsNullOrEmpty(query) ? Visibility.Visible : Visibility.Collapsed;
        }

        int safetyIdx = CmbSafetyFilter?.SelectedIndex ?? 0;
        IEnumerable<ProcessItem> filtered = _latestSnapshot.Processes;

        if (!string.IsNullOrEmpty(query))
        {
            filtered = filtered.Where(p =>
                p.FriendlyName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                p.RawName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                p.Category.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                p.Description.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        if (safetyIdx == 1)
        {
            filtered = filtered.Where(p => p.Safety == SafetyLevel.Safe);
        }
        else if (safetyIdx == 2)
        {
            filtered = filtered.Where(p => p.IsSuspended);
        }

        var list = filtered.Take(80).ToList();
        ListAllProcesses.ItemsSource = list;
        if (TxtFilteredCount is not null)
        {
            TxtFilteredCount.Text = $"{list.Count} de {_latestSnapshot.Processes.Count} grupos";
        }
    }

    private void RefreshStartupView()
    {
        ListStartup.ItemsSource = _startupInspector.Scan();
    }

    private void RefreshTweaksView()
    {
        _latestTweaks = _tweakEngine.ScanAll();
        ApplyTweakCategoryFilter();
    }

    private void ApplyTweakCategoryFilter()
    {
        if (ListTweaks is null) return;

        int idx = CmbTweakCategory?.SelectedIndex ?? 0;
        IEnumerable<TweakItemView> items = _latestTweaks;
        if (idx == 1) items = items.Where(t => t.Category == "Privacidade");
        else if (idx == 2) items = items.Where(t => t.Category == "Interface & Bloat");
        else if (idx == 3) items = items.Where(t => t.Category == "Performance");

        var list = items.ToList();
        ListTweaks.ItemsSource = list;

        int optimizedCount = _latestTweaks.Count(t => t.IsApplied);
        int driftCount = _latestTweaks.Count(t => t.HasDrift);
        if (TxtTweakSummary is not null)
        {
            TxtTweakSummary.Text = driftCount > 0
                ? $"{optimizedCount}/{_latestTweaks.Count} otimizados • {driftCount} alterado(s) pelo Update"
                : $"{optimizedCount} de {_latestTweaks.Count} ajustes otimizados";
        }
    }

    private void SetStatus(string message)
    {
        TxtStatusBar.Text = message;
    }

    private void OnNavChanged(object sender, RoutedEventArgs e)
    {
        if (PageOverview is null) return;

        PageOverview.Visibility = NavOverview.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PageProcesses.Visibility = NavProcesses.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PageServices.Visibility = NavServices.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PageApps.Visibility = NavApps.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PageStartup.Visibility = NavStartup.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PageTweaks.Visibility = NavTweaks.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PageHistory.Visibility = NavHistory.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;

        if (NavApps.IsChecked == true && !_appsLoaded)
        {
            _ = RefreshAppsAsync();
        }
    }

    private void OnOpenProcessesClick(object sender, RoutedEventArgs e)
    {
        NavProcesses.IsChecked = true;
    }

    private void OnProcessFilterChanged(object sender, EventArgs e)
    {
        ApplyProcessFilters();
    }

    private void OnToggleProcessSuspendClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ProcessItem item }) return;

        var result = item.IsSuspended
            ? _controller.ResumeGroup(item)
            : _controller.SuspendGroup(item);

        SetStatus(result.Message);
        RefreshSystemView();
    }

    private void OnToggleExpandProcessClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ProcessItem item }) return;

        if (!_expandedProcessGroups.Add(item.RawName))
        {
            _expandedProcessGroups.Remove(item.RawName);
        }
        RefreshSystemView();
    }

    private void OnToggleBreakdownSuspendClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ProcessBreakdownItem sub }) return;

        var result = sub.IsSuspended
            ? _controller.ResumeBreakdown(sub)
            : _controller.SuspendBreakdown(sub);

        SetStatus(result.Message);
        RefreshSystemView();
    }

    private void OnToggleFocusModeClick(object sender, RoutedEventArgs e)
    {
        if (_latestSnapshot is null) return;

        var (_, message) = _controller.ToggleFocusMode(_latestSnapshot.Processes);
        SetStatus(message);
        RefreshSystemView();
    }

    private void OnResumeAllClick(object sender, RoutedEventArgs e)
    {
        int resumed = _controller.ResumeAll();
        SetStatus(resumed > 0
            ? $"{resumed} processo(s) retomado(s) com segurança."
            : "Nenhum processo congelado no momento.");
        RefreshSystemView();
    }

    private void OnRefreshStartupClick(object sender, RoutedEventArgs e)
    {
        RefreshStartupView();
        SetStatus("Lista de inicialização atualizada.");
    }

    private void OnToggleStartupClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: StartupItem item }) return;

        var (success, message) = _startupInspector.ToggleStartupItem(item);
        if (success)
        {
            _controller.RecordStartupAction(item, _startupInspector);
        }

        SetStatus(message);
        RefreshStartupView();
        ListHistory.ItemsSource = _controller.History.ToList();
    }

    private void OnUndoHistoryClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ActionHistoryEntry entry }) return;

        var (_, message) = _controller.UndoById(entry.Id);
        SetStatus(message);
        RefreshSystemView();
        RefreshStartupView();
        RefreshTweaksView();
        RefreshServicesView();
    }

    private void RefreshServicesView()
    {
        _latestServices = _servicesInspector.Scan();
        ApplyServiceFilter();
    }

    private void ApplyServiceFilter()
    {
        if (ListServices is null) return;
        int idx = CmbServiceFilter?.SelectedIndex ?? 0;
        IEnumerable<WindowsServiceItem> items = _latestServices;
        if (idx == 1) items = items.Where(s => s.IsRunning);
        else if (idx == 2) items = items.Where(s => s.Safety == SafetyLevel.Safe);

        var list = items.ToList();
        ListServices.ItemsSource = list;
        if (TxtServicesSummary is not null)
        {
            int running = _latestServices.Count(s => s.IsRunning);
            TxtServicesSummary.Text = $"{list.Count} exibidos • {running} rodando agora";
        }
    }

    private void OnRefreshServicesClick(object sender, RoutedEventArgs e)
    {
        RefreshServicesView();
        SetStatus("Lista de serviços do Windows atualizada.");
    }

    private void OnServiceFilterChanged(object sender, SelectionChangedEventArgs e)
    {
        ApplyServiceFilter();
    }

    private void OnToggleServiceClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: WindowsServiceItem item }) return;

        bool disabling = !item.IsDisabled;
        var (success, message) = _servicesInspector.ToggleDisableService(item, _isAdmin);
        if (success)
        {
            _controller.RecordServiceAction(item, disabling, _servicesInspector, _isAdmin);
        }
        SetStatus(message);
        RefreshServicesView();
        ListHistory.ItemsSource = _controller.History.ToList();
    }

    private async Task RefreshAppsAsync()
    {
        _appsLoaded = true;
        if (TxtAppsSummary is not null) TxtAppsSummary.Text = "Escaneando aplicativos UWP instalados...";
        _latestApps = await _bloatwareInspector.ScanAsync();
        ApplyAppsFilter();
    }

    private void ApplyAppsFilter()
    {
        if (ListApps is null) return;
        int idx = CmbAppsFilter?.SelectedIndex ?? 0;
        IEnumerable<AppxAppItem> items = _latestApps;
        if (idx == 1) items = items.Where(a => a.IsBloatware);

        var list = items.ToList();
        ListApps.ItemsSource = list;
        if (TxtAppsSummary is not null)
        {
            int bloatCount = _latestApps.Count(a => a.IsBloatware);
            TxtAppsSummary.Text = $"{list.Count} apps exibidos • {bloatCount} bloatware(s) detectado(s)";
        }
    }

    private async void OnRefreshAppsClick(object sender, RoutedEventArgs e)
    {
        await RefreshAppsAsync();
        SetStatus("Lista de apps UWP atualizada.");
    }

    private void OnAppsFilterChanged(object sender, SelectionChangedEventArgs e)
    {
        ApplyAppsFilter();
    }

    private async void OnUninstallAppClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: AppxAppItem app }) return;

        var confirm = MessageBox.Show(
            $"Deseja desinstalar '{app.FriendlyName}'?\n\nVocê poderá reinstalá-lo depois pela Microsoft Store se precisar.",
            "Confirmar Remoção — EasyWin",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes) return;

        SetStatus($"Desinstalando '{app.FriendlyName}'...");
        var (_, message) = await _bloatwareInspector.UninstallAsync(app);
        SetStatus(message);
        await RefreshAppsAsync();
    }

    private void OnAutoGameToggled(object sender, RoutedEventArgs e)
    {
        _autoGameWatcher.Enabled = ChkAutoGame?.IsChecked == true;
        UpdateAutoGameText();
    }

    private void OnElevateAdminClick(object sender, RoutedEventArgs e)
    {
        if (ElevationHelper.TryRestartAsAdministrator())
        {
            Close();
        }
        else
        {
            SetStatus("Elevação para Administrador cancelada.");
        }
    }

    private void OnTweakCategoryChanged(object sender, SelectionChangedEventArgs e)
    {
        ApplyTweakCategoryFilter();
    }

    private void OnToggleTweakClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: TweakItemView item }) return;

        bool applying = !item.IsApplied;
        var (success, message) = applying
            ? _tweakEngine.ApplyTweak(item.Id)
            : _tweakEngine.RestoreTweak(item.Id);

        if (success)
        {
            _controller.RecordTweakAction(item, applying, _tweakEngine);
        }

        SetStatus(message);
        RefreshTweaksView();
        ListHistory.ItemsSource = _controller.History.ToList();
    }

    private void OnApplyRecommendedTweaksClick(object sender, RoutedEventArgs e)
    {
        var (_, message) = _tweakEngine.ApplyRecommendedProfile();
        SetStatus(message);
        RefreshTweaksView();
    }

    private void OnCheckDriftClick(object sender, RoutedEventArgs e)
    {
        var (driftCount, message) = _tweakEngine.CheckAndRepairDrift(repair: false);
        if (driftCount > 0)
        {
            var (_, repairMsg) = _tweakEngine.CheckAndRepairDrift(repair: true);
            SetStatus(repairMsg);
        }
        else
        {
            SetStatus(message);
        }
        RefreshTweaksView();
    }

    private void OnCleanTempClick(object sender, RoutedEventArgs e)
    {
        var (_, _, message) = _tweakEngine.CleanUserTempFiles();
        SetStatus(message);
    }
}

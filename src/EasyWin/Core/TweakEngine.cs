using System.IO;
using System.Text.Json;
using EasyWin.Models;
using Microsoft.Win32;

namespace EasyWin.Core;

public sealed class TweakEngine
{
    private static readonly string StoreDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "EasyWin");

    private static readonly string StorePath = Path.Combine(StoreDir, "tweak_snapshots.json");

    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    private TweakSnapshotStore _store;

    public IReadOnlyList<TweakDefinition> Definitions { get; } =
    [
        new(
            "disable-start-bing",
            "Desativar busca web do Bing no Menu Iniciar",
            "Privacidade",
            "\uE721",
            "Remove sugestões da internet/Bing da pesquisa do Windows 11, deixando a busca local instantânea.",
            "Menos tráfego de rede e busca mais rápida",
            SafetyLevel.Safe,
            RecommendedProfile: true,
            [
                new(false, @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 1, RegistryValueKind.DWord)
            ]),

        new(
            "disable-start-ads",
            "Desativar anúncios e recomendações no Menu Iniciar",
            "Privacidade",
            "\uE789",
            "Impede que o Windows exiba sugestões de apps promocionais e recomendações no Menu Iniciar.",
            "Interface mais limpa, zero propagandas",
            SafetyLevel.Safe,
            RecommendedProfile: true,
            [
                new(false, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SystemPaneSuggestionsEnabled", 0, RegistryValueKind.DWord),
                new(false, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338388Enabled", 0, RegistryValueKind.DWord)
            ]),

        new(
            "disable-settings-ads",
            "Desativar sugestões nas Configurações do Windows",
            "Privacidade",
            "\uE713",
            "Remove banners e sugestões promocionais dentro das telas de Configurações do Windows 11.",
            "Menos ruído visual nas Configurações",
            SafetyLevel.Safe,
            RecommendedProfile: true,
            [
                new(false, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338393Enabled", 0, RegistryValueKind.DWord),
                new(false, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-353694Enabled", 0, RegistryValueKind.DWord),
                new(false, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-353696Enabled", 0, RegistryValueKind.DWord)
            ]),

        new(
            "disable-lockscreen-tips",
            "Desativar dicas e anúncios na Tela de Bloqueio",
            "Privacidade",
            "\uE72E",
            "Remove textos promocionais e curiosidades sobrepostas na tela de bloqueio do Windows.",
            "Tela de bloqueio limpa e leve",
            SafetyLevel.Safe,
            RecommendedProfile: true,
            [
                new(false, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "RotatingLockScreenOverlayEnabled", 0, RegistryValueKind.DWord),
                new(false, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338387Enabled", 0, RegistryValueKind.DWord)
            ]),

        new(
            "disable-advertising-id",
            "Desativar ID de Publicidade do Windows",
            "Privacidade",
            "\uE83D",
            "Impede que apps usem seu identificador único de publicidade para rastrear anúncios personalizados.",
            "Mais privacidade sem afetar nenhum app",
            SafetyLevel.Safe,
            RecommendedProfile: true,
            [
                new(false, @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", 0, RegistryValueKind.DWord)
            ]),

        new(
            "disable-tailored-telemetry",
            "Desativar experiências personalizadas de telemetria",
            "Privacidade",
            "\uE9D2",
            "Impede que a Microsoft use dados de diagnóstico para gerar recomendações e anúncios personalizados.",
            "Menos coleta em segundo plano",
            SafetyLevel.Safe,
            RecommendedProfile: true,
            [
                new(false, @"Software\Microsoft\Windows\CurrentVersion\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", 0, RegistryValueKind.DWord)
            ]),

        new(
            "hide-widgets",
            "Desativar Widgets da Barra de Tarefas",
            "Interface & Bloat",
            "\uE8A1",
            "Remove o painel de Widgets (notícias/clima) da barra de tarefas, evitando carregamento de WebView2.",
            "Alivia ~200–400 MB de RAM em background",
            SafetyLevel.Safe,
            RecommendedProfile: true,
            [
                new(false, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarDa", 0, RegistryValueKind.DWord)
            ]),

        new(
            "hide-copilot-button",
            "Ocultar botão do Copilot na Barra de Tarefas",
            "Interface & Bloat",
            "\uE8BD",
            "Remove o ícone fixo do Copilot da barra de tarefas do Windows 11.",
            "Barra de tarefas mais limpa",
            SafetyLevel.Safe,
            RecommendedProfile: false,
            [
                new(false, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowCopilotButton", 0, RegistryValueKind.DWord)
            ]),

        new(
            "disable-edge-boost",
            "Desativar pré-carregamento do Microsoft Edge em background",
            "Interface & Bloat",
            "\uE774",
            "Impede o Edge de ficar pré-carregado na RAM ao ligar o PC ou continuar rodando após fechado.",
            "Economiza RAM contínua no boot",
            SafetyLevel.Safe,
            RecommendedProfile: true,
            [
                new(false, @"Software\Policies\Microsoft\Edge", "StartupBoostEnabled", 0, RegistryValueKind.DWord),
                new(false, @"Software\Policies\Microsoft\Edge", "BackgroundModeEnabled", 0, RegistryValueKind.DWord)
            ]),

        new(
            "disable-uwp-background",
            "Restringir apps da Microsoft Store em segundo plano",
            "Performance",
            "\uE71D",
            "Impede apps UWP não essenciais de rodarem silenciosamente em segundo plano consumindo RAM e bateria.",
            "Menos processos de fundo no Windows",
            SafetyLevel.Caution,
            RecommendedProfile: false,
            [
                new(false, @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", 1, RegistryValueKind.DWord)
            ]),

        new(
            "enable-game-mode",
            "Ativar Modo de Jogo nativo do Windows 11",
            "Performance",
            "\uE7FC",
            "Prioriza recursos de CPU/GPU para jogos em tela cheia e silencia notificações do Windows Update.",
            "Frametime mais estável em jogos",
            SafetyLevel.Safe,
            RecommendedProfile: true,
            [
                new(false, @"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1, RegistryValueKind.DWord),
                new(false, @"Software\Microsoft\GameBar", "AllowAutoGameMode", 1, RegistryValueKind.DWord)
            ]),

        new(
            "faster-menus",
            "Acelerar resposta de menus do Windows",
            "Performance",
            "\uE945",
            "Reduz o atraso artificial (MenuShowDelay de 400ms para 80ms) ao abrir submenus no Windows.",
            "Sensação imediata de sistema mais ágil",
            SafetyLevel.Safe,
            RecommendedProfile: true,
            [
                new(false, @"Control Panel\Desktop", "MenuShowDelay", "80", RegistryValueKind.String)
            ])
    ];

    public TweakEngine()
    {
        _store = LoadStore();
    }

    public IReadOnlyList<TweakItemView> ScanAll()
    {
        var list = new List<TweakItemView>(Definitions.Count);
        foreach (var def in Definitions)
        {
            bool isApplied = CheckIsApplied(def);
            bool hasDrift = _store.DesiredAppliedIds.Contains(def.Id) && !isApplied;

            list.Add(new TweakItemView
            {
                Id = def.Id,
                Title = def.Title,
                Category = def.Category,
                Glyph = def.Glyph,
                Description = def.Description,
                Impact = def.Impact,
                TechnicalPath = def.TechnicalPath,
                Safety = def.Safety,
                IsApplied = isApplied,
                HasDrift = hasDrift
            });
        }
        return list;
    }

    public (bool Success, string Message) ApplyTweak(string id)
    {
        var def = Definitions.FirstOrDefault(d => d.Id == id);
        if (def is null) return (false, "Ajuste não encontrado.");

        try
        {
            // Salva backup do valor original apenas se ainda não houver backup salvo
            if (!_store.Backups.ContainsKey(def.Id))
            {
                var backups = new List<RegistryBackupValue>();
                foreach (var rule in def.Rules)
                {
                    backups.Add(ReadBackup(rule));
                }
                _store.Backups[def.Id] = backups;
            }

            foreach (var rule in def.Rules)
            {
                WriteRule(rule, rule.OptimizedValue);
            }

            _store.DesiredAppliedIds.Add(def.Id);
            SaveStore();
            return (true, $"Aplicado com snapshot reversível: '{def.Title}'.");
        }
        catch (Exception ex)
        {
            return (false, $"Não foi possível aplicar '{def.Title}': {ex.Message}");
        }
    }

    public (bool Success, string Message) RestoreTweak(string id)
    {
        var def = Definitions.FirstOrDefault(d => d.Id == id);
        if (def is null) return (false, "Ajuste não encontrado.");

        try
        {
            if (_store.Backups.TryGetValue(def.Id, out var backups))
            {
                foreach (var b in backups)
                {
                    RestoreBackup(b);
                }
                _store.Backups.Remove(def.Id);
            }
            else
            {
                // Se já estava aplicado antes do EasyWin, remove ou reverte o valor com segurança
                foreach (var rule in def.Rules)
                {
                    DeleteRuleValue(rule);
                }
            }

            _store.DesiredAppliedIds.Remove(def.Id);
            SaveStore();
            return (true, $"Restaurado ao padrão original do Windows: '{def.Title}'.");
        }
        catch (Exception ex)
        {
            return (false, $"Erro ao restaurar '{def.Title}': {ex.Message}");
        }
    }

    public (int AppliedCount, string Message) ApplyRecommendedProfile()
    {
        int count = 0;
        foreach (var def in Definitions.Where(d => d.RecommendedProfile))
        {
            if (!CheckIsApplied(def))
            {
                var (ok, _) = ApplyTweak(def.Id);
                if (ok) count++;
            }
        }
        return (count, count > 0
            ? $"Perfil Recomendado aplicado ({count} ajuste(s) seguro(s) ativado(s) com backup reversível)."
            : "Todos os ajustes do Perfil Recomendado já estão ativos.");
    }

    public (int DriftCount, string Message) CheckAndRepairDrift(bool repair)
    {
        var drifted = Definitions
            .Where(d => _store.DesiredAppliedIds.Contains(d.Id) && !CheckIsApplied(d))
            .ToList();

        if (drifted.Count == 0)
        {
            return (0, "Guardião Anti-Update: nenhum ajuste foi revertido pelo Windows Update.");
        }

        if (!repair)
        {
            return (drifted.Count, $"Atenção: {drifted.Count} ajuste(s) foram religados pelo Windows Update.");
        }

        int fixedCount = 0;
        foreach (var def in drifted)
        {
            var (ok, _) = ApplyTweak(def.Id);
            if (ok) fixedCount++;
        }
        return (fixedCount, $"Guardião Anti-Update: {fixedCount} ajuste(s) reaplicado(s) conforme seu perfil.");
    }

    public (long FreedBytes, int FilesRemoved, string Message) CleanUserTempFiles()
    {
        string tempPath = Path.GetTempPath();
        long freed = 0;
        int removed = 0;

        try
        {
            foreach (string file in Directory.EnumerateFiles(tempPath, "*", SearchOption.TopDirectoryOnly))
            {
                try
                {
                    var fi = new FileInfo(file);
                    long len = fi.Length;
                    fi.Delete();
                    freed += len;
                    removed++;
                }
                catch
                {
                    // Ignora arquivos em uso por processos ativos
                }
            }
        }
        catch
        {
            // Ignora erros de listagem
        }

        double mb = freed / (1024.0 * 1024.0);
        return (freed, removed, removed > 0
            ? $"Limpeza segura concluída: {removed} arquivo(s) temporário(s) removido(s) ({mb:F1} MB liberados)."
            : "Pasta temporária do usuário já está limpa (apenas arquivos em uso).");
    }

    private static bool CheckIsApplied(TweakDefinition def)
    {
        foreach (var rule in def.Rules)
        {
            using var root = rule.IsLocalMachine ? Registry.LocalMachine : Registry.CurrentUser;
            using var key = root.OpenSubKey(rule.SubKey, writable: false);
            object? current = key?.GetValue(rule.ValueName);
            if (current is null) return false;
            if (!string.Equals(current.ToString(), rule.OptimizedValue.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }
        return def.Rules.Count > 0;
    }

    private static RegistryBackupValue ReadBackup(RegistryRule rule)
    {
        using var root = rule.IsLocalMachine ? Registry.LocalMachine : Registry.CurrentUser;
        using var key = root.OpenSubKey(rule.SubKey, writable: false);
        object? val = key?.GetValue(rule.ValueName);
        return new RegistryBackupValue
        {
            IsLocalMachine = rule.IsLocalMachine,
            SubKey = rule.SubKey,
            ValueName = rule.ValueName,
            Existed = val is not null,
            OriginalValue = val?.ToString(),
            ValueKind = val is not null ? key!.GetValueKind(rule.ValueName) : rule.ValueKind
        };
    }

    private static void WriteRule(RegistryRule rule, object value)
    {
        using var root = rule.IsLocalMachine ? Registry.LocalMachine : Registry.CurrentUser;
        using var key = root.CreateSubKey(rule.SubKey, writable: true)
            ?? throw new InvalidOperationException($"Falha ao abrir chave {rule.SubKey}.");
        key.SetValue(rule.ValueName, value, rule.ValueKind);
    }

    private static void RestoreBackup(RegistryBackupValue backup)
    {
        using var root = backup.IsLocalMachine ? Registry.LocalMachine : Registry.CurrentUser;
        if (!backup.Existed)
        {
            using var key = root.OpenSubKey(backup.SubKey, writable: true);
            key?.DeleteValue(backup.ValueName, throwOnMissingValue: false);
            return;
        }

        using var writeKey = root.CreateSubKey(backup.SubKey, writable: true);
        if (writeKey is null) return;

        object restored = backup.ValueKind == RegistryValueKind.DWord && int.TryParse(backup.OriginalValue, out int intVal)
            ? intVal
            : (object)(backup.OriginalValue ?? string.Empty);

        writeKey.SetValue(backup.ValueName, restored, backup.ValueKind);
    }

    private static void DeleteRuleValue(RegistryRule rule)
    {
        using var root = rule.IsLocalMachine ? Registry.LocalMachine : Registry.CurrentUser;
        using var key = root.OpenSubKey(rule.SubKey, writable: true);
        key?.DeleteValue(rule.ValueName, throwOnMissingValue: false);
    }

    private static TweakSnapshotStore LoadStore()
    {
        try
        {
            if (File.Exists(StorePath))
            {
                string json = File.ReadAllText(StorePath);
                return JsonSerializer.Deserialize<TweakSnapshotStore>(json) ?? new TweakSnapshotStore();
            }
        }
        catch
        {
            // Se o arquivo estiver corrompido, inicia limpo sem travar o app
        }
        return new TweakSnapshotStore();
    }

    private void SaveStore()
    {
        Directory.CreateDirectory(StoreDir);
        File.WriteAllText(StorePath, JsonSerializer.Serialize(_store, JsonOpts));
    }
}

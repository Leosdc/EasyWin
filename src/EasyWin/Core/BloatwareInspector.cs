using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using EasyWin.Models;

namespace EasyWin.Core;

public sealed class BloatwareInspector
{
    private sealed record AppxKnowledge(string FriendlyName, string Category, string Description, bool IsBloatware, SafetyLevel Safety);

    private static readonly Dictionary<string, AppxKnowledge> KnownApps = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Clipchamp.Clipchamp"] = new("Microsoft Clipchamp", "Bloatware", "Editor de vídeo web pré-instalado no Windows 11.", true, SafetyLevel.Safe),
        ["Microsoft.BingNews"] = new("Microsoft Notícias (Bing News)", "Bloatware", "Feed de notícias que alimenta Widgets e notificações.", true, SafetyLevel.Safe),
        ["Microsoft.BingWeather"] = new("MSN Clima (Bing Weather)", "Bloatware", "App de previsão do tempo pré-instalado.", true, SafetyLevel.Safe),
        ["Microsoft.BingFinance"] = new("MSN Finanças", "Bloatware", "App de notícias financeiras pré-instalado.", true, SafetyLevel.Safe),
        ["Microsoft.BingSearch"] = new("Bing Search (Extensão)", "Bloatware", "Integração web do Bing na barra de busca.", true, SafetyLevel.Safe),
        ["Microsoft.MicrosoftSolitaireCollection"] = new("Microsoft Solitaire (Paciência)", "Bloatware", "Coleção de jogos de cartas com anúncios pré-instalada.", true, SafetyLevel.Safe),
        ["Microsoft.WindowsFeedbackHub"] = new("Hub de Feedback", "Bloatware", "App para enviar diagnósticos e sugestões à Microsoft.", true, SafetyLevel.Safe),
        ["Microsoft.GetHelp"] = new("Obter Ajuda (Get Help)", "Bloatware", "Assistente de suporte remoto da Microsoft.", true, SafetyLevel.Safe),
        ["Microsoft.Getstarted"] = new("Dicas do Windows (Get Started)", "Bloatware", "Tutorial e sugestões iniciais do Windows 11.", true, SafetyLevel.Safe),
        ["Microsoft.549981C3F5F10"] = new("Cortana (Legado)", "Bloatware", "Assistente descontinuada da Microsoft.", true, SafetyLevel.Safe),
        ["Microsoft.People"] = new("Pessoas (Microsoft People)", "Bloatware", "Agenda de contatos legada integrada ao Mail.", true, SafetyLevel.Safe),
        ["Microsoft.Todos"] = new("Microsoft To Do", "Bloatware", "Lista de tarefas pré-instalada.", true, SafetyLevel.Safe),
        ["Microsoft.MicrosoftOfficeHub"] = new("Microsoft 365 (Hub Promocional)", "Bloatware", "Atalho/hub promocional do Office 365.", true, SafetyLevel.Safe),
        ["Microsoft.PowerAutomateDesktop"] = new("Power Automate Desktop", "Bloatware", "Automação corporativa pré-instalada no Windows 11.", true, SafetyLevel.Safe),
        ["Microsoft.WindowsMaps"] = new("Mapas do Windows", "Bloatware", "Aplicativo de mapas offline da Microsoft.", true, SafetyLevel.Safe),
        ["Microsoft.ZuneVideo"] = new("Filmes e TV", "Bloatware", "Reprodutor de vídeo legado da loja Microsoft.", true, SafetyLevel.Safe),
        ["Microsoft.ZuneMusic"] = new("Media Player / Groove", "Mídia", "Reprodutor de música e vídeo padrão do Windows 11.", false, SafetyLevel.Caution),
        ["Microsoft.YourPhone"] = new("Vincular ao Celular (Phone Link)", "Background", "Mantém processo em background para sincronizar smartphone.", true, SafetyLevel.Safe),
        ["Microsoft.GamingApp"] = new("Aplicativo Xbox", "Jogos", "Loja e launcher do Xbox Game Pass (remova só se não usa Game Pass).", false, SafetyLevel.Caution),
        ["Microsoft.XboxGamingOverlay"] = new("Xbox Game Bar", "Jogos", "Overlay Win+G para gravação e áudio em jogos.", false, SafetyLevel.Caution),
        ["Microsoft.WindowsStore"] = new("Microsoft Store", "Essencial", "Loja oficial do Windows (protegida contra remoção acidental).", false, SafetyLevel.SystemCritical),
        ["Microsoft.WindowsTerminal"] = new("Windows Terminal", "Desenvolvimento", "Terminal moderno oficial da Microsoft.", false, SafetyLevel.Caution),
        ["Microsoft.WindowsCalculator"] = new("Calculadora", "Utilitário", "Calculadora nativa do Windows 11.", false, SafetyLevel.Caution),
        ["Microsoft.ScreenSketch"] = new("Ferramenta de Captura", "Utilitário", "Captura de tela (Win+Shift+S) nativa do Windows 11.", false, SafetyLevel.Caution),
        ["Microsoft.Windows.Photos"] = new("Fotos do Windows", "Mídia", "Visualizador de imagens padrão do Windows 11.", false, SafetyLevel.Caution),
        ["Microsoft.Paint"] = new("Paint", "Utilitário", "Editor de imagens nativo do Windows 11.", false, SafetyLevel.Caution),
        ["Microsoft.WindowsNotepad"] = new("Bloco de Notas", "Utilitário", "Editor de texto nativo do Windows 11.", false, SafetyLevel.Caution),
    };

    private sealed class RawAppx
    {
        public string? Name { get; set; }
        public string? PackageFullName { get; set; }
    }

    public async Task<IReadOnlyList<AppxAppItem>> ScanAsync()
    {
        return await Task.Run(() =>
        {
            var results = new List<AppxAppItem>();
            try
            {
                using var proc = Process.Start(new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"Get-AppxPackage | Where-Object { -not $_.IsFramework -and -not $_.NonRemovable } | Select-Object Name, PackageFullName | ConvertTo-Json -Compress\"",
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                });

                if (proc is null) return results;
                string output = proc.StandardOutput.ReadToEnd();
                proc.WaitForExit(12000);

                if (string.IsNullOrWhiteSpace(output)) return results;
                output = output.Trim();

                List<RawAppx>? rawList = output.StartsWith('[')
                    ? JsonSerializer.Deserialize<List<RawAppx>>(output)
                    : (JsonSerializer.Deserialize<RawAppx>(output) is { } single ? [single] : []);

                if (rawList is null) return results;

                foreach (var raw in rawList)
                {
                    if (string.IsNullOrWhiteSpace(raw.Name) || string.IsNullOrWhiteSpace(raw.PackageFullName)) continue;

                    if (KnownApps.TryGetValue(raw.Name, out var info))
                    {
                        results.Add(new AppxAppItem
                        {
                            Name = raw.Name,
                            PackageFullName = raw.PackageFullName,
                            FriendlyName = info.FriendlyName,
                            Category = info.Category,
                            Description = info.Description,
                            IsBloatware = info.IsBloatware,
                            Safety = info.Safety
                        });
                    }
                    else if (raw.Name.StartsWith("Microsoft.", StringComparison.OrdinalIgnoreCase) &&
                             !raw.Name.Contains("VCLibs", StringComparison.OrdinalIgnoreCase) &&
                             !raw.Name.Contains("UI.Xaml", StringComparison.OrdinalIgnoreCase) &&
                             !raw.Name.Contains("NET.Native", StringComparison.OrdinalIgnoreCase) &&
                             !raw.Name.Contains("WindowsAppRuntime", StringComparison.OrdinalIgnoreCase))
                    {
                        results.Add(new AppxAppItem
                        {
                            Name = raw.Name,
                            PackageFullName = raw.PackageFullName,
                            FriendlyName = raw.Name.Replace("Microsoft.", ""),
                            Category = "App Store",
                            Description = $"Pacote UWP da Microsoft ({raw.Name}).",
                            IsBloatware = false,
                            Safety = SafetyLevel.Caution
                        });
                    }
                }
            }
            catch
            {
                // Degradação segura se PowerShell estiver restrito
            }

            return results
                .OrderByDescending(a => a.IsBloatware)
                .ThenBy(a => a.FriendlyName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        });
    }

    private static readonly Regex SafePackagePattern = new(@"^[A-Za-z0-9._-]+$", RegexOptions.Compiled);

    public async Task<(bool Success, string Message)> UninstallAsync(AppxAppItem app)
    {
        if (!app.CanUninstall)
        {
            return (false, $"'{app.FriendlyName}' é protegido contra remoção para não quebrar o Windows.");
        }

        if (!SafePackagePattern.IsMatch(app.PackageFullName))
        {
            return (false, "Identificador de pacote inválido bloqueado pela validação de segurança.");
        }

        return await Task.Run(() =>
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                psi.ArgumentList.Add("-NoProfile");
                psi.ArgumentList.Add("-ExecutionPolicy");
                psi.ArgumentList.Add("Bypass");
                psi.ArgumentList.Add("-Command");
                psi.ArgumentList.Add("Remove-AppxPackage -Package $env:EASYWIN_APPX_PKG -ErrorAction Stop");
                psi.Environment["EASYWIN_APPX_PKG"] = app.PackageFullName;

                using var proc = Process.Start(psi);
                if (proc is null) return (false, "Não foi possível iniciar o PowerShell.");
                string err = proc.StandardError.ReadToEnd();
                proc.WaitForExit(20000);

                if (proc.ExitCode == 0)
                {
                    return (true, $"'{app.FriendlyName}' desinstalado com sucesso (pode ser reinstalado pela Microsoft Store).");
                }
                return (false, $"Falha ao remover '{app.FriendlyName}': {err.Trim()}");
            }
            catch (Exception ex)
            {
                return (false, $"Erro ao remover '{app.FriendlyName}': {ex.Message}");
            }
        });
    }
}

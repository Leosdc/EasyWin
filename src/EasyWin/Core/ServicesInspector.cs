using System.Diagnostics;
using System.Runtime.InteropServices;
using EasyWin.Models;
using Microsoft.Win32;

namespace EasyWin.Core;

public sealed class ServicesInspector
{
    private sealed record ServiceMetadata(
        string ServiceName,
        string FriendlyName,
        string Category,
        string Description,
        string ImpactIfDisabled,
        SafetyLevel Safety
    );

    private static readonly IReadOnlyList<ServiceMetadata> CuratedServices =
    [
        new("DiagTrack", "Telemetria & Experiências Conectadas", "Privacidade",
            "Envia dados de uso e diagnóstico do Windows para a Microsoft em segundo plano.",
            "Sem impacto no uso diário (desativa telemetria e Feedback Hub).", SafetyLevel.Safe),

        new("dmwappushservice", "Roteamento WAP de Telemetria", "Privacidade",
            "Serviço auxiliar usado pelo Windows para encaminhar mensagens de telemetria.",
            "Nenhum impacto para usuários domésticos.", SafetyLevel.Safe),

        new("SysMain", "SysMain (Antigo Superfetch)", "Performance",
            "Pré-carrega apps frequentes na RAM. Em SSDs NVMe modernos costuma gerar leituras desnecessárias.",
            "Seguro desativar em SSDs; em HDs mecânicos pode deixar abertura inicial levemente mais lenta.", SafetyLevel.Safe),

        new("WSearch", "Windows Search (Indexação)", "Performance",
            "Indexa arquivos e e-mails continuamente em segundo plano (frequentemente causa picos de disco).",
            "A busca de arquivos no Explorer fica sem índice (ainda funciona, porém mais lenta).", SafetyLevel.Caution),

        new("MapsBroker", "Gerenciador de Mapas Offline", "Background",
            "Verifica atualizações de mapas baixados no aplicativo Mapas do Windows.",
            "Apenas o app Mapas offline deixa de atualizar mapas automaticamente.", SafetyLevel.Safe),

        new("WerSvc", "Relatório de Erros do Windows", "Privacidade",
            "Coleta dumps de travamento e envia relatórios de erro para a Microsoft.",
            "Sem impacto no uso diário.", SafetyLevel.Safe),

        new("Fax", "Serviço de Fax do Windows", "Legado",
            "Permite enviar e receber faxes analógicos.",
            "Nenhum impacto (a menos que você use fax).", SafetyLevel.Safe),

        new("RemoteRegistry", "Registro Remoto", "Segurança",
            "Permite que outros computadores na rede alterem o Registro desta máquina.",
            "Mais segurança ao deixar desativado.", SafetyLevel.Safe),

        new("RetailDemo", "Modo Demonstração de Loja", "Bloat",
            "Usado apenas em PCs expostos em vitrines de lojas.",
            "Nenhum impacto.", SafetyLevel.Safe),

        new("PcaSvc", "Assistente de Compatibilidade de Programas", "Background",
            "Monitora apps antigos para detectar problemas de compatibilidade.",
            "Apps muito antigos podem precisar de modo de compatibilidade manual.", SafetyLevel.Caution),

        new("DoSvc", "Otimização de Entrega (Update P2P)", "Rede",
            "Usa sua conexão para baixar e compartilhar partes do Windows Update com outros PCs.",
            "Downloads da Microsoft Store podem usar apenas servidor direto.", SafetyLevel.Caution),

        new("Spooler", "Spooler de Impressão", "Periféricos",
            "Gerencia filas de impressão e impressoras PDF virtuais.",
            "Desative apenas se você nunca imprime nem usa 'Imprimir em PDF'.", SafetyLevel.Caution),

        new("bthserv", "Serviço de Suporte Bluetooth", "Periféricos",
            "Gerencia fones, controles, mouses e dispositivos Bluetooth.",
            "Desativar desliga completamente o Bluetooth.", SafetyLevel.Caution),

        new("XblAuthManager", "Xbox Live — Autenticação", "Jogos",
            "Autenticação para jogos do Xbox Game Pass e Microsoft Store.",
            "Desative apenas se você não usa Xbox / Game Pass.", SafetyLevel.Caution),

        new("XblGameSave", "Xbox Live — Saves na Nuvem", "Jogos",
            "Sincroniza progresso de jogos do Xbox/Game Pass na nuvem.",
            "Jogos do Game Pass deixam de sincronizar saves.", SafetyLevel.Caution),

        new("wuauserv", "Windows Update", "Sistema",
            "Baixa e instala atualizações de segurança e drivers do Windows 11.",
            "Crítico para segurança; recomendado manter ativo.", SafetyLevel.SystemCritical),

        new("WinDefend", "Windows Defender Antivírus", "Segurança",
            "Proteção em tempo real contra malware e ransomware.",
            "Crítico para segurança do sistema.", SafetyLevel.SystemCritical),

        new("AudioSrv", "Áudio do Windows", "Sistema",
            "Gerencia todo o som de entrada e saída do sistema.",
            "Crítico — sem ele o PC fica mudo.", SafetyLevel.SystemCritical)
    ];

    private const uint SC_MANAGER_CONNECT = 0x0001;
    private const uint SERVICE_QUERY_STATUS = 0x0004;
    private const uint SERVICE_RUNNING = 0x00000004;

    [StructLayout(LayoutKind.Sequential)]
    private struct SERVICE_STATUS
    {
        public uint dwServiceType;
        public uint dwCurrentState;
        public uint dwControlsAccepted;
        public uint dwWin32ExitCode;
        public uint dwServiceSpecificExitCode;
        public uint dwCheckPoint;
        public uint dwWaitHint;
    }

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr OpenSCManager(string? machineName, string? databaseName, uint dwAccess);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr OpenService(IntPtr hSCManager, string lpServiceName, uint dwDesiredAccess);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryServiceStatus(IntPtr hService, out SERVICE_STATUS lpServiceStatus);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseServiceHandle(IntPtr hSCObject);

    public IReadOnlyList<WindowsServiceItem> Scan()
    {
        var results = new List<WindowsServiceItem>(CuratedServices.Count);
        IntPtr scm = OpenSCManager(null, null, SC_MANAGER_CONNECT);

        try
        {
            foreach (var meta in CuratedServices)
            {
                string startMode = ReadStartMode(meta.ServiceName);
                if (startMode == "Não instalado") continue;

                string state = QueryLiveState(scm, meta.ServiceName);
                results.Add(new WindowsServiceItem
                {
                    ServiceName = meta.ServiceName,
                    FriendlyName = meta.FriendlyName,
                    Category = meta.Category,
                    Description = $"{meta.Description} {meta.ImpactIfDisabled}",
                    ImpactIfDisabled = meta.ImpactIfDisabled,
                    Safety = meta.Safety,
                    CurrentState = state,
                    StartMode = startMode
                });
            }
        }
        finally
        {
            if (scm != IntPtr.Zero) CloseServiceHandle(scm);
        }

        return results;
    }

    public (bool Success, string Message) ToggleDisableService(WindowsServiceItem item, bool isAdmin)
    {
        if (!item.CanModify)
        {
            return (false, $"Bloqueado por segurança: '{item.FriendlyName}' é crítico para o Windows.");
        }

        if (!isAdmin)
        {
            return (false, "Alterar Serviços do Windows exige Administrador. Clique em 'Reiniciar como Admin' no topo.");
        }

        if (!CuratedServices.Any(s => s.ServiceName.Equals(item.ServiceName, StringComparison.OrdinalIgnoreCase) && s.Safety != SafetyLevel.SystemCritical))
        {
            return (false, $"Bloqueado por segurança: serviço '{item.ServiceName}' fora da lista permitida.");
        }

        try
        {
            if (item.IsDisabled)
            {
                RunSc("config", item.ServiceName, "start=", "demand");
                return (true, $"Serviço '{item.FriendlyName}' reativado (início Manual).");
            }
            else
            {
                RunSc("stop", item.ServiceName);
                RunSc("config", item.ServiceName, "start=", "disabled");
                return (true, $"Serviço '{item.FriendlyName}' parado e desativado com reversão disponível.");
            }
        }
        catch (Exception ex)
        {
            return (false, $"Erro ao alterar serviço '{item.ServiceName}': {ex.Message}");
        }
    }

    private static string ReadStartMode(string serviceName)
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\{serviceName}", writable: false);
            if (key is null) return "Não instalado";
            int start = Convert.ToInt32(key.GetValue("Start", 3));
            return start switch
            {
                2 => "Automático",
                3 => "Manual",
                4 => "Desativado",
                _ => "Sistema"
            };
        }
        catch
        {
            return "Desconhecido";
        }
    }

    private static string QueryLiveState(IntPtr scm, string serviceName)
    {
        if (scm == IntPtr.Zero) return "Desconhecido";
        IntPtr svc = OpenService(scm, serviceName, SERVICE_QUERY_STATUS);
        if (svc == IntPtr.Zero) return "Parado";
        try
        {
            if (QueryServiceStatus(svc, out var status))
            {
                return status.dwCurrentState == SERVICE_RUNNING ? "Rodando" : "Parado";
            }
            return "Parado";
        }
        finally
        {
            CloseServiceHandle(svc);
        }
    }

    private static void RunSc(params string[] args)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "sc.exe",
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (string arg in args)
        {
            psi.ArgumentList.Add(arg);
        }

        using var proc = Process.Start(psi);
        proc?.WaitForExit(5000);
    }
}

using EasyWin.Models;

namespace EasyWin.Core;

public static class ProcessKnowledgeBase
{
    private static readonly Dictionary<string, ProcessKnowledge> Known = new(StringComparer.OrdinalIgnoreCase)
    {
        // Críticos do Windows (nunca congelar)
        ["System"] = new("Kernel do Windows", "Sistema", "Núcleo do sistema operacional que gerencia hardware e drivers.", SafetyLevel.SystemCritical),
        ["Registry"] = new("Registro do Windows", "Sistema", "Mantém as configurações centrais do Windows em memória.", SafetyLevel.SystemCritical),
        ["Memory Compression"] = new("Compressão de Memória", "Sistema", "Compacta páginas de RAM inativas do Windows para evitar uso lento de disco.", SafetyLevel.SystemCritical),
        ["smss"] = new("Gerenciador de Sessão", "Sistema", "Inicializa e mantém a sessão do Windows.", SafetyLevel.SystemCritical),
        ["csrss"] = new("Subsistema Win32", "Sistema", "Processo essencial da interface e subsistema do Windows.", SafetyLevel.SystemCritical),
        ["wininit"] = new("Inicialização do Windows", "Sistema", "Inicia serviços essenciais do sistema no boot.", SafetyLevel.SystemCritical),
        ["winlogon"] = new("Login do Windows", "Sistema", "Gerencia entrada, bloqueio de tela e Ctrl+Alt+Del.", SafetyLevel.SystemCritical),
        ["services"] = new("Gerenciador de Serviços", "Sistema", "Controla todos os serviços de fundo do Windows.", SafetyLevel.SystemCritical),
        ["lsass"] = new("Segurança Local (LSASS)", "Sistema", "Autenticação, senhas e políticas de segurança do Windows.", SafetyLevel.SystemCritical),
        ["dwm"] = new("Gerenciador de Janelas (DWM)", "Sistema", "Desenha janelas, transparências Mica e animações na tela.", SafetyLevel.SystemCritical),
        ["explorer"] = new("Área de Trabalho & Barra de Tarefas", "Sistema", "Explorador de arquivos, barra de tarefas e área de trabalho.", SafetyLevel.SystemCritical),
        ["svchost"] = new("Serviços Internos do Windows", "Sistema", "Hospeda serviços do Windows (rede, áudio, update, telemetria e drivers).", SafetyLevel.SystemCritical),
        ["audiodg"] = new("Isolamento de Áudio", "Sistema", "Processa o som do Windows e efeitos de áudio.", SafetyLevel.SystemCritical),
        ["ctfmon"] = new("Teclado & Idioma", "Sistema", "Gerencia layout de teclado, acentuação e entrada de texto.", SafetyLevel.SystemCritical),
        ["TextInputHost"] = new("Entrada de Texto & Emoji", "Sistema", "Interface do Windows 11 para emojis, histórico de área de transferência e teclado virtual.", SafetyLevel.Caution),
        ["SystemSettings"] = new("Configurações do Windows", "Sistema", "Aplicativo oficial de Configurações do Windows 11 (mantido em cache na RAM).", SafetyLevel.Safe, true),
        ["LockApp"] = new("Tela de Bloqueio", "Sistema", "Interface da tela de bloqueio do Windows 11 mantida em espera na RAM.", SafetyLevel.Safe, true),
        ["EasyWin"] = new("EasyWin (Este App)", "Sistema", "Monitor e controle reversível do Windows 11.", SafetyLevel.SystemCritical),

        // Serviços pesados de fundo do Windows 11
        ["MsMpEng"] = new("Windows Defender (Antivírus)", "Segurança", "Proteção em tempo real da Microsoft. Costuma dar picos de CPU/disco em varreduras.", SafetyLevel.SystemCritical),
        ["TiWorker"] = new("Windows Update (Instalador)", "Sistema", "Instala e prepara atualizações do Windows em segundo plano (causa picos de disco/CPU).", SafetyLevel.Caution),
        ["SearchIndexer"] = new("Indexador de Busca do Windows", "Background", "Lê seus arquivos em segundo plano para acelerar a busca do menu Iniciar.", SafetyLevel.Safe, true),
        ["SearchHost"] = new("Busca do Menu Iniciar", "Background", "Interface de pesquisa do Windows 11 (baseada em WebView).", SafetyLevel.Safe, true),
        ["Widgets"] = new("Widgets do Windows 11", "Background", "Painel de notícias/clima que mantém processos WebView na RAM.", SafetyLevel.Safe, true),
        ["WidgetService"] = new("Serviço de Widgets", "Background", "Alimenta os cartões de notícias e clima em segundo plano.", SafetyLevel.Safe, true),
        ["msedgewebview2"] = new("Motor WebView2 (Apps embutidos)", "Background", "Motor do Edge usado em segundo plano por Widgets, Teams, Copilot e apps do Windows.", SafetyLevel.Caution),
        ["PhoneExperienceHost"] = new("Vincular ao Celular", "Background", "Sincronização com smartphone Android/iPhone em segundo plano.", SafetyLevel.Safe, true),
        ["StartMenuExperienceHost"] = new("Menu Iniciar", "Sistema", "Interface visual do Menu Iniciar do Windows 11.", SafetyLevel.Caution),
        ["RuntimeBroker"] = new("Gerenciador de Permissões UWP", "Sistema", "Controla permissões de apps da Microsoft Store em segundo plano.", SafetyLevel.Caution),
        ["WmiPrvSE"] = new("Provedor WMI", "Sistema", "Responde consultas de hardware e monitoramento feitas por outros apps.", SafetyLevel.Caution),
        ["CompatTelRunner"] = new("Telemetria de Compatibilidade", "Background", "Coleta diagnósticos para o Windows Update. Frequentemente causa picos de disco.", SafetyLevel.Safe, true),
        ["OneDrive"] = new("Microsoft OneDrive", "Nuvem", "Sincroniza pastas com a nuvem em segundo plano.", SafetyLevel.Safe, true),

        // GPU / NVIDIA / AMD / Streaming
        ["NVIDIA Overlay"] = new("NVIDIA Overlay (ShadowPlay)", "GPU / Vídeo", "Overlay Alt+Z da NVIDIA para gravação/replay de jogos (consome bastante RAM e VRAM).", SafetyLevel.Safe, true),
        ["nvcontainer"] = new("NVIDIA Container", "GPU / Vídeo", "Serviço de fundo da NVIDIA para telemetria, painel e overlay.", SafetyLevel.Caution),
        ["NVDisplay.Container"] = new("Driver de Vídeo NVIDIA", "GPU / Vídeo", "Serviço principal de vídeo e monitor da placa NVIDIA.", SafetyLevel.SystemCritical),
        ["parsecd"] = new("Parsec (Acesso Remoto)", "Mídia", "Serviço de streaming/acesso remoto de baixa latência em segundo plano.", SafetyLevel.Safe, true),

        // PowerToys
        ["Microsoft.CmdPal.UI"] = new("PowerToys Command Palette", "Utilitário", "Paleta de comandos rápida do Microsoft PowerToys mantida em memória.", SafetyLevel.Safe, true),
        ["PowerToys.QuickAccess"] = new("PowerToys Quick Access", "Utilitário", "Menu rápido do PowerToys na bandeja do sistema.", SafetyLevel.Safe, true),
        ["PowerToys.ShortcutGuide"] = new("PowerToys Guia de Atalhos", "Utilitário", "Overlay de atalhos de teclado do PowerToys.", SafetyLevel.Safe, true),
        ["PowerToys.Peek.UI"] = new("PowerToys Peek", "Utilitário", "Pré-visualização rápida de arquivos do PowerToys.", SafetyLevel.Safe, true),
        ["PowerToys"] = new("Microsoft PowerToys", "Utilitário", "Conjunto de utilitários extras para Windows 11.", SafetyLevel.Caution),

        // Navegadores
        ["chrome"] = new("Google Chrome", "Navegador", "Navegador web (cada aba/extensão abre um processo separado na RAM).", SafetyLevel.Safe, true),
        ["msedge"] = new("Microsoft Edge", "Navegador", "Navegador da Microsoft (costuma manter pré-carregamento em segundo plano).", SafetyLevel.Safe, true),
        ["firefox"] = new("Mozilla Firefox", "Navegador", "Navegador web com múltiplos processos de conteúdo.", SafetyLevel.Safe, true),
        ["brave"] = new("Brave Browser", "Navegador", "Navegador baseado em Chromium.", SafetyLevel.Safe, true),
        ["opera"] = new("Opera", "Navegador", "Navegador web.", SafetyLevel.Safe, true),

        // Comunicação & Mídia
        ["Discord"] = new("Discord", "Comunicação", "Chat de voz e texto (Electron). Consome RAM contínua em segundo plano.", SafetyLevel.Safe, true),
        ["Teams"] = new("Microsoft Teams", "Comunicação", "Reuniões e chat corporativo (alto consumo de RAM em idle).", SafetyLevel.Safe, true),
        ["ms-teams"] = new("Microsoft Teams", "Comunicação", "Reuniões e chat corporativo (WebView2).", SafetyLevel.Safe, true),
        ["Slack"] = new("Slack", "Comunicação", "Chat corporativo (Electron).", SafetyLevel.Safe, true),
        ["WhatsApp"] = new("WhatsApp Desktop", "Comunicação", "Mensagens em segundo plano.", SafetyLevel.Safe, true),
        ["WhatsApp.Root"] = new("WhatsApp Desktop", "Comunicação", "Aplicativo nativo do WhatsApp rodando em segundo plano na RAM.", SafetyLevel.Safe, true),
        ["Spotify"] = new("Spotify", "Mídia", "Streaming de música.", SafetyLevel.Safe, false),

        // Jogos & Launchers
        ["steam"] = new("Steam", "Jogos", "Plataforma de jogos e atualizações em segundo plano.", SafetyLevel.Safe, false),
        ["steamwebhelper"] = new("Steam (Interface Web)", "Jogos", "Navegador interno da loja/overlay da Steam (consome bastante RAM).", SafetyLevel.Safe, true),
        ["EpicGamesLauncher"] = new("Epic Games Launcher", "Jogos", "Loja e atualizador de jogos da Epic.", SafetyLevel.Safe, true),
        ["RiotClientServices"] = new("Riot Client", "Jogos", "Launcher da Riot Games rodando na bandeja.", SafetyLevel.Safe, true),
        ["Battle.net"] = new("Battle.net", "Jogos", "Launcher da Blizzard em segundo plano.", SafetyLevel.Safe, true),
        ["lghub_agent"] = new("Logitech G HUB", "Periféricos", "Perfis de mouse, teclado e headset Logitech.", SafetyLevel.Caution),
        ["lghub"] = new("Logitech G HUB (UI)", "Periféricos", "Interface visual do Logitech G HUB.", SafetyLevel.Safe, true),

        // Desenvolvimento
        ["Code"] = new("Visual Studio Code", "Desenvolvimento", "Editor de código (Electron + servidores de linguagem).", SafetyLevel.Caution),
        ["devenv"] = new("Visual Studio", "Desenvolvimento", "IDE completa da Microsoft.", SafetyLevel.Caution),
        ["Docker Desktop"] = new("Docker Desktop", "Desenvolvimento", "Gerenciador de containers (reserva bastante RAM na VM).", SafetyLevel.Safe, true),
        ["vmmem"] = new("WSL / Docker (Memória Virtual)", "Desenvolvimento", "Memória alocada pelo WSL2 ou Docker Desktop.", SafetyLevel.Caution),
        ["vmmemWSL"] = new("WSL2 (Linux no Windows)", "Desenvolvimento", "Memória reservada pela máquina virtual Linux do WSL2.", SafetyLevel.Caution),
        ["node"] = new("Node.js", "Desenvolvimento", "Runtime JavaScript (servidores locais, build tools, extensões).", SafetyLevel.Caution),
        ["python"] = new("Python", "Desenvolvimento", "Script ou serviço Python em execução.", SafetyLevel.Caution),
        ["pythonw"] = new("Python (Background)", "Desenvolvimento", "Script ou widget Python rodando sem janela de terminal.", SafetyLevel.Caution),
    };

    public static ProcessKnowledge Describe(string processName)
    {
        if (Known.TryGetValue(processName, out var info))
        {
            return info;
        }

        string lower = processName.ToLowerInvariant();
        if (lower.StartsWith("powertoys."))
        {
            string module = processName["PowerToys.".Length..];
            return new($"PowerToys {module}", "Utilitário", $"Módulo '{module}' do Microsoft PowerToys rodando em segundo plano.", SafetyLevel.Safe, true);
        }
        if (lower.Contains("nvidia") || lower.StartsWith("nv"))
        {
            return new(processName, "GPU / Vídeo", "Componente auxiliar de driver ou software da NVIDIA.", SafetyLevel.Caution);
        }
        if (lower.Contains("update") || lower.Contains("updater"))
        {
            return new($"{processName} (Atualizador)", "Background", "Verifica atualizações em segundo plano.", SafetyLevel.Safe, true);
        }
        if (lower.Contains("helper") || lower.Contains("crash") || lower.Contains("telemetry"))
        {
            return new($"{processName} (Auxiliar)", "Background", "Processo auxiliar/telemetria em segundo plano.", SafetyLevel.Safe, true);
        }

        return new(
            processName,
            "Aplicativo",
            "Processo em execução no Windows. Passe o mouse ou verifique antes de congelar.",
            SafetyLevel.Caution,
            false
        );
    }

    public static string DescribeStartup(string name, string command)
    {
        string combined = $"{name} {command}".ToLowerInvariant();
        if (combined.Contains("onedrive")) return "Sincronização de arquivos na nuvem do Microsoft OneDrive.";
        if (combined.Contains("edge")) return "Pré-carregamento do Microsoft Edge para abrir mais rápido (consome RAM no boot).";
        if (combined.Contains("steam")) return "Inicia a Steam automaticamente ao ligar o PC.";
        if (combined.Contains("discord")) return "Inicia o Discord automaticamente em segundo plano.";
        if (combined.Contains("spotify")) return "Inicia o Spotify ao ligar o computador.";
        if (combined.Contains("teams")) return "Inicia o Microsoft Teams no boot (alto impacto na RAM).";
        if (combined.Contains("epic")) return "Inicia o Epic Games Launcher no boot.";
        if (combined.Contains("powertoys")) return "Inicia o Microsoft PowerToys automaticamente no boot.";
        if (combined.Contains("update") || combined.Contains("updater")) return "Verificador automático de atualizações em segundo plano.";
        if (combined.Contains("lghub") || combined.Contains("logi")) return "Controlador de periféricos Logitech (mouse/teclado/headset).";
        if (combined.Contains("nvidia") || combined.Contains("amd") || combined.Contains("intel")) return "Utilitário de driver/placa de vídeo.";
        if (combined.Contains("securityhealth")) return "Ícone de segurança do Windows Defender na bandeja.";
        return "Aplicativo configurado para iniciar automaticamente com o Windows.";
    }
}

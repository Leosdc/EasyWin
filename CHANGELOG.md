# Changelog

Todas as mudanças notáveis deste projeto são documentadas neste arquivo seguindo [Keep a Changelog](https://keepachangelog.com/pt-BR/1.1.0/) e [Semantic Versioning](https://semver.org/).

## [0.3.0] - 2026-12-21

### Added
- **Raio-X Expansível (Drill-Down de Processos):** botão **Destrinchar ▾** em grupos com múltiplos processos (como `msedgewebview2.exe`, `svchost.exe`, `chrome.exe`) mostrando a árvore de processo pai (qual aplicativo abriu cada subgrupo) com congelamento/retomada individual.

### Changed
- Medição de memória por processo atualizada para **RAM Privada real** (`PrivateMemorySize64`), eliminando contagem duplicada de DLLs compartilhadas.

## [0.2.1] - 2026-12-21

### Security
- Parametrização estrita via `ProcessStartInfo.ArgumentList` e validação allowlist em `ServicesInspector` (`sc.exe`) e `BloatwareInspector` (`powershell.exe` via variável de ambiente), eliminando qualquer risco de injeção de argumentos.
- Remoção do warning `IL3000` em single-file publish em `ElevationHelper` substituindo `Assembly.Location` por `AppContext.BaseDirectory`.

## [0.2.0] - 2026-12-21

### Added
- Interface nativa Windows 11 em C# / .NET 10 (WPF Fluent Design + Mica + *Settings Cards* + ícones Segoe Fluent).
- **Visão Geral & Auto-Modo Jogo:** telemetria em tempo real, detector de picos/engasgos (*Spike Timeline*) e congelamento automático reversível ao detectar jogos.
- **Raio-X de Processos:** tradutor humano de processos/serviços com congelamento/retomada via `NtSuspendProcess` / `NtResumeProcess`.
- **Serviços do Windows Traduzidos:** inspeção ao vivo via `advapi32.dll` com explicação de impacto e elevação UAC em 1 clique.
- **Apps & Bloatware (UWP / Store):** identificação de bloatware pré-instalado com proteção para a Microsoft Store.
- **Inicialização (Startup) & Ajustes/Limpeza:** 12 otimizações reversíveis com snapshot exato do Registro, limpeza de `%TEMP%` e Guardião Anti-Update (Drift Guard).
- **Histórico & Ctrl+Z Real + Proteção Fail-Safe:** reversão individual por ação e retomada automática ao encerrar o app.
- Ícone oficial Fluent multi-resolução (`EasyWin.ico`) e build portátil único (`EasyWin-Portable.exe`).

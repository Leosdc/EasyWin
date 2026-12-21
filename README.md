<p align="center">
  <img src="src/EasyWin/Assets/EasyWin.png" alt="EasyWin Icon" width="96" />
</p>

<h1 align="center">EasyWin</h1>

<p align="center">
  <strong>Raio-X visual, tradutor humano e controle reversível de performance para Windows 11.</strong><br/>
  100% nativo em C# / .NET 10 (WPF Fluent Design + Mica) • Sem quebrar o Windows • Ctrl+Z real.
</p>

---

## Por que o EasyWin existe?

A maioria das ferramentas de "otimização" e *debloat* do Windows 11 roda scripts cegos que mutilam o registro e quebram recursos importantes (Xbox/GamePass, Bluetooth, Windows Update, busca) semanas depois — sem que você saiba o que mudou.

O **EasyWin** segue o caminho oposto: **transparência total, controle sob demanda e reversibilidade real**, com interface 100% nativa do Windows 11.

### Principais Recursos

- **Visão Geral & Auto-Modo Jogo:** monitora RAM/CPU em tempo real, registra picos/engasgos (*Spike Timeline*) e congela automaticamente apps pesados de fundo quando um jogo abre — devolvendo tudo intacto ao fechar.
- **Raio-X de Processos (Tradutor Humano):** agrupa instâncias repetidas (`msedgewebview2`, `NVIDIA Overlay`, `chrome`, `svchost`, `PowerToys.*`, etc.), explica em linguagem humana o que cada uma faz e permite **congelar/retomar** com 1 clique via API nativa (`NtSuspendProcess` / `NtResumeProcess`).
- **Serviços do Windows (Traduzidos):** mostra os serviços ocultos que mais pesam (`DiagTrack`, `SysMain`, `WSearch`, `MapsBroker`, `WerSvc`, `DoSvc`, `Spooler`, `Fax`, `RemoteRegistry`, etc.) com explicação clara do impacto antes de desativar.
- **Apps & Bloatware (UWP / Store):** separa o que é bloatware pré-instalado (Clipchamp, Bing News/Weather, Solitaire, Feedback Hub, etc.) dos componentes essenciais protegidos (como a Microsoft Store).
- **Inicialização (Startup) Reversível:** pausa e restaura itens de boot com backup salvo no registro.
- **Ajustes & Limpeza + Guardião Anti-Update (Drift Guard):** 12 ajustes reais de privacidade, remoção de anúncios e performance exibindo exatamente a chave do Registro alterada, salvando snapshot do valor original e detectando se o Windows Update religou algo.
- **Proteção Fail-Safe & Ctrl+Z:** processos críticos do sistema são bloqueados; cada ajuste fica no **Histórico & Ctrl+Z** e, ao fechar o EasyWin, todos os processos congelados são retomados automaticamente.

---

## Download Portable (Só baixar e executar)

Baixe o arquivo único **`EasyWin-Portable.exe`** na página de [**Releases**](https://github.com/Leosdc/EasyWin/releases) — não precisa instalar nada nem ter o .NET instalado.

---

## Compilar do Código-Fonte

Requisitos: Windows 11 + [.NET 10 SDK](https://dotnet.microsoft.com/).

```bash
# Executar em desenvolvimento
dotnet run --project src/EasyWin/EasyWin.csproj

# Gerar executável portable único (win-x64)
dotnet publish src/EasyWin/EasyWin.csproj -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o dist
```

## Licença

Distribuído sob a licença **MIT**. Veja [LICENSE](LICENSE).

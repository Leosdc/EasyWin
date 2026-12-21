using EasyWin.Models;

namespace EasyWin.Core;

public sealed class AutoGameWatcher
{
    private static readonly HashSet<string> KnownGames = new(StringComparer.OrdinalIgnoreCase)
    {
        "cs2", "csgo", "valorant", "VALORANT-Win64-Shipping",
        "eldenring", "Cyberpunk2077", "GTA5", "RDR2",
        "Warframe.x64", "BlackDesert64", "FortniteClient-Win64-Shipping",
        "dota2", "League of Legends", "bg3", "bg3_dx11",
        "Starfield", "helldivers2", "javaw", "Minecraft.Windows",
        "RobloxPlayerBeta", "Overwatch", "r5apex", "PUBG", "TslGame",
        "witcher3", "HogwartsLegacy", "Palworld-Win64-Shipping",
        "GenshinImpact", "Wuthering Waves", "PathOfExileSteam", "Diablo IV",
        "EscapeFromTarkov", "RocketLeague", "ForzaHorizon5"
    };

    public bool Enabled { get; set; } = true;
    public string? ActiveGameName { get; private set; }
    private bool _triggeredFocusByGame;

    public string? Evaluate(IReadOnlyList<ProcessItem> processes, ReversibleController controller)
    {
        if (!Enabled) return null;

        var runningGame = processes.FirstOrDefault(p => KnownGames.Contains(p.RawName));

        if (runningGame is not null && ActiveGameName is null)
        {
            ActiveGameName = runningGame.RawName;
            if (!controller.FocusModeActive)
            {
                var (count, _) = controller.ToggleFocusMode(processes);
                if (count > 0)
                {
                    _triggeredFocusByGame = true;
                    return $"Auto-Modo Jogo: '{ActiveGameName}' detectado — {count} processo(s) de fundo congelado(s) automaticamente.";
                }
            }
            return $"Auto-Modo Jogo: '{ActiveGameName}' em execução (monitorando).";
        }

        if (runningGame is null && ActiveGameName is not null)
        {
            string closedGame = ActiveGameName;
            ActiveGameName = null;
            if (_triggeredFocusByGame && controller.FocusModeActive)
            {
                int resumed = controller.ResumeAll();
                _triggeredFocusByGame = false;
                return $"Auto-Modo Jogo: '{closedGame}' encerrado — {resumed} processo(s) restaurado(s) automaticamente.";
            }
            _triggeredFocusByGame = false;
        }

        return null;
    }
}

using EasyWin.Models;
using Microsoft.Win32;

namespace EasyWin.Core;

public sealed class StartupInspector
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string PausedKeyPath = @"Software\EasyWin\PausedStartup";

    public IReadOnlyList<StartupItem> Scan()
    {
        var items = new List<StartupItem>();

        // 1. Itens ativos no usuário atual (HKCU\...\Run) — 100% reversíveis sem precisar elevar
        ReadRegistryKey(Registry.CurrentUser, RunKeyPath, "Registro (Usuário)", isCurrentUser: true, isEnabled: true, items);

        // 2. Itens pausados pelo EasyWin (guardados em HKCU\Software\EasyWin\PausedStartup)
        ReadRegistryKey(Registry.CurrentUser, PausedKeyPath, "Pausado pelo EasyWin", isCurrentUser: true, isEnabled: false, items);

        // 3. Itens globais da máquina (HKLM\...\Run) — somente leitura sem UAC, mas visíveis no Raio-X!
        ReadRegistryKey(Registry.LocalMachine, RunKeyPath, "Registro (Sistema)", isCurrentUser: false, isEnabled: true, items);

        return items
            .OrderByDescending(i => i.IsEnabled)
            .ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public (bool Success, string Message) ToggleStartupItem(StartupItem item)
    {
        if (!item.IsCurrentUser)
        {
            return (false, $"'{item.Name}' está em HKLM (nível de sistema). Execute o EasyWin como Administrador para alterá-lo.");
        }

        try
        {
            if (item.IsEnabled)
            {
                using var runKey = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
                using var pausedKey = Registry.CurrentUser.CreateSubKey(PausedKeyPath, writable: true);
                if (runKey is null || pausedKey is null) return (false, "Não foi possível abrir o registro do usuário.");

                object? val = runKey.GetValue(item.Name);
                if (val is null) return (false, $"Entrada '{item.Name}' não encontrada.");

                pausedKey.SetValue(item.Name, val);
                runKey.DeleteValue(item.Name, throwOnMissingValue: false);
                item.IsEnabled = false;
                return (true, $"Inicialização de '{item.Name}' pausada com backup reversível.");
            }
            else
            {
                using var runKey = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);
                using var pausedKey = Registry.CurrentUser.OpenSubKey(PausedKeyPath, writable: true);
                if (runKey is null || pausedKey is null) return (false, "Não foi possível abrir o backup de inicialização.");

                object? val = pausedKey.GetValue(item.Name);
                if (val is null) return (false, $"Backup de '{item.Name}' não encontrado.");

                runKey.SetValue(item.Name, val);
                pausedKey.DeleteValue(item.Name, throwOnMissingValue: false);
                item.IsEnabled = true;
                return (true, $"Inicialização de '{item.Name}' restaurada ao estado original.");
            }
        }
        catch (Exception ex)
        {
            return (false, $"Erro ao alterar inicialização: {ex.Message}");
        }
    }

    private static void ReadRegistryKey(
        RegistryKey root,
        string subKeyPath,
        string sourceLabel,
        bool isCurrentUser,
        bool isEnabled,
        List<StartupItem> target)
    {
        try
        {
            using var key = root.OpenSubKey(subKeyPath, writable: false);
            if (key is null) return;

            foreach (string valueName in key.GetValueNames())
            {
                if (string.IsNullOrWhiteSpace(valueName)) continue;
                string command = key.GetValue(valueName)?.ToString() ?? string.Empty;
                target.Add(new StartupItem
                {
                    Id = $"{(isCurrentUser ? "HKCU" : "HKLM")}:{valueName}",
                    Name = valueName,
                    Command = command,
                    Source = sourceLabel,
                    RegistrySubKey = subKeyPath,
                    IsCurrentUser = isCurrentUser,
                    IsEnabled = isEnabled,
                    Description = ProcessKnowledgeBase.DescribeStartup(valueName, command)
                });
            }
        }
        catch
        {
            // Ignora chaves inacessíveis sem interromper a varredura
        }
    }
}

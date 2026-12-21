using System.Diagnostics;
using System.Security.Principal;

namespace EasyWin.Core;

public static class ElevationHelper
{
    public static bool IsAdministrator()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }

    public static bool TryRestartAsAdministrator()
    {
        try
        {
            string? exePath = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(exePath)) return false;

            // Se executado via "dotnet EasyWin.dll", eleva o executável EasyWin.exe ao lado da DLL se existir
            string args = string.Empty;
            if (exePath.EndsWith("dotnet.exe", StringComparison.OrdinalIgnoreCase))
            {
                string dllPath = typeof(ElevationHelper).Assembly.Location;
                string siblingExe = System.IO.Path.ChangeExtension(dllPath, ".exe");
                if (System.IO.File.Exists(siblingExe))
                {
                    exePath = siblingExe;
                }
                else
                {
                    args = $"\"{dllPath}\"";
                }
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = args,
                UseShellExecute = true,
                Verb = "runas"
            });
            return true;
        }
        catch
        {
            // Usuário cancelou o prompt UAC
            return false;
        }
    }
}

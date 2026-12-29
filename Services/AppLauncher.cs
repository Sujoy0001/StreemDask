using System.IO;
using System.Diagnostics;
using System.Threading.Tasks;

namespace StreemDask.Services;

public static class AppLauncher
{
    public static async Task OpenAsync(string target, string arguments = "")
    {
        if (string.IsNullOrWhiteSpace(target))
            throw new InvalidOperationException("Set a launch target in Settings first.");

        var resolvedTarget = await Task.Run(() => ResolveKnownApp(target.Trim()));
        var startInfo = new ProcessStartInfo
        {
            FileName = resolvedTarget,
            Arguments = arguments.Trim(),
            UseShellExecute = true
        };

        Process.Start(startInfo);
    }

    public static void Open(string target, string arguments = "")
    {
        if (string.IsNullOrWhiteSpace(target))
            throw new InvalidOperationException("Set a launch target in Settings first.");

        var resolvedTarget = ResolveKnownApp(target.Trim());
        var startInfo = new ProcessStartInfo
        {
            FileName = resolvedTarget,
            Arguments = arguments.Trim(),
            UseShellExecute = true
        };

        Process.Start(startInfo);
    }

    private static string ResolveKnownApp(string target)
    {
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        string[] candidates = target.ToLowerInvariant() switch
        {
            "chrome.exe" =>
            [
                Path.Combine(programFiles, "Google", "Chrome", "Application", "chrome.exe"),
                Path.Combine(programFilesX86, "Google", "Chrome", "Application", "chrome.exe"),
                Path.Combine(localAppData, "Google", "Chrome", "Application", "chrome.exe")
            ],
            "brave.exe" =>
            [
                Path.Combine(programFiles, "BraveSoftware", "Brave-Browser", "Application", "brave.exe"),
                Path.Combine(programFilesX86, "BraveSoftware", "Brave-Browser", "Application", "brave.exe"),
                Path.Combine(localAppData, "BraveSoftware", "Brave-Browser", "Application", "brave.exe")
            ],
            "docker desktop.exe" =>
            [
                Path.Combine(programFiles, "Docker", "Docker", "Docker Desktop.exe"),
                Path.Combine(programFilesX86, "Docker", "Docker", "Docker Desktop.exe")
            ],
            "postman.exe" =>
            [
                Path.Combine(localAppData, "Postman", "Postman.exe"),
                Path.Combine(localAppData, "Programs", "Postman", "Postman.exe"),
                Path.Combine(programFiles, "Postman", "Postman.exe")
            ],
            "mongodbcompass.exe" =>
            [
                Path.Combine(programFiles, "MongoDB Compass", "MongoDBCompass.exe"),
                Path.Combine(localAppData, "Programs", "MongoDB Compass", "MongoDBCompass.exe")
            ],
            "code.exe" =>
            [
                Path.Combine(localAppData, "Programs", "Microsoft VS Code", "Code.exe"),
                Path.Combine(programFiles, "Microsoft VS Code", "Code.exe"),
                Path.Combine(programFilesX86, "Microsoft VS Code", "Code.exe")
            ],
            "obs64.exe" =>
            [
                Path.Combine(programFiles, "obs-studio", "bin", "64bit", "obs64.exe"),
                Path.Combine(programFilesX86, "obs-studio", "bin", "64bit", "obs64.exe")
            ],
            _ => []
        };

        var candidate = candidates.FirstOrDefault(File.Exists);
        if (candidate is not null) return candidate;

        string[] searchRoots = target.ToLowerInvariant() switch
        {
            "pycharm64.exe" or "idea64.exe" =>
            [
                Path.Combine(programFiles, "JetBrains"),
                Path.Combine(localAppData, "JetBrains", "Toolbox", "apps")
            ],
            "pgadmin4.exe" => [Path.Combine(programFiles, "PostgreSQL")],
            _ => []
        };

        foreach (var root in searchRoots)
        {
            var installed = FindInstalledExecutable(root, Path.GetFileName(target));
            if (installed is not null) return installed;
        }

        return target;
    }

    private static string? FindInstalledExecutable(string root, string fileName)
    {
        if (!Directory.Exists(root)) return null;
        try
        {
            return Directory.EnumerateFiles(root, fileName, SearchOption.AllDirectories).FirstOrDefault();
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
        catch (IOException)
        {
            return null;
        }
    }
}

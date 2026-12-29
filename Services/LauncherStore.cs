using System.IO;
using System.Text.Json;
using StreemDask.Models;

namespace StreemDask.Services;

public sealed class LauncherStore
{
    public const int MaximumApps = 30;
    private static readonly (string Name, string Target, string Arguments)[] LegacyStarterSet =
    [
        ("Chrome", "chrome.exe", "https://www.google.com"),
        ("WhatsApp", "whatsapp:", ""),
        ("VS Code", "Code.exe", ""),
        ("Claude", "https://claude.ai/", ""),
        ("Terminal", "wt.exe", ""),
        ("File Manager", "explorer.exe", ""),
        ("Telegram", "tg://", ""),
        ("ChatGPT", "https://chatgpt.com/", ""),
        ("GitHub", "https://github.com/", ""),
        ("YouTube", "https://www.youtube.com/", ""),
        ("Spotify", "spotify:", ""),
        ("Discord", "discord:", ""),
        ("OBS Studio", "obs64.exe", ""),
        ("Screenshot", "ms-screenclip:", ""),
        ("Settings", "action:settings", "")
    ];
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static readonly Dictionary<string, string> DefaultIconDomainByName = new(StringComparer.OrdinalIgnoreCase)
    {
        ["VS Code"] = "code.visualstudio.com",
        ["PyCharm"] = "pycharm.com",
        ["IntelliJ IDEA"] = "intellij.com",
        ["GitHub"] = "github.com",
        ["Terminal"] = "learn.microsoft.com",
        ["Docker"] = "docker.com",
        ["Postman"] = "postman.com",
        ["pgAdmin"] = "pgadmin.org",
        ["MongoDB"] = "mongodb.com",
        ["Chrome"] = "chrome.google.com",
        ["Brave"] = "brave.com",
        ["ChatGPT"] = "chatgpt.com",
        ["Claude"] = "claude.ai",
        ["YouTube"] = "youtube.com",
        ["LeetCode"] = "leetcode.com",
        ["WhatsApp"] = "whatsapp.com",
        ["Telegram"] = "telegram.org",
        ["File Mgr"] = "windows.com",
        ["PowerShell"] = "microsoft.com",
        ["Command Prompt"] = "microsoft.com",
        ["Vercel"] = "vercel.com",
        ["Render"] = "render.com",
        ["YT Music"] = "music.youtube.com"
    };
    private static readonly Dictionary<string, string> LocalPngIconByName = new(StringComparer.OrdinalIgnoreCase)
    {
        ["GitHub"] = "github.png",
        ["WhatsApp"] = "whatsapp.png",
        ["Telegram"] = "telegram.png",
        ["ChatGPT"] = "chatgpt.png"
    };
    private static readonly string[] DefaultLayoutOrder =
    [
        "VS Code", "PyCharm", "IntelliJ IDEA", "GitHub", "Terminal", "PowerShell", "Docker", "Postman",
        "pgAdmin", "MongoDB", "Vercel", "Render", "Chrome", "Brave", "ChatGPT", "Claude",
        "YouTube", "YT Music", "LeetCode", "WhatsApp", "Telegram", "File Mgr"
    ];
    private readonly string _settingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "StreemDask", "launcher.json");

    public List<AppEntry> Load()
    {
        try
        {
            if (File.Exists(_settingsPath))
            {
                var entries = JsonSerializer.Deserialize<List<AppEntry>>(File.ReadAllText(_settingsPath));
                if (entries is not null)
                {
                    if (IsLegacyStarterSet(entries)) return CreateDefaults();
                    var loadedEntries = entries.Take(MaximumApps).ToList();
                    MigrateDefaultNames(loadedEntries);
                    MigrateDefaultPowerShellEntry(loadedEntries);
                    MigrateDefaultIconUrls(loadedEntries);
                    OrderDefaultEntries(loadedEntries);
                    return loadedEntries;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // A broken or unavailable settings file should not prevent the launcher from opening.
        }

        return CreateDefaults();
    }

    public void Save(IEnumerable<AppEntry> entries)
    {
        var directory = Path.GetDirectoryName(_settingsPath)!;
        Directory.CreateDirectory(directory);
        File.WriteAllText(_settingsPath, JsonSerializer.Serialize(entries.Take(MaximumApps), JsonOptions));
    }

    public static List<AppEntry> CreateDefaults() =>
    [
        Entry("VS Code", "Code editor", "code.visualstudio.com", "DESKTOP", "Code.exe"),
        Entry("PyCharm", "JetBrains IDE", "pycharm.com", "DESKTOP", "pycharm64.exe"),
        Entry("IntelliJ IDEA", "JetBrains IDE", "intellij.com", "DESKTOP", "idea64.exe"),
        Entry("GitHub", "Open in Chrome", "github.com", "CHROME", "chrome.exe", "https://github.com/"),
        Entry("Terminal", "Windows Terminal", "learn.microsoft.com", "DESKTOP", "wt.exe", "-p \"Command Prompt\""),
        Entry("PowerShell", "Windows shell", "microsoft.com", "SYSTEM", "powershell.exe"),
        Entry("Docker", "Containers", "docker.com", "DESKTOP", "Docker Desktop.exe"),
        Entry("Postman", "API workspace", "postman.com", "DESKTOP", "Postman.exe"),
        Entry("pgAdmin", "PostgreSQL tools", "pgadmin.org", "DESKTOP", "pgAdmin4.exe"),
        Entry("MongoDB", "Database tools", "mongodb.com", "DESKTOP", "MongoDBCompass.exe"),
        Entry("Vercel", "Open in Chrome", "vercel.com", "CHROME", "chrome.exe", "https://vercel.com/"),
        Entry("Render", "Open in Chrome", "render.com", "CHROME", "chrome.exe", "https://render.com/"),
        Entry("Chrome", "Web browser", "chrome.google.com", "BROWSER", "chrome.exe"),
        Entry("Brave", "Web browser", "brave.com", "BROWSER", "brave.exe"),
        Entry("ChatGPT", "Open in Chrome", "chatgpt.com", "CHROME", "chrome.exe", "https://chatgpt.com/"),
        Entry("Claude", "Open in Chrome", "claude.ai", "CHROME", "chrome.exe", "https://claude.ai/"),
        Entry("YouTube", "Open in Chrome", "youtube.com", "CHROME", "chrome.exe", "https://www.youtube.com/"),
        Entry("YT Music", "Open in Chrome", "music.youtube.com", "CHROME", "chrome.exe", "https://music.youtube.com/"),
        Entry("LeetCode", "Open in Chrome", "leetcode.com", "CHROME", "chrome.exe", "https://leetcode.com/"),
        Entry("WhatsApp", "Desktop messenger", "whatsapp.com", "DESKTOP", "whatsapp:"),
        Entry("Telegram", "Desktop messenger", "telegram.org", "DESKTOP", "tg://"),
        Entry("File Mgr", "Windows files", "windows.com", "SYSTEM", "explorer.exe")
    ];

    private static AppEntry Entry(string name, string subtitle, string domain, string category, string target, string arguments = "") => new()
    {
        Name = name,
        Subtitle = subtitle,
        Icon = LocalPngIconByName.TryGetValue(name, out var iconFile)
            ? $"asset:{iconFile}"
            : $"https://www.google.com/s2/favicons?domain={domain}&sz=128",
        Shortcut = category,
        Target = target,
        Arguments = arguments
    };

    private static bool IsLegacyStarterSet(IReadOnlyList<AppEntry> entries)
    {
        if (entries.Count != LegacyStarterSet.Length) return false;
        for (var index = 0; index < LegacyStarterSet.Length; index++)
        {
            var entry = entries[index];
            var legacy = LegacyStarterSet[index];
            if (!string.Equals(entry.Name, legacy.Name, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(entry.Target, legacy.Target, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(entry.Arguments, legacy.Arguments, StringComparison.Ordinal))
            {
                return false;
            }
        }
        return true;
    }

    private static void MigrateDefaultPowerShellEntry(IEnumerable<AppEntry> entries)
    {
        var entry = entries.FirstOrDefault(app =>
            string.Equals(app.Name, "Command Prompt", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(app.Target, "cmd.exe", StringComparison.OrdinalIgnoreCase));

        if (entry is null) return;
        entry.Name = "PowerShell";
        entry.Target = "powershell.exe";
    }

    private static void MigrateDefaultNames(IEnumerable<AppEntry> entries)
    {
        foreach (var entry in entries)
        {
            var normalizedName = entry.Name switch
            {
                "Visual Studio Code" when entry.Target.Equals("Code.exe", StringComparison.OrdinalIgnoreCase) => "VS Code",
                "Windows Terminal" when entry.Target.Equals("wt.exe", StringComparison.OrdinalIgnoreCase) => "Terminal",
                "Docker Desktop" when entry.Target.Equals("Docker Desktop.exe", StringComparison.OrdinalIgnoreCase) => "Docker",
                "MongoDB Compass" when entry.Target.Equals("MongoDBCompass.exe", StringComparison.OrdinalIgnoreCase) => "MongoDB",
                "Google Chrome" when entry.Target.Equals("chrome.exe", StringComparison.OrdinalIgnoreCase) => "Chrome",
                "YouTube Music" when entry.Target.Equals("chrome.exe", StringComparison.OrdinalIgnoreCase) => "YT Music",
                "File Explorer" when entry.Target.Equals("explorer.exe", StringComparison.OrdinalIgnoreCase) => "File Mgr",
                _ => entry.Name
            };
            entry.Name = normalizedName;
        }
    }

    private static void OrderDefaultEntries(List<AppEntry> entries)
    {
        if (entries.Count != DefaultLayoutOrder.Length) return;
        var orderByName = DefaultLayoutOrder
            .Select((name, index) => (name, index))
            .ToDictionary(item => item.name, item => item.index, StringComparer.OrdinalIgnoreCase);
        if (entries.Any(entry => !orderByName.ContainsKey(entry.Name))) return;
        entries.Sort((left, right) => orderByName[left.Name].CompareTo(orderByName[right.Name]));
    }

    private static void MigrateDefaultIconUrls(IEnumerable<AppEntry> entries)
    {
        foreach (var entry in entries)
        {
            var isKnownDefaultIcon = entry.Icon.Contains("cdn.simpleicons.org", StringComparison.OrdinalIgnoreCase) ||
                                     entry.Icon.Contains("google.com/s2/favicons", StringComparison.OrdinalIgnoreCase);
            if (!isKnownDefaultIcon) continue;

            if (LocalPngIconByName.TryGetValue(entry.Name, out var iconFile))
            {
                entry.Icon = $"asset:{iconFile}";
                continue;
            }

            if (!DefaultIconDomainByName.TryGetValue(entry.Name, out var domain)) continue;

            entry.Icon = $"https://www.google.com/s2/favicons?domain={domain}&sz=128";
        }
    }
}

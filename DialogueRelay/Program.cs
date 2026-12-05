using System.Diagnostics;

const string keySetting = "DEEPSEEK_API_KEY";
const string keyFileSetting = "DEEPSEEK_API_KEY_FILE";
const string liveSetting = "SSEU_LIVE_DIALOGUE";
const string relayPortSetting = "SSEU_SHADOW_RELAY_PORT";
if (args.Length > 1 || (args.Length == 1 && args[0] != "--relay-only"))
{
    Console.Error.WriteLine("Usage: DialogueRelay.exe [--relay-only]");
    return 2;
}

string playerPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "ShadowSEU.exe"));
bool launchPlayer = args.Length == 0 && File.Exists(playerPath);
int listenPort = ShadowRelay.Port;
// Prefer the shared relay when it belongs to this release or a newer compatible one.
using (var check = new HttpClient(new HttpClientHandler { UseProxy = false })
    { Timeout = TimeSpan.FromSeconds(1) })
{
    try
    {
        using var health = await check.GetAsync($"http://127.0.0.1:{ShadowRelay.Port}/health");
        bool sharedIsCurrent = health.StatusCode == System.Net.HttpStatusCode.NoContent &&
            health.Headers.TryGetValues("X-ShadowSEU-Relay", out var versions) && versions.Contains(ShadowRelay.Version) &&
            health.Headers.TryGetValues("X-ShadowSEU-Campus", out var campuses) && campuses.Any(CurrentCampus);
        if (sharedIsCurrent)
        {
            if (launchPlayer)
            {
                using var player = StartPlayer(ShadowRelay.Port);
                if (player is null) return 1;
            }
            Console.WriteLine("正在使用最新版的本机影子大脑服务。");
            return 0;
        }
        if (!launchPlayer)
        {
            Console.Error.WriteLine("固定联机端口已被占用，最新版中继尚未接管。");
            return 1;
        }
        listenPort = 0;
    }
    catch (Exception error) when (error is HttpRequestException or OperationCanceledException)
    { /* No reusable relay: start one below. */ }
}
string? key = Environment.GetEnvironmentVariable(keySetting)?.Trim();
if (string.IsNullOrWhiteSpace(key))
{
    try
    {
        var keyFile = Environment.GetEnvironmentVariable(keyFileSetting)?.Trim();
        if (!string.IsNullOrWhiteSpace(keyFile))
        {
            key = DeepSeekKeyFile.Read(keyFile);
        }
        else
        {
            var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if (!string.IsNullOrEmpty(desktop))
            {
                try
                {
                    key = DeepSeekKeyFile.Read(Path.Combine(desktop, "API key.txt"));
                }
                catch (FileNotFoundException)
                {
                    // A missing default file still allows interactive entry.
                }
            }
        }
    }
    catch (InvalidDataException)
    {
        Console.Error.WriteLine("密钥文档格式有误。请单独一行写入一把 DeepSeek 密钥，或使用 DEEPSEEK_API_KEY=...。");
        return 1;
    }
    catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException
        or NotSupportedException)
    {
        Console.Error.WriteLine("无法读取 DeepSeek 密钥文档。请检查桌面的 API key.txt 或 DEEPSEEK_API_KEY_FILE 配置。");
        return 1;
    }
}
if (string.IsNullOrWhiteSpace(key) && !Console.IsInputRedirected && (launchPlayer || args.Length == 1))
{
    Console.Write("请输入 DeepSeek API Key（输入不会显示），然后按 Enter：");
    var input = new System.Text.StringBuilder();
    for (ConsoleKeyInfo character = Console.ReadKey(intercept: true);
        character.Key != ConsoleKey.Enter; character = Console.ReadKey(intercept: true))
    {
        if (character.Key == ConsoleKey.Backspace && input.Length > 0)
            input.Length--;
        else if (!char.IsControl(character.KeyChar))
            input.Append(character.KeyChar);
    }
    Console.WriteLine();
    key = input.ToString().Trim();
    input.Clear();
}
if (string.IsNullOrWhiteSpace(key))
{
    Console.Error.WriteLine("未配置 DeepSeek 密钥。请将密钥放在桌面的 API key.txt，或设置 DEEPSEEK_API_KEY。");
    return 1;
}

using var http = new HttpClient(new DeepSeekRouteHandler())
{
    Timeout = TimeSpan.FromSeconds(25)
};
await using var app = ShadowRelay.Build(http, key, listenPort);
await app.StartAsync();
var address = new Uri(app.Urls.Single());
Console.WriteLine($"影子大脑转发服务已启动（{address}，DeepSeek 尚未验证）。");
if (!launchPlayer)
{
    await app.WaitForShutdownAsync();
    return 0;
}

try
{
    using var player = StartPlayer(address.Port);
    if (player is null) return 1;
    await PlayerLifetime.WatchAsync(player, listenPort == ShadowRelay.Port, app.Lifetime.ApplicationStopping);
    return 0;
}

catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException)
{
    Console.Error.WriteLine("无法启动 ShadowSEU.exe。");
    return 1;
}
finally
{
    await app.StopAsync();
}

static bool CurrentCampus(string campus) =>
    Version.TryParse(campus.Contains('.') ? campus : campus + ".0", out var found) &&
    found >= Version.Parse(ShadowRelay.CampusVersion);

Process? StartPlayer(int port)
{
    var start = new ProcessStartInfo(playerPath)
    {
        WorkingDirectory = Path.GetDirectoryName(playerPath)!,
        UseShellExecute = false
    };
    start.Environment.Remove(keySetting);
    start.Environment.Remove(keyFileSetting);
    start.Environment[liveSetting] = "1";
    start.Environment[relayPortSetting] = port.ToString(System.Globalization.CultureInfo.InvariantCulture);
    return Process.Start(start);
}


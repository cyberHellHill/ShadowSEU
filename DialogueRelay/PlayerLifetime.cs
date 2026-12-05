using System.ComponentModel;
using System.Diagnostics;

internal static class PlayerLifetime
{
    internal static async Task WatchAsync(Process player, bool shared, CancellationToken stopping)
    {
        try
        {
            await player.WaitForExitAsync(stopping);
            if (!shared) return;
            int idlePolls = 0;
            while (idlePolls < 20)
            {
                await Task.Delay(250, stopping);
                idlePolls = HasPlayers() ? 0 : idlePolls + 1;
            }
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested) { }
    }

    private static bool HasPlayers()
    {
        bool found = false;
        foreach (var player in Process.GetProcessesByName("ShadowSEU"))
        {
            using (player)
            {
                try { found |= !player.HasExited; }
                catch (InvalidOperationException) { }
                catch (Win32Exception) { }
            }
        }
        return found;
    }
}

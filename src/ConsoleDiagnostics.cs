using System;
using System.Collections.Generic;

internal static class ErrorGuard
{
    // Multiple UI events can report the same failure in a single frame. Keep
    // the last error per operation, but don't hide a new cause at that site.
    private static readonly Dictionary<string, string> LastFailure = new(StringComparer.Ordinal);

    internal static void Log(string operation, Exception error)
    {
        string site = string.IsNullOrWhiteSpace(operation) ? "unspecified operation" : operation;
        string reason = error == null ? "Unknown error" : $"{error.GetType().Name}: {error.Message}";
        lock (LastFailure)
        {
            if (LastFailure.TryGetValue(site, out var last) && last == reason)
                return;
            if (LastFailure.Count >= 128)
                LastFailure.Clear();
            LastFailure[site] = reason;
        }

        UnityEngine.Debug.LogWarning($"[ONI Console+] {site}: {error?.ToString() ?? reason}");
    }
}

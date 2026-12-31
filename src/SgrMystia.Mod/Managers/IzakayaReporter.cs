using System;
using SgrMystia.Services;
using SgrMystia.UI;
using SgrYuki;

namespace SgrMystia;

public static class IzakayaReporter
{
    private static readonly IzakayaService izakayaService = new(Plugin.ModVersion);

    public static void OnEnterMainScene()
    {
        if (!ConfigManager.Debug.Value && Uri.TryCreate(ConfigManager.MetricsEndpoint.Value, UriKind.Absolute, out var endpoint)
            && endpoint.Scheme == Uri.UriSchemeHttps)
        {
            CommandScheduler.RunInBackGround(async () =>
            {
                try
                {
                    using var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(10) };
                    var url = new UriBuilder(endpoint)
                    {
                        Query = "idsite=13&rec=1&ca=1&e_c=Client&e_a=Run-Sgr&e_n=" + Uri.EscapeDataString(Plugin.ModVersion)
                            + "&_id=" + Guid.NewGuid().ToString("N")[..16]
                    };
                    using var response = await http.GetAsync(url.Uri).ConfigureAwait(false);
                    response.EnsureSuccessStatusCode();
                }
                catch (Exception e) { Log.Warning($"Metrics request failed: {e.GetType().Name}"); }
            });
        }
        CommandScheduler.RunInBackGround(async () =>
        {
            var current = Plugin.ModVersion;
            string latest;
            try
            {
                latest = await izakayaService.GetLatestVersionAsync().ConfigureAwait(false);
            }
            catch (Exception error)
            {
                Log.Warning($"Version request failed: {error.Message}");
                latest = null;
            }

            var message = !SemanticVersioning.Version.TryParse(latest, out var published)
                || !SemanticVersioning.Version.TryParse(current, out var local)
                ? TextId.ModVersionUnavailable.Get(current)
                : published > local ? TextId.ModVersionOutdated.Get(current, latest) : TextId.ModVersionLatest.Get(current);
            InGameConsole.ShowPassiveFromAnyThread(message);
        });
    }
}

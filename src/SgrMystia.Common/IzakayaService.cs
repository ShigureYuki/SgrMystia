using System.Text.Json;

namespace SgrMystia.Services;

public sealed class IzakayaService
{
    private readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(10) };

    public IzakayaService(string modVersion)
    {
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"SgrMystia/{modVersion} (+https://github.com/ShigureYuki/SgrMystia)");
    }

    public async Task<string?> GetLatestVersionAsync(CancellationToken cancellationToken = default)
    {
        using var response = await http.GetAsync("https://api.github.com/repos/ShigureYuki/SgrMystia/releases/latest",
            HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var release = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
        return release.RootElement.GetProperty("tag_name").GetString()?.TrimStart('v', 'V');
    }
}

using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;

namespace HomeBar.Services;

internal sealed record UpdateInfo(Version Version, string PageUrl);

internal static class UpdateService
{
    private const string LatestReleaseApi =
        "https://api.github.com/repos/crowsley/homebar/releases/latest";

    public static async Task<UpdateInfo?> CheckAsync(CancellationToken cancellationToken = default)
    {
        using var client = new HttpClient();
        client.DefaultRequestHeaders.UserAgent.Add(
            new ProductInfoHeaderValue("HomeBar", AppVersion.Current.ToString()));
        using var response = await client.GetAsync(LatestReleaseApi, cancellationToken);
        if (!response.IsSuccessStatusCode) return null;
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var root = document.RootElement;
        var tag = root.GetProperty("tag_name").GetString()?.TrimStart('v');
        var page = root.GetProperty("html_url").GetString();
        return Version.TryParse(tag, out var version) && !string.IsNullOrWhiteSpace(page)
            ? new UpdateInfo(version, page)
            : null;
    }
}

internal static class AppVersion
{
    public static Version Current =>
        typeof(AppVersion).Assembly.GetName().Version ?? new Version(0, 0);
}

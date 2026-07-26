using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;

namespace HomeBar.Services;

internal sealed record UpdateInfo(
    Version Version,
    string PageUrl,
    string? InstallerUrl,
    string? InstallerDigest);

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
        string? installerUrl = null;
        string? installerDigest = null;
        if (Version.TryParse(tag, out var parsedVersion) &&
            root.TryGetProperty("assets", out var assets))
        {
            var expectedName = $"HomeBar-Setup-{parsedVersion}.exe";
            foreach (var asset in assets.EnumerateArray())
            {
                if (!string.Equals(asset.GetProperty("name").GetString(), expectedName,
                        StringComparison.OrdinalIgnoreCase)) continue;
                installerUrl = asset.GetProperty("browser_download_url").GetString();
                if (asset.TryGetProperty("digest", out var digest))
                    installerDigest = digest.GetString();
                break;
            }
        }
        return Version.TryParse(tag, out var version) && !string.IsNullOrWhiteSpace(page)
            ? new UpdateInfo(version, page, installerUrl, installerDigest)
            : null;
    }

    public static async Task<string> DownloadInstallerAsync(
        UpdateInfo update,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(update.InstallerUrl))
            throw new InvalidOperationException("This release does not include a Home Bar installer.");

        var uri = new Uri(update.InstallerUrl);
        if (!uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
            !uri.Host.EndsWith("github.com", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The update installer is not hosted securely by GitHub.");

        var updateFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "HomeBar",
            "Updates",
            update.Version.ToString());
        Directory.CreateDirectory(updateFolder);
        var destination = Path.Combine(updateFolder, $"HomeBar-Setup-{update.Version}.exe");
        var partial = $"{destination}.download";

        using var client = new HttpClient();
        client.DefaultRequestHeaders.UserAgent.Add(
            new ProductInfoHeaderValue("HomeBar", AppVersion.Current.ToString()));
        using var response = await client.GetAsync(
            uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using (var source = await response.Content.ReadAsStreamAsync(cancellationToken))
        await using (var target = new FileStream(
                         partial, FileMode.Create, FileAccess.Write, FileShare.None))
            await source.CopyToAsync(target, cancellationToken);

        VerifyDigestIfAvailable(partial, update.InstallerDigest);
        File.Move(partial, destination, true);
        return destination;
    }

    private static void VerifyDigestIfAvailable(string path, string? digest)
    {
        if (string.IsNullOrWhiteSpace(digest) ||
            !digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
            return;

        using var stream = File.OpenRead(path);
        var actual = Convert.ToHexString(SHA256.HashData(stream));
        var expected = digest["sha256:".Length..];
        if (!actual.Equals(expected, StringComparison.OrdinalIgnoreCase))
        {
            File.Delete(path);
            throw new InvalidDataException("The downloaded update failed its security check.");
        }
    }
}

internal static class AppVersion
{
    public static Version Current =>
        typeof(AppVersion).Assembly.GetName().Version ?? new Version(0, 0);
}

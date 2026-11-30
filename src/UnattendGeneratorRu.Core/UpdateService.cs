using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace UnattendGeneratorRu.Core;

public sealed record UpdateInfo(Version Version, string Tag, string Notes, string DownloadUrl, string PageUrl);

public enum UpdateStatus
{
    UpToDate,
    Available,
    NoReleases,
    Failed
}

public sealed record UpdateCheckResult(UpdateStatus Status, string Message, UpdateInfo? Update = null);

public sealed record UpstreamCheckResult(bool IsNewer, string Message, string? Sha, DateTimeOffset? Date, string? Url);

/// <summary>
/// Обновления приложения берутся из GitHub Releases репозитория Dastriz/unattend-generator-ru,
/// а изменения upstream-библиотеки отслеживаются по коммитам cschneegans/unattend-generator.
/// </summary>
public sealed class UpdateService
{
    public const string Repository = "Dastriz/unattend-generator-ru";
    public const string UpstreamRepository = "cschneegans/unattend-generator";
    public const string BundledUpstreamCommit = "c112aa81e5d35fe06b5c57f7fa09aeb112a9d456";

    private static readonly HttpClient Http = CreateHttpClient();

    public Version CurrentVersion =>
        Assembly.GetEntryAssembly()?.GetName().Version
        ?? typeof(UpdateService).Assembly.GetName().Version
        ?? new Version(1, 0, 0);

    public string CurrentVersionText => CurrentVersion.ToString(3);

    private static HttpClient CreateHttpClient()
    {
        HttpClient client = new()
        {
            Timeout = TimeSpan.FromSeconds(30)
        };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("UnattendGeneratorRu", "1.0"));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }

    public async Task<UpdateCheckResult> CheckAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using HttpResponseMessage response = await Http.GetAsync(
                $"https://api.github.com/repos/{Repository}/releases/latest", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new UpdateCheckResult(
                    UpdateStatus.NoReleases,
                    "Релизы ещё не опубликованы. Проверка обновлений заработает после первого релиза в GitHub.");
            }

            response.EnsureSuccessStatusCode();
            using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            JsonElement root = json.RootElement;

            string tag = root.GetProperty("tag_name").GetString() ?? "";
            string notes = root.TryGetProperty("body", out JsonElement body) ? body.GetString() ?? "" : "";
            string page = root.TryGetProperty("html_url", out JsonElement html) ? html.GetString() ?? "" : "";

            string? downloadUrl = null;
            if (root.TryGetProperty("assets", out JsonElement assets))
            {
                foreach (JsonElement asset in assets.EnumerateArray())
                {
                    string name = asset.GetProperty("name").GetString() ?? "";
                    if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        downloadUrl = asset.GetProperty("browser_download_url").GetString();
                        break;
                    }
                }
            }

            if (!TryParseVersion(tag, out Version? version) || version == null)
            {
                return new UpdateCheckResult(UpdateStatus.Failed, $"Не удалось разобрать версию релиза '{tag}'.");
            }

            if (downloadUrl == null)
            {
                return new UpdateCheckResult(
                    UpdateStatus.Failed,
                    $"В релизе {tag} нет файла .exe для обновления. Скачайте его вручную со страницы релиза.");
            }

            if (version > CurrentVersion)
            {
                return new UpdateCheckResult(
                    UpdateStatus.Available,
                    $"Доступна версия {version.ToString(3)} (у вас {CurrentVersionText}).",
                    new UpdateInfo(version, tag, notes, downloadUrl, page));
            }

            return new UpdateCheckResult(UpdateStatus.UpToDate, $"Установлена последняя версия {CurrentVersionText}.");
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException or KeyNotFoundException)
        {
            return new UpdateCheckResult(UpdateStatus.Failed, $"Не удалось проверить обновления: {e.Message}");
        }
    }

    public async Task<UpstreamCheckResult> CheckUpstreamAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using HttpResponseMessage response = await Http.GetAsync(
                $"https://api.github.com/repos/{UpstreamRepository}/commits/master", cancellationToken);
            response.EnsureSuccessStatusCode();

            using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            JsonElement root = json.RootElement;
            string sha = root.GetProperty("sha").GetString() ?? "";
            string url = root.TryGetProperty("html_url", out JsonElement html) ? html.GetString() ?? "" : "";

            DateTimeOffset? date = null;
            if (root.TryGetProperty("commit", out JsonElement commit)
                && commit.TryGetProperty("author", out JsonElement author)
                && author.TryGetProperty("date", out JsonElement dateElement)
                && dateElement.TryGetDateTimeOffset(out DateTimeOffset parsed))
            {
                date = parsed;
            }

            bool newer = !string.IsNullOrEmpty(sha)
                && !sha.StartsWith(BundledUpstreamCommit, StringComparison.OrdinalIgnoreCase);

            string message = newer
                ? $"В библиотеке Schneegans появились новые изменения ({sha[..Math.Min(7, sha.Length)]}). Их можно перенести в следующей версии приложения."
                : "Встроенная библиотека соответствует последнему коммиту upstream.";

            return new UpstreamCheckResult(newer, message, sha, date, url);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException or KeyNotFoundException)
        {
            return new UpstreamCheckResult(false, $"Не удалось проверить upstream: {e.Message}", null, null, null);
        }
    }

    /// <summary>Скачивает новый exe во временную папку и запускает замену текущего файла после выхода приложения.</summary>
    public async Task<string> DownloadAsync(UpdateInfo update, IProgress<double>? progress = null, CancellationToken cancellationToken = default)
    {
        string target = Environment.ProcessPath
            ?? throw new InvalidOperationException("Не удалось определить путь к исполняемому файлу приложения.");
        if (Path.GetFileName(target).Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Обновление доступно только для опубликованного .exe, а не для запуска через dotnet run.");
        }

        string source = Path.Combine(Path.GetTempPath(), $"UnattendGeneratorRu-{update.Version.ToString(3)}.exe");

        using (HttpResponseMessage response = await Http.GetAsync(update.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
        {
            response.EnsureSuccessStatusCode();
            long? total = response.Content.Headers.ContentLength;

            await using Stream input = await response.Content.ReadAsStreamAsync(cancellationToken);
            await using FileStream output = new(source, FileMode.Create, FileAccess.Write, FileShare.None);

            byte[] buffer = new byte[81920];
            long written = 0;
            int read;
            while ((read = await input.ReadAsync(buffer, cancellationToken)) > 0)
            {
                await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                written += read;
                if (total is > 0)
                {
                    progress?.Report((double)written / total.Value);
                }
            }
        }

        WriteUpdaterScript(target, source);
        return source;
    }

    private static void WriteUpdaterScript(string target, string source)
    {
        string script = Path.Combine(Path.GetTempPath(), $"UnattendGeneratorRu-update-{Guid.NewGuid():N}.cmd");
        string content = $"""
            @echo off
            setlocal
            set "target=%~1"
            set "source=%~2"
            set /a tries=0
            :retry
            set /a tries+=1
            move /y "%source%" "%target%" >nul 2>&1
            if not errorlevel 1 goto done
            if %tries% geq 30 goto fail
            timeout /t 1 /nobreak >nul
            goto retry
            :done
            start "" "%target%"
            del "%~f0"
            exit /b 0
            :fail
            exit /b 1

            """;
        File.WriteAllText(script, content, Encoding.ASCII);

        ProcessStartInfo startInfo = new("cmd.exe")
        {
            UseShellExecute = false,
            CreateNoWindow = true
        };
        startInfo.ArgumentList.Add("/c");
        startInfo.ArgumentList.Add(script);
        startInfo.ArgumentList.Add(target);
        startInfo.ArgumentList.Add(source);
        Process.Start(startInfo);
    }

    private static bool TryParseVersion(string tag, out Version? version)
    {
        string value = tag.TrimStart('v', 'V');
        if (Version.TryParse(value, out version))
        {
            if (version.Revision < 0)
            {
                version = new Version(version.Major, version.Minor, Math.Max(version.Build, 0));
            }
            return true;
        }
        version = null;
        return false;
    }
}

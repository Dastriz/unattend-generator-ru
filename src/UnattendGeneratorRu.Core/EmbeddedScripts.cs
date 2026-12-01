using System.Reflection;
using System.Text;

namespace UnattendGeneratorRu.Core;

/// <summary>
/// Встроенные в exe ресурсы: фотографии для авторского пресета и URL его настроек.
/// В XML попадают только байты картинок, отдельные файлы рядом не нужны.
/// </summary>
public static class EmbeddedScripts
{
    public const string WallpaperToken = "{{UGRU:WALLPAPER}}";
    public const string LockScreenToken = "{{UGRU:LOCKSCREEN}}";

    private static readonly Lazy<string> AuthorUrlValue = new(() => ReadText("author-url.txt").Trim());
    private static readonly Lazy<string> WallpaperValue = new(() => BuildImageScript("wallpaper.png"));
    private static readonly Lazy<string> LockScreenValue = new(() => BuildImageScript("lockscreen.png"));

    public static string AuthorUrl => AuthorUrlValue.Value;

    public static string WallpaperScript => WallpaperValue.Value;

    public static string LockScreenScript => LockScreenValue.Value;

    /// <summary>Подставляет в скрипт встроенную фотографию вместо короткого маркера.</summary>
    public static string Expand(string script)
    {
        if (string.IsNullOrEmpty(script))
        {
            return script;
        }

        if (script.Contains(WallpaperToken, StringComparison.Ordinal))
        {
            script = script.Replace(WallpaperToken, WallpaperScript, StringComparison.Ordinal);
        }
        if (script.Contains(LockScreenToken, StringComparison.Ordinal))
        {
            script = script.Replace(LockScreenToken, LockScreenScript, StringComparison.Ordinal);
        }
        return script;
    }

    private static string BuildImageScript(string resourceName)
    {
        string base64 = Convert.ToBase64String(ReadBytes(resourceName));
        return $"Write-Output -NoEnumerate ([Convert]::FromBase64String('{base64}'))";
    }

    private static byte[] ReadBytes(string name)
    {
        using Stream? stream = Assembly.GetExecutingAssembly()
            .GetManifestResourceStream($"UnattendGeneratorRu.Core.Assets.{name}");
        if (stream == null)
        {
            throw new InvalidOperationException($"Встроенный ресурс «{name}» не найден.");
        }

        using MemoryStream buffer = new();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }

    private static string ReadText(string name) => Encoding.UTF8.GetString(ReadBytes(name));
}

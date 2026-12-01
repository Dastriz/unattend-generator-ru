using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;

namespace UnattendGeneratorRu.App;

/// <summary>
/// Переключает светлую и тёмную палитру. Кисти подключаются через DynamicResource,
/// поэтому замена ресурса сразу обновляет все элементы.
/// </summary>
public static class ThemeManager
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "UnattendGeneratorRu",
        "ui.json");

    public static bool IsDark { get; private set; }

    public static bool LoadPreference()
    {
        try
        {
            if (!File.Exists(SettingsPath))
            {
                return false;
            }
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(SettingsPath));
            return document.RootElement.TryGetProperty("dark", out JsonElement dark)
                && dark.ValueKind == JsonValueKind.True;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static void Apply(bool dark)
    {
        IsDark = dark;

        Set("BgBrush", dark ? "#121826" : "#F3F5F9");
        Set("CardBrush", dark ? "#1A2233" : "#FFFFFF");
        Set("FieldBrush", dark ? "#202A3E" : "#FFFFFF");
        Set("SubtleBrush", dark ? "#232D42" : "#F8FAFD");
        Set("ButtonBrush", dark ? "#273349" : "#E9EDF5");
        Set("LineBrush", dark ? "#2C3852" : "#E3E8F1");
        Set("TextBrush", dark ? "#E8EDF7" : "#1B2333");
        Set("MutedBrush", dark ? "#9AA7BD" : "#6B7488");
        Set("AccentBrush", dark ? "#4F8CFF" : "#2563EB");
        Set("AccentSoftBrush", dark ? "#1E3358" : "#E8EFFD");
        Set("SidebarBrush", dark ? "#0E1626" : "#16203A");
        Set("InfoSoftBrush", dark ? "#16263F" : "#EFF6FF");
        Set("WarningBrush", dark ? "#F0B35B" : "#B45309");
        Set("WarningSoftBrush", dark ? "#332A1B" : "#FFF7ED");
        Set("DangerBrush", dark ? "#F87171" : "#B91C1C");
        Set("DangerSoftBrush", dark ? "#3A1E22" : "#FEF2F2");

        SavePreference(dark);
    }

    private static void Set(string key, string color)
    {
        if (Application.Current.Resources[key] is not SolidColorBrush brush)
        {
            return;
        }

        Color parsed = (Color)ColorConverter.ConvertFromString(color)!;
        if (brush.IsFrozen)
        {
            Application.Current.Resources[key] = new SolidColorBrush(parsed);
        }
        else
        {
            brush.Color = parsed;
        }
    }

    private static void SavePreference(bool dark)
    {
        try
        {
            string? directory = Path.GetDirectoryName(SettingsPath);
            if (directory != null)
            {
                Directory.CreateDirectory(directory);
            }
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(new { dark }));
        }
        catch (Exception)
        {
            // Настройка темы не критична: молча работаем без сохранения.
        }
    }
}

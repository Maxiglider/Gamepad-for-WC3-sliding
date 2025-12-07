// Language: csharp
using System;
using System.IO;
using System.Text.Json;

public class LocalSettings
{
    public int CircleDistance { get; set; } = 300;
    public double RightStickSensitivity { get; set; } = 30.0;
    public int CircleCenterX { get; set; } = 0;
    public int CircleCenterY { get; set; } = 0;

    public string HeroStopKey { get; set; } = "S";

    static readonly string SettingsFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "War3Gamepad", "settings.json");

    static DateTime lastSettingsSave = DateTime.MinValue;
    static readonly TimeSpan SettingsSaveInterval = TimeSpan.FromSeconds(1);

    // Charge les settings sans throw ; utilise les valeurs de fallback si besoin.
    public static LocalSettings Load(int fallbackDistance, double fallbackSensitivity, int fallbackCenterX, int fallbackCenterY)
    {
        try
        {
            if (!File.Exists(SettingsFile))
                return new LocalSettings
                {
                    CircleDistance = fallbackDistance,
                    RightStickSensitivity = fallbackSensitivity,
                    CircleCenterX = fallbackCenterX,
                    CircleCenterY = fallbackCenterY
                };

            var json = File.ReadAllText(SettingsFile);
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var s = JsonSerializer.Deserialize<LocalSettings>(json, opts);

            if (s == null)
                return new LocalSettings
                {
                    CircleDistance = fallbackDistance,
                    RightStickSensitivity = fallbackSensitivity,
                    CircleCenterX = fallbackCenterX,
                    CircleCenterY = fallbackCenterY
                };

            // Valeurs de secours si invalides
            if (s.CircleDistance <= 0) s.CircleDistance = fallbackDistance;
            if (s.RightStickSensitivity <= 0) s.RightStickSensitivity = fallbackSensitivity;

            return s;
        }
        catch
        {
            // Retour silencieux sur défauts
            return new LocalSettings
            {
                CircleDistance = fallbackDistance,
                RightStickSensitivity = fallbackSensitivity,
                CircleCenterX = fallbackCenterX,
                CircleCenterY = fallbackCenterY
            };
        }
    }

    // Sauvegarde immédiate
    public void Save()
    {
        try
        {
            var dir = Path.GetDirectoryName(SettingsFile);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(SettingsFile, json);
            lastSettingsSave = DateTime.Now;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"{DateTime.Now:HH:mm:ss.fff} Warning: impossible d'écrire les settings: {ex.Message}");
        }
    }

    // Sauvegarde throttlée (évite écritures trop fréquentes)
    public void SaveThrottled()
    {
        if ((DateTime.Now - lastSettingsSave) > SettingsSaveInterval)
            Save();
    }
}

// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.IO;
using System.Text.Json;
using Serilog.Core;
using Serilog.Events;

namespace FundamentalScreener.Presentation.Services;

public sealed class LoggingLevelService
{
    private static readonly string SettingsDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FundamentalScreener");

    private static readonly string SettingsPath = Path.Combine(SettingsDir, "logging_settings.json");

    public string LogDirectory { get; } = Path.Combine(SettingsDir, "logs");

    public LoggingLevelSwitch LevelSwitch { get; } = new(LogEventLevel.Information);

    public IReadOnlyList<string> AvailableLevels { get; } =
    [
        "Verbose",
        "Debug",
        "Information",
        "Warning",
        "Error"
    ];

    public string CurrentLevel => LevelSwitch.MinimumLevel.ToString();

    public LoggingLevelService()
    {
        LoadSavedLevel();
    }

    public void SetLevel(string levelName)
    {
        if (!Enum.TryParse<LogEventLevel>(levelName, ignoreCase: true, out var parsed))
            return;

        LevelSwitch.MinimumLevel = parsed;
        SaveLevel(parsed.ToString());
    }

    private void LoadSavedLevel()
    {
        try
        {
            if (!File.Exists(SettingsPath))
                return;

            var json = File.ReadAllText(SettingsPath);
            var dto = JsonSerializer.Deserialize<LoggingSettingsDto>(json);
            if (dto is not null && Enum.TryParse<LogEventLevel>(dto.Level, ignoreCase: true, out var parsed))
            {
                LevelSwitch.MinimumLevel = parsed;
            }
        }
        catch
        {
            // Fallback to default Information level if settings file is unreadable.
        }
    }

    private static void SaveLevel(string level)
    {
        try
        {
            Directory.CreateDirectory(SettingsDir);
            var json = JsonSerializer.Serialize(new LoggingSettingsDto(level));
            File.WriteAllText(SettingsPath, json);
        }
        catch
        {
            // Ignore write errors for non-critical preference.
        }
    }

    private sealed record LoggingSettingsDto(string Level);
}

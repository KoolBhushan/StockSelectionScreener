// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FundamentalScreener.Presentation.Services;
using Microsoft.Extensions.Logging;

namespace FundamentalScreener.Presentation.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly LoggingLevelService _loggingLevelService;
    private readonly ILogger<SettingsViewModel> _logger;

    public ScreenerViewModel Screener { get; }

    public IReadOnlyList<string> LogLevels => _loggingLevelService.AvailableLevels;

    public string LogDirectory => _loggingLevelService.LogDirectory;

    [ObservableProperty]
    private string selectedLogLevel;

    public SettingsViewModel(
        ScreenerViewModel screener,
        LoggingLevelService loggingLevelService,
        ILogger<SettingsViewModel> logger)
    {
        Screener = screener;
        _loggingLevelService = loggingLevelService;
        _logger = logger;
        selectedLogLevel = loggingLevelService.CurrentLevel;
    }

    partial void OnSelectedLogLevelChanged(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return;

        _loggingLevelService.SetLevel(value);
        _logger.LogInformation("Serilog minimum log level changed to {Level}", value);
        _logger.LogDebug("Debug logging is active. Logs directory: {LogDirectory}", LogDirectory);
    }

    [RelayCommand]
    private void OpenLogsFolder()
    {
        Directory.CreateDirectory(LogDirectory);
        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = LogDirectory,
            UseShellExecute = true
        });
    }
}

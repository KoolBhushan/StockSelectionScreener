// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.IO;
using System.Text.Json;
using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Domain.Enums;

namespace FundamentalScreener.Presentation.Services;

public sealed record TechnicalPreferences
{
    public string PortfolioCapitalText { get; init; } = "1000000";
    public string RiskPercentText { get; init; } = "1.0";
    public TechnicalStrategyType SelectedStrategy { get; init; } = TechnicalStrategyType.SwingEmaPullback;
    public string SelectedWatchlistName { get; init; } = WatchlistDefaults.DefaultWatchlistName;
    public int VisibleBars { get; init; } = 126;
    public bool ShowEma20 { get; init; } = true;
    public bool ShowSma50 { get; init; } = true;
    public bool ShowSma200 { get; init; } = true;
    public bool ShowBollinger { get; init; }
    public bool ShowFibonacci { get; init; }
    public bool ShowLevels { get; init; } = true;
    public bool Show52WHighLow { get; init; }
    public int LowerPanelIndex { get; init; }
}

/// <summary>
/// Persists user preferences for the Technical Analysis view (portfolio capital, risk %,
/// selected strategy/watchlist, and chart indicator/range toggles) across app restarts.
/// </summary>
public sealed class TechnicalPreferencesService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly object _gate = new();
    private readonly string _filePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FundamentalScreener",
        "ta_preferences.json");

    public TechnicalPreferences Current { get; private set; }

    public TechnicalPreferencesService()
    {
        Current = LoadFromDisk();
    }

    public void UpdateViewModelState(
        string portfolioCapitalText,
        string riskPercentText,
        TechnicalStrategyType selectedStrategy,
        string selectedWatchlistName)
    {
        lock (_gate)
        {
            Current = Current with
            {
                PortfolioCapitalText = string.IsNullOrWhiteSpace(portfolioCapitalText) ? Current.PortfolioCapitalText : portfolioCapitalText,
                RiskPercentText = string.IsNullOrWhiteSpace(riskPercentText) ? Current.RiskPercentText : riskPercentText,
                SelectedStrategy = selectedStrategy,
                SelectedWatchlistName = WatchlistDefaults.Normalize(selectedWatchlistName)
            };
            SaveToDisk(Current);
        }
    }

    public void UpdateChartState(
        int visibleBars,
        bool showEma20,
        bool showSma50,
        bool showSma200,
        bool showBollinger,
        bool showFibonacci,
        bool showLevels,
        bool show52WHighLow,
        int lowerPanelIndex)
    {
        lock (_gate)
        {
            Current = Current with
            {
                VisibleBars = visibleBars,
                ShowEma20 = showEma20,
                ShowSma50 = showSma50,
                ShowSma200 = showSma200,
                ShowBollinger = showBollinger,
                ShowFibonacci = showFibonacci,
                ShowLevels = showLevels,
                Show52WHighLow = show52WHighLow,
                LowerPanelIndex = lowerPanelIndex
            };
            SaveToDisk(Current);
        }
    }

    private TechnicalPreferences LoadFromDisk()
    {
        try
        {
            if (!File.Exists(_filePath))
                return new TechnicalPreferences();

            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<TechnicalPreferences>(json, JsonOptions) ?? new TechnicalPreferences();
        }
        catch
        {
            return new TechnicalPreferences();
        }
    }

    private void SaveToDisk(TechnicalPreferences prefs)
    {
        try
        {
            var dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrWhiteSpace(dir))
                Directory.CreateDirectory(dir);

            var json = JsonSerializer.Serialize(prefs, JsonOptions);
            File.WriteAllText(_filePath, json);
        }
        catch
        {
            // Non-critical UI preference persistence should never crash the app
        }
    }
}

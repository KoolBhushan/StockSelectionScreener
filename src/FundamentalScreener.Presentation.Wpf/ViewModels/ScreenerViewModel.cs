// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FundamentalScreener.Application.Features.Guides;
using FundamentalScreener.Application.Features.Screening;
using FundamentalScreener.Application.Features.Watchlist;
using FundamentalScreener.Domain.Entities;
using FundamentalScreener.Presentation.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FundamentalScreener.Presentation.ViewModels;

public partial class ScreenerViewModel : ObservableObject
{
    private readonly GetStrategiesHandler _getStrategiesHandler;
    private readonly SaveCustomStrategyHandler _saveCustomStrategyHandler;
    private readonly DeleteCustomStrategyHandler _deleteCustomStrategyHandler;
    private readonly RunScreenHandler _runScreenHandler;
    private readonly ExportReportHandler _exportReportHandler;
    private readonly GetAcronymDefinitionsHandler _getAcronymDefinitionsHandler;
    private readonly SaveToWatchlistHandler _saveToWatchlistHandler;
    private readonly IFileSaveDialogService _fileSaveDialogService;
    private readonly StockDetailViewModel _detailViewModel;
    private readonly ILogger<ScreenerViewModel> _logger;

    private IReadOnlyList<StockResultDto> _allResults = [];
    private bool _tooltipsLoaded;

    [ObservableProperty]
    private ObservableCollection<ScreeningStrategy> strategies = [];

    [ObservableProperty]
    private ScreeningStrategy? selectedStrategy;

    [ObservableProperty]
    private string queryText = string.Empty;

    [ObservableProperty]
    private string username = string.Empty;

    [ObservableProperty]
    private string password = string.Empty;

    [ObservableProperty]
    private bool enrichTopStocks = true;

    [ObservableProperty]
    private int topNToEnrich = 15;

    [ObservableProperty]
    private int maxStocks = 50;

    [ObservableProperty]
    private string searchFilter = string.Empty;

    [ObservableProperty]
    private ObservableCollection<StockResultDto> filteredResults = [];

    [ObservableProperty]
    private StockResultDto? selectedStock;

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private string statusMessage = "Select a strategy or enter a custom Screener.in query to begin.";

    [ObservableProperty]
    private string? errorMessage;

    [ObservableProperty]
    private string? successMessage;

    [ObservableProperty]
    private string scoreTooltip = "Composite Fundamental Score (0-100) across Growth, Profitability, Valuation, Balance Sheet, Cash Flow, and Governance.";

    [ObservableProperty]
    private string gradeTooltip = "Letter Grade (A+ to D) derived from the Composite Score.";

    [ObservableProperty]
    private string cmpTooltip = "Current Market Price";

    [ObservableProperty]
    private string marketCapTooltip = "Market Capitalization";

    [ObservableProperty]
    private string peTooltip = "Price-to-Earnings Ratio";

    [ObservableProperty]
    private string roceTooltip = "Return on Capital Employed";

    [ObservableProperty]
    private string salesGrowthTooltip = "5-Year Sales CAGR";

    [ObservableProperty]
    private string profitGrowthTooltip = "5-Year Profit (PAT) CAGR";

    [ObservableProperty]
    private string debtTooltip = "Total Debt (in â‚¹ Cr)";

    [ObservableProperty]
    private string cfoPatTooltip = "5-Year CFO / PAT Ratio";

    [ObservableProperty]
    private string promoterTooltip = "Promoter Holding Percentage";

    [ObservableProperty]
    private string qtrPatTooltip = "Latest Quarter Profit After Tax (PAT)";

    [ObservableProperty]
    private bool isAddingCustomPreset;

    [ObservableProperty]
    private string customPresetName = string.Empty;

    [ObservableProperty]
    private string customPresetDescription = string.Empty;

    public bool CanDeleteSelectedPreset => SelectedStrategy?.IsCustom == true;

    public ScreenerViewModel(
        GetStrategiesHandler getStrategiesHandler,
        SaveCustomStrategyHandler saveCustomStrategyHandler,
        DeleteCustomStrategyHandler deleteCustomStrategyHandler,
        RunScreenHandler runScreenHandler,
        ExportReportHandler exportReportHandler,
        GetAcronymDefinitionsHandler getAcronymDefinitionsHandler,
        SaveToWatchlistHandler saveToWatchlistHandler,
        IFileSaveDialogService fileSaveDialogService,
        StockDetailViewModel detailViewModel,
        IConfiguration configuration,
        ILogger<ScreenerViewModel> logger)
    {
        _getStrategiesHandler = getStrategiesHandler;
        _saveCustomStrategyHandler = saveCustomStrategyHandler;
        _deleteCustomStrategyHandler = deleteCustomStrategyHandler;
        _runScreenHandler = runScreenHandler;
        _exportReportHandler = exportReportHandler;
        _getAcronymDefinitionsHandler = getAcronymDefinitionsHandler;
        _saveToWatchlistHandler = saveToWatchlistHandler;
        _fileSaveDialogService = fileSaveDialogService;
        _detailViewModel = detailViewModel;
        _logger = logger;

        Username = ResolveEnvOrConfig(configuration, "SCREENER_USERNAME");
        Password = ResolveEnvOrConfig(configuration, "SCREENER_PASSWORD");

        LoadStrategies();
    }

    [RelayCommand]
    public async Task LoadTooltipsAsync(CancellationToken cancellationToken)
    {
        if (_tooltipsLoaded)
            return;

        var result = await _getAcronymDefinitionsHandler.HandleAsync(cancellationToken);
        if (!result.IsSuccess || result.Value is null)
            return;

        var defs = result.Value;
        string Lookup(string key, string fallback) =>
            defs.TryGetValue(key, out var def) ? def.TooltipText : fallback;

        CmpTooltip = Lookup("CMP", CmpTooltip);
        MarketCapTooltip = Lookup("MCap", MarketCapTooltip);
        PeTooltip = Lookup("P/E", PeTooltip);
        RoceTooltip = Lookup("ROCE", RoceTooltip);
        SalesGrowthTooltip = Lookup("CAGR", SalesGrowthTooltip);
        ProfitGrowthTooltip = $"{Lookup("PAT", "Profit After Tax")}\n\n{Lookup("CAGR", SalesGrowthTooltip)}";
        DebtTooltip = Lookup("D/E", DebtTooltip);
        CfoPatTooltip = Lookup("CFO / PAT", CfoPatTooltip);
        PromoterTooltip = Lookup("Promoter %", PromoterTooltip);
        QtrPatTooltip = Lookup("PAT", QtrPatTooltip);

        _tooltipsLoaded = true;
    }

    private static string ResolveEnvOrConfig(IConfiguration configuration, string key) =>
        configuration[key]
        ?? Environment.GetEnvironmentVariable(key, EnvironmentVariableTarget.User)
        ?? string.Empty;

    private void LoadStrategies()
    {
        var presets = _getStrategiesHandler.Handle();
        Strategies = new ObservableCollection<ScreeningStrategy>(presets);
        SelectedStrategy = Strategies.FirstOrDefault();
    }

    partial void OnSelectedStrategyChanged(ScreeningStrategy? value)
    {
        if (value is not null)
        {
            QueryText = value.DefaultQuery;
        }
        OnPropertyChanged(nameof(CanDeleteSelectedPreset));
    }

    [RelayCommand]
    public async Task LoadCustomPresetsAsync(CancellationToken cancellationToken)
    {
        var all = await _getStrategiesHandler.HandleAsync(cancellationToken);
        var currentName = SelectedStrategy?.Name;
        Strategies = new ObservableCollection<ScreeningStrategy>(all);
        SelectedStrategy = Strategies.FirstOrDefault(s => s.Name == currentName)
                           ?? Strategies.FirstOrDefault();
    }

    [RelayCommand]
    private void ToggleAddPreset()
    {
        IsAddingCustomPreset = !IsAddingCustomPreset;
        if (IsAddingCustomPreset)
        {
            ErrorMessage = null;
            SuccessMessage = null;
        }
    }

    [RelayCommand]
    private async Task SaveCustomPresetAsync(CancellationToken cancellationToken)
    {
        ErrorMessage = null;
        SuccessMessage = null;

        var result = await _saveCustomStrategyHandler.HandleAsync(
            new SaveCustomStrategyCommand(CustomPresetName, CustomPresetDescription, QueryText),
            cancellationToken);

        if (!result.IsSuccess || result.Value is null)
        {
            ErrorMessage = result.Errors.FirstOrDefault()?.Message ?? "Could not save custom preset.";
            return;
        }

        await LoadCustomPresetsAsync(cancellationToken);
        SelectedStrategy = Strategies.FirstOrDefault(s => s.Name.Equals(result.Value.Name, StringComparison.OrdinalIgnoreCase));
        CustomPresetName = string.Empty;
        CustomPresetDescription = string.Empty;
        IsAddingCustomPreset = false;
        SuccessMessage = $"Saved custom preset '{result.Value.Name}'.";
    }

    [RelayCommand]
    private async Task DeleteSelectedPresetAsync(CancellationToken cancellationToken)
    {
        if (SelectedStrategy is not { IsCustom: true } custom)
            return;

        ErrorMessage = null;
        SuccessMessage = null;

        var result = await _deleteCustomStrategyHandler.HandleAsync(
            new DeleteCustomStrategyCommand(custom.Name),
            cancellationToken);

        if (!result.IsSuccess)
        {
            ErrorMessage = result.Errors.FirstOrDefault()?.Message ?? "Could not delete custom preset.";
            return;
        }

        await LoadCustomPresetsAsync(cancellationToken);
        SuccessMessage = $"Deleted custom preset '{custom.Name}'.";
    }

    partial void OnSearchFilterChanged(string value)
    {
        ApplySearchFilter();
    }

    partial void OnSelectedStockChanged(StockResultDto? value)
    {
        _detailViewModel.SelectedStock = value;
        _detailViewModel.ActiveWatchlistName = SelectedStrategy?.Name ?? "Quality Compounder";
    }

    [RelayCommand(IncludeCancelCommand = true)]
    private async Task RunScreenAsync(CancellationToken cancellationToken) =>
        await ExecuteScreenAsync(bypassCache: false, cancellationToken);

    [RelayCommand]
    private async Task RefreshScreenAsync(CancellationToken cancellationToken) =>
        await ExecuteScreenAsync(bypassCache: true, cancellationToken);

    private async Task ExecuteScreenAsync(bool bypassCache, CancellationToken cancellationToken)
    {
        if (IsBusy)
            return;

        try
        {
            IsBusy = true;
            ErrorMessage = null;
            SuccessMessage = null;

            var lastProgress = string.Empty;
            var progress = new Progress<string>(msg =>
            {
                lastProgress = msg;
                StatusMessage = msg;
            });
            var query = new RunScreenQuery(
                Query: QueryText,
                Username: Username,
                Password: Password,
                EnrichTopStocks: EnrichTopStocks,
                TopNToEnrich: TopNToEnrich,
                MaxStocks: MaxStocks,
                BypassCache: bypassCache,
                Strategy: SelectedStrategy?.Type ?? Domain.Enums.StrategyType.Custom);

            var result = await _runScreenHandler.HandleAsync(query, progress, cancellationToken);

            if (!result.IsSuccess || result.Value is null)
            {
                ErrorMessage = result.Errors.FirstOrDefault()?.Message ?? "Screening failed.";
                StatusMessage = "Screening did not return results.";
                return;
            }

            _allResults = result.Value;
            ApplySearchFilter();
            SelectedStock = FilteredResults.FirstOrDefault();

            var fromCache = lastProgress.Contains("cache", StringComparison.OrdinalIgnoreCase);
            StatusMessage = fromCache
                ? $"Loaded {_allResults.Count} stocks from 6h cache."
                : $"Analysed {_allResults.Count} stocks.";
            SuccessMessage = fromCache
                ? $"Loaded {_allResults.Count} cached stocks (valid for 6 hours). Use Refresh to fetch live."
                : $"Successfully scored {_allResults.Count} stocks.";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Screening cancelled.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while running fundamental screen.");
            ErrorMessage = "Unable to complete screening. Please check your connection and try again.";
            StatusMessage = "Error occurred.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task AddSelectedToWatchlistAsync(CancellationToken cancellationToken)
    {
        if (SelectedStock is null)
        {
            ErrorMessage = "Select a stock row first to add it to your watchlist.";
            return;
        }

        ErrorMessage = null;
        var watchlistName = SelectedStrategy?.Name ?? "Quality Compounder";
        var result = await _saveToWatchlistHandler.HandleAsync(
            new SaveToWatchlistCommand(
                SelectedStock.Symbol,
                SelectedStock.Name,
                SelectedStock.CompositeScore,
                SelectedStock.Grade,
                watchlistName),
            cancellationToken);

        if (result.IsSuccess)
        {
            SuccessMessage = $"Saved {SelectedStock.Name} ({SelectedStock.Symbol}) to '{watchlistName}' watchlist.";
        }
        else
        {
            ErrorMessage = result.Errors.FirstOrDefault()?.Message ?? "Could not save to watchlist.";
        }
    }

    [RelayCommand]
    private async Task ExportCsvAsync(CancellationToken cancellationToken)
    {
        if (_allResults.Count == 0)
        {
            ErrorMessage = "Run a screen before exporting.";
            return;
        }

        var defaultName = $"screener_results_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
        var filePath = _fileSaveDialogService.ShowCsvSaveDialog(defaultName);
        if (string.IsNullOrWhiteSpace(filePath))
            return;

        try
        {
            ErrorMessage = null;
            var result = await _exportReportHandler.HandleAsync(
                new ExportReportCommand(filePath, _allResults),
                cancellationToken);

            if (result.IsSuccess)
            {
                SuccessMessage = $"Exported {_allResults.Count} stocks to {filePath}.";
            }
            else
            {
                ErrorMessage = result.Errors.FirstOrDefault()?.Message ?? "Export failed.";
            }
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Export cancelled.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export CSV report.");
            ErrorMessage = "Could not write the CSV file. Ensure it is not open in Excel.";
        }
    }

    private void ApplySearchFilter()
    {
        if (string.IsNullOrWhiteSpace(SearchFilter))
        {
            FilteredResults = new ObservableCollection<StockResultDto>(_allResults);
            return;
        }

        var term = SearchFilter.Trim();
        var matches = _allResults.Where(r =>
            r.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            r.Symbol.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            r.Grade.Contains(term, StringComparison.OrdinalIgnoreCase));

        FilteredResults = new ObservableCollection<StockResultDto>(matches);
    }
}

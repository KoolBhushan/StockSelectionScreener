// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Application.Features.Guides;
using FundamentalScreener.Application.Features.Journal;
using FundamentalScreener.Application.Features.Nse;
using FundamentalScreener.Application.Features.Screening;
using FundamentalScreener.Application.Features.Technicals;
using FundamentalScreener.Application.Features.Watchlist;
using FundamentalScreener.Domain.Entities;
using FundamentalScreener.Domain.Enums;
using FundamentalScreener.Domain.ValueObjects;
using FundamentalScreener.Presentation.Services;
using Microsoft.Extensions.Logging;

namespace FundamentalScreener.Presentation.ViewModels;

public sealed record TechnicalStrategyOption(TechnicalStrategyType Type, string DisplayName, TradingHorizon Horizon);

public partial class TechnicalAnalysisViewModel : ObservableObject
{
    private readonly GetWatchlistHandler _getWatchlistHandler;
    private readonly RemoveFromWatchlistHandler _removeFromWatchlistHandler;
    private readonly RunTechnicalScanHandler _runTechnicalScanHandler;
    private readonly GetAcronymDefinitionsHandler _getAcronymDefinitionsHandler;
    private readonly LogTradeEntryHandler _logTradeEntryHandler;
    private readonly GetNseEnrichmentHandler _getNseEnrichmentHandler;
    private readonly StockDetailViewModel _detailViewModel;
    private readonly ScreenerViewModel _screenerViewModel;
    private readonly ILogger<TechnicalAnalysisViewModel> _logger;

    public TechnicalPreferencesService PreferencesService { get; }

    private IReadOnlyList<WatchlistItem> _watchlistItems = [];
    private bool _tooltipsLoaded;
    private bool _suppressWatchlistSwitch;
    private string? _loadedWatchlistName;

    [ObservableProperty]
    private ObservableCollection<string> watchlistNames =
    [
        .. ScreeningStrategy.Presets.Select(p => p.Name)
    ];

    [ObservableProperty]
    private string selectedWatchlistName = WatchlistDefaults.DefaultWatchlistName;

    public IReadOnlyList<TechnicalStrategyOption> StrategyOptions { get; } =
    [
        new(TechnicalStrategyType.SwingEmaPullback, "Swing: 20-EMA Pullback", TradingHorizon.Swing),
        new(TechnicalStrategyType.SwingVolatilitySqueeze, "Swing: Volatility Squeeze Breakout", TradingHorizon.Swing),
        new(TechnicalStrategyType.SwingFibonacciGoldenZone, "Swing: Fibonacci Golden Zone (38.2%-61.8%)", TradingHorizon.Swing),
        new(TechnicalStrategyType.SwingRsiOversoldBounce, "Swing: RSI Oversold Mean-Reversion", TradingHorizon.Swing),
        new(TechnicalStrategyType.ShortTermStage2Trend, "Short-Term: Stage 2 Trend Template", TradingHorizon.ShortTerm),
        new(TechnicalStrategyType.ShortTermSma50MacdBounce, "Short-Term: 50-SMA Bounce + MACD", TradingHorizon.ShortTerm),
        new(TechnicalStrategyType.ShortTermGoldenCrossMomentum, "Short-Term: Golden Cross & Momentum", TradingHorizon.ShortTerm),
        new(TechnicalStrategyType.LongTermQualityStage2, "Long-Term: Quality + Stage 2 Hybrid", TradingHorizon.LongTerm),
        new(TechnicalStrategyType.LongTermSma200Reclaim, "Long-Term: 200-SMA Reclaim", TradingHorizon.LongTerm)
    ];

    [ObservableProperty]
    private TechnicalStrategyOption selectedStrategy;

    [ObservableProperty]
    private string adHocSymbol = string.Empty;

    [ObservableProperty]
    private ObservableCollection<TechnicalResultDto> results = [];

    [ObservableProperty]
    private TechnicalResultDto? selectedStock;

    [ObservableProperty]
    private TechnicalStrategyEvaluation? activeEvaluation;

    [ObservableProperty]
    private string portfolioCapitalText = "1000000";

    [ObservableProperty]
    private string riskPercentText = "1.0";

    [ObservableProperty]
    private int recommendedShares;

    [ObservableProperty]
    private decimal capitalRequired;

    [ObservableProperty]
    private decimal portfolioAllocationPct;

    [ObservableProperty]
    private string targetsDisplay = "NA / NA";

    [ObservableProperty]
    private string capitalAllocDisplay = "₹0 (0.0%)";

    [ObservableProperty]
    private string activeActionBackground = "#475569";

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private string statusMessage = "Save stocks from Stock Screener or enter an NSE/BSE symbol to analyze.";

    [ObservableProperty]
    private string? errorMessage;

    [ObservableProperty]
    private string rsiTooltip = "Relative Strength Index (14)";

    [ObservableProperty]
    private string macdTooltip = "Moving Average Convergence Divergence";

    [ObservableProperty]
    private string atrTooltip = "Average True Range (14)";

    [ObservableProperty]
    private string emaTooltip = "Exponential Moving Average (20)";

    [ObservableProperty]
    private string smaTooltip = "Simple Moving Average (50 / 200)";

    [ObservableProperty]
    private bool isLogTradeOpen;

    [ObservableProperty]
    private string tradeEntryPriceText = string.Empty;

    [ObservableProperty]
    private string tradeQuantityText = string.Empty;

    [ObservableProperty]
    private string tradeStopLossText = string.Empty;

    [ObservableProperty]
    private string tradeNotesText = string.Empty;

    [ObservableProperty]
    private string nseDeliveryPctDisplay = "NA";

    [ObservableProperty]
    private string nseVwapDisplay = "NA";

    [ObservableProperty]
    private bool hasNseQuoteMetrics;

    [ObservableProperty]
    private string nseSwingConfirmation = "NA";

    public TechnicalAnalysisViewModel(
        GetWatchlistHandler getWatchlistHandler,
        RemoveFromWatchlistHandler removeFromWatchlistHandler,
        RunTechnicalScanHandler runTechnicalScanHandler,
        GetAcronymDefinitionsHandler getAcronymDefinitionsHandler,
        LogTradeEntryHandler logTradeEntryHandler,
        GetNseEnrichmentHandler getNseEnrichmentHandler,
        StockDetailViewModel detailViewModel,
        ScreenerViewModel screenerViewModel,
        TechnicalPreferencesService preferencesService,
        ILogger<TechnicalAnalysisViewModel> logger)
    {
        _getWatchlistHandler = getWatchlistHandler;
        _removeFromWatchlistHandler = removeFromWatchlistHandler;
        _runTechnicalScanHandler = runTechnicalScanHandler;
        _getAcronymDefinitionsHandler = getAcronymDefinitionsHandler;
        _logTradeEntryHandler = logTradeEntryHandler;
        _getNseEnrichmentHandler = getNseEnrichmentHandler;
        _detailViewModel = detailViewModel;
        _screenerViewModel = screenerViewModel;
        PreferencesService = preferencesService;
        _logger = logger;

        var saved = preferencesService.Current;
        portfolioCapitalText = saved.PortfolioCapitalText;
        riskPercentText = saved.RiskPercentText;
        selectedWatchlistName = WatchlistDefaults.Normalize(saved.SelectedWatchlistName);
        selectedStrategy = StrategyOptions.FirstOrDefault(s => s.Type == saved.SelectedStrategy) ?? StrategyOptions[0];
    }

    public bool PrepareStockDetailsForSelected()
    {
        if (SelectedStock is null)
            return false;

        // 1. Reuse already-loaded Screener result if available in memory.
        var fromScreener = _screenerViewModel.FilteredResults.FirstOrDefault(
            r => r.Symbol.Equals(SelectedStock.Symbol, StringComparison.OrdinalIgnoreCase));
        if (fromScreener is not null)
        {
            _detailViewModel.SelectedStock = fromScreener;
            return true;
        }

        // 2. Preserve existing StockDetailViewModel if already enriched for the same symbol.
        if (_detailViewModel.SelectedStock is { IsEnriched: true } existing &&
            existing.Symbol.Equals(SelectedStock.Symbol, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // 3. Otherwise set stub; StockDetailPage.Loaded will fetch & score full metrics from Screener.in.

        _detailViewModel.ActiveWatchlistName = SelectedWatchlistName;
        _detailViewModel.SelectedStock = new StockResultDto(
            Rank: 0,
            Symbol: SelectedStock.Symbol,
            Name: SelectedStock.Name,
            CompanyUrl: $"https://www.screener.in/company/{SelectedStock.Symbol}/",
            CompositeScore: SelectedStock.FundamentalScore ?? 0m,
            Grade: SelectedStock.FundamentalGrade ?? "NA",
            GrowthScore: 0m,
            ProfitabilityScore: 0m,
            ValuationScore: 0m,
            BalanceSheetScore: 0m,
            CashFlowScore: 0m,
            GovernanceScore: 0m,
            CurrentPrice: SelectedStock.Indicators.LatestPrice,
            MarketCapCr: null,
            PriceToEarnings: null,
            PriceToBook: null,
            DividendYieldPct: null,
            ReturnOnEquityPct: null,
            ReturnOnCapitalEmployedPct: null,
            SalesGrowth5YrPct: null,
            ProfitGrowth5YrPct: null,
            DebtCr: null,
            CfoToPat5Yr: null,
            PromoterHoldingPct: null,
            PledgedPct: null,
            LatestQuarterPatCr: null,
            IsEnriched: false,
            Pros: [],
            Cons: []);

        return true;
    }

    partial void OnSelectedStockChanged(TechnicalResultDto? value)
    {
        RefreshActiveEvaluation();
        NseDeliveryPctDisplay = "NA";
        NseVwapDisplay = "NA";
        NseSwingConfirmation = "NA";
        HasNseQuoteMetrics = false;
        if (value is not null)
        {
            _ = LoadSelectedNseEnrichmentAsync(value);
        }
    }

    private async Task LoadSelectedNseEnrichmentAsync(TechnicalResultDto stock)
    {
        try
        {
            var result = await _getNseEnrichmentHandler.GetSnapshotAsync(stock.Symbol, CancellationToken.None);
            if (SelectedStock is null || !SelectedStock.Symbol.Equals(stock.Symbol, StringComparison.OrdinalIgnoreCase))
                return;

            if (result.IsSuccess && result.Value is { } nse)
            {
                NseDeliveryPctDisplay = nse.DeliveryPct.HasValue ? $"{nse.DeliveryPct.Value:F1}%" : "NA";
                NseVwapDisplay = nse.Vwap.HasValue ? $"₹{nse.Vwap.Value:N1}" : "NA";
                HasNseQuoteMetrics = nse.DeliveryPct.HasValue || nse.Vwap.HasValue;

                var parts = new List<string>();
                if (nse.DeliveryPct.HasValue)
                {
                    parts.Add(nse.DeliveryPct.Value >= 50m
                        ? $"High Delivery ({nse.DeliveryPct.Value:F1}%)"
                        : $"Delivery {nse.DeliveryPct.Value:F1}%");
                }
                if (nse.Vwap.HasValue && nse.Vwap.Value > 0m)
                {
                    parts.Add(stock.Indicators.LatestPrice >= nse.Vwap.Value
                        ? "Price ≥ EOD VWAP"
                        : "Price < EOD VWAP");
                }
                if (nse.IsDynamicBand)
                    parts.Add("F&O Dynamic Band");
                else if (nse.BandPct.HasValue)
                    parts.Add($"±{nse.BandPct.Value:0}% Band");

                NseSwingConfirmation = parts.Count > 0 ? string.Join(" • ", parts) : "NA";
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "NSE enrichment skipped for {Symbol}", stock.Symbol);
        }
    }
    partial void OnSelectedStrategyChanged(TechnicalStrategyOption value)
    {
        RefreshActiveEvaluation();
        SavePreferences();
    }

    partial void OnPortfolioCapitalTextChanged(string value)
    {
        RecalculatePositionSize();
        SavePreferences();
    }

    partial void OnRiskPercentTextChanged(string value)
    {
        RecalculatePositionSize();
        SavePreferences();
    }

    partial void OnSelectedWatchlistNameChanged(string value)
    {
        if (_suppressWatchlistSwitch || string.IsNullOrWhiteSpace(value))
            return;

        SavePreferences();
        _ = SwitchWatchlistAsync(value);
    }

    private void SavePreferences() =>
        PreferencesService?.UpdateViewModelState(
            PortfolioCapitalText,
            RiskPercentText,
            SelectedStrategy.Type,
            SelectedWatchlistName);

    private async Task SwitchWatchlistAsync(string watchlistName)
    {
        try
        {
            ErrorMessage = null;
            _watchlistItems = await _getWatchlistHandler.HandleAsync(watchlistName, CancellationToken.None);
            _loadedWatchlistName = watchlistName;
            Results.Clear();
            SelectedStock = null;

            if (_watchlistItems.Count > 0)
            {
                await ExecuteScanAsync(_watchlistItems, bypassCache: false, CancellationToken.None);
            }
            else
            {
                StatusMessage = $"'{watchlistName}' watchlist is empty. Save stocks from Stock Screener or enter a symbol above.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed switching watchlist to {WatchlistName}", watchlistName);
            ErrorMessage = $"Could not load '{watchlistName}' watchlist: {ex.Message}";
        }
    }

    private async Task RefreshWatchlistNamesAsync(CancellationToken cancellationToken)
    {
        var savedNames = await _getWatchlistHandler.GetWatchlistNamesAsync(cancellationToken);
        var combined = ScreeningStrategy.Presets.Select(p => p.Name)
            .Concat(_screenerViewModel.Strategies.Select(s => s.Name))
            .Concat(savedNames)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        _suppressWatchlistSwitch = true;
        try
        {
            var current = SelectedWatchlistName;
            WatchlistNames = new ObservableCollection<string>(combined);
            if (!WatchlistNames.Contains(current, StringComparer.OrdinalIgnoreCase))
            {
                SelectedWatchlistName = WatchlistNames.FirstOrDefault() ?? WatchlistDefaults.DefaultWatchlistName;
            }
        }
        finally
        {
            _suppressWatchlistSwitch = false;
        }
    }

    [RelayCommand]
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await LoadTooltipsAsync(cancellationToken);
        await RefreshWatchlistNamesAsync(cancellationToken);
        _watchlistItems = await _getWatchlistHandler.HandleAsync(SelectedWatchlistName, cancellationToken);

        var watchlistChanged = !string.Equals(_loadedWatchlistName, SelectedWatchlistName, StringComparison.OrdinalIgnoreCase)
            || !_watchlistItems.Select(w => w.Symbol).OrderBy(s => s, StringComparer.OrdinalIgnoreCase)
                .SequenceEqual(Results.Select(r => r.Symbol).OrderBy(s => s, StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase);
        if (_watchlistItems.Count > 0 && (Results.Count == 0 || watchlistChanged) && !IsBusy)
        {
            _loadedWatchlistName = SelectedWatchlistName;
            await ExecuteScanAsync(_watchlistItems, bypassCache: false, cancellationToken);
        }
        else if (_watchlistItems.Count == 0)
        {
            _loadedWatchlistName = SelectedWatchlistName;
            Results.Clear();
            SelectedStock = null;
            StatusMessage = $"'{SelectedWatchlistName}' watchlist is empty. Save stocks from Stock Screener or enter a symbol above.";
        }
    }

    [RelayCommand(IncludeCancelCommand = true)]
    private async Task ScanWatchlistAsync(CancellationToken cancellationToken)
    {
        _watchlistItems = await _getWatchlistHandler.HandleAsync(SelectedWatchlistName, cancellationToken);
        _loadedWatchlistName = SelectedWatchlistName;
        await ExecuteScanAsync(_watchlistItems, bypassCache: false, cancellationToken);
    }

    [RelayCommand]
    private async Task RefreshScanAsync(CancellationToken cancellationToken)
    {
        _watchlistItems = await _getWatchlistHandler.HandleAsync(SelectedWatchlistName, cancellationToken);
        _loadedWatchlistName = SelectedWatchlistName;
        if (_watchlistItems.Count == 0 && SelectedStock is not null)
        {
            var adHoc = new WatchlistItem(SelectedStock.Symbol, SelectedStock.Name, SelectedStock.FundamentalScore, SelectedStock.FundamentalGrade, DateTimeOffset.UtcNow);
            await ExecuteScanAsync([adHoc], bypassCache: true, cancellationToken);
            return;
        }

        await ExecuteScanAsync(_watchlistItems, bypassCache: true, cancellationToken);
    }

    [RelayCommand]
    private async Task AnalyzeAdHocSymbolAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(AdHocSymbol))
        {
            ErrorMessage = "Enter a valid NSE/BSE symbol (e.g. TCS, IRCTC, BEL).";
            return;
        }

        var sym = AdHocSymbol.Trim().ToUpperInvariant();
        var item = new WatchlistItem(sym, sym, null, null, DateTimeOffset.UtcNow);
        await ExecuteScanAsync([item], bypassCache: false, cancellationToken);
    }

    [RelayCommand]
    private async Task RemoveSelectedFromWatchlistAsync(CancellationToken cancellationToken)
    {
        if (SelectedStock is null)
            return;

        var symbol = SelectedStock.Symbol;
        var res = await _removeFromWatchlistHandler.HandleAsync(new RemoveFromWatchlistCommand(symbol, SelectedWatchlistName), cancellationToken);
        if (res.IsSuccess && res.Value is not null)
        {
            _watchlistItems = res.Value;
            var toRemove = Results.FirstOrDefault(r => r.Symbol.Equals(symbol, StringComparison.OrdinalIgnoreCase));
            if (toRemove is not null)
            {
                Results.Remove(toRemove);
                SelectedStock = Results.FirstOrDefault();
            }
            StatusMessage = $"Removed {symbol} from '{SelectedWatchlistName}' watchlist.";
        }
    }

    private async Task ExecuteScanAsync(
        IReadOnlyList<WatchlistItem> targets,
        bool bypassCache,
        CancellationToken cancellationToken)
    {
        if (IsBusy)
            return;

        try
        {
            IsBusy = true;
            ErrorMessage = null;

            var progress = new Progress<string>(msg => StatusMessage = msg);
            var result = await _runTechnicalScanHandler.HandleAsync(
                new RunTechnicalScanQuery(targets, "2y", bypassCache),
                progress,
                cancellationToken);

            if (!result.IsSuccess || result.Value is null)
            {
                ErrorMessage = result.Errors.FirstOrDefault()?.Message ?? "Technical scan failed.";
                StatusMessage = "No technical results.";
                return;
            }

            var prevSym = SelectedStock?.Symbol;
            Results = new ObservableCollection<TechnicalResultDto>(result.Value);
            SelectedStock = Results.FirstOrDefault(r => r.Symbol == prevSym) ?? Results.FirstOrDefault();

            var cachedCount = Results.Count(r => r.FromCache);
            StatusMessage = cachedCount == Results.Count
                ? $"Loaded {Results.Count} stock(s) from 6h Yahoo Finance cache."
                : $"Analyzed {Results.Count} stock(s) via Yahoo Finance.";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Technical scan cancelled.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during technical scan.");
            ErrorMessage = "Unable to complete technical analysis. Check your internet connection.";
            StatusMessage = "Scan error.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void RefreshActiveEvaluation()
    {
        ActiveEvaluation = SelectedStock?.GetEvaluation(SelectedStrategy.Type);
        ActiveActionBackground = ActiveEvaluation?.Action switch
        {
            TradeAction.Buy => "#16A34A",
            TradeAction.Watch => "#D97706",
            TradeAction.Sell => "#C94A56",
            _ => "#475569"
        };
        TargetsDisplay = ActiveEvaluation is { Target2R: not null, Target3R: not null }
            ? $"₹{ActiveEvaluation.Target2R.Value:N0} / ₹{ActiveEvaluation.Target3R.Value:N0}"
            : "NA / NA";
        IsLogTradeOpen = false;
        RecalculatePositionSize();
    }

    [RelayCommand]
    private void OpenLogTrade()
    {
        if (SelectedStock is null)
        {
            ErrorMessage = "Select a stock first before logging a trade.";
            return;
        }

        ErrorMessage = null;
        var cmp = SelectedStock.Indicators.LatestPrice;
        var defaultStop = ActiveEvaluation?.SuggestedStopLoss ?? Math.Round(cmp * 0.95m, 1);

        TradeEntryPriceText = cmp.ToString("F2", CultureInfo.InvariantCulture);
        TradeQuantityText = (RecommendedShares > 0 ? RecommendedShares : 1).ToString(CultureInfo.InvariantCulture);
        TradeStopLossText = defaultStop.ToString("F2", CultureInfo.InvariantCulture);
        TradeNotesText = string.Empty;
        IsLogTradeOpen = true;
    }

    [RelayCommand]
    private void CancelLogTrade() => IsLogTradeOpen = false;

    [RelayCommand]
    private async Task SaveLoggedTradeAsync(CancellationToken cancellationToken)
    {
        if (SelectedStock is null)
            return;

        if (!decimal.TryParse(TradeEntryPriceText?.Replace(",", string.Empty).Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var entryPrice) ||
            !int.TryParse(TradeQuantityText?.Replace(",", string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var qty) ||
            !decimal.TryParse(TradeStopLossText?.Replace(",", string.Empty).Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var stopLoss))
        {
            ErrorMessage = "Enter valid numeric values for Entry Price, Quantity, and Stop-Loss.";
            return;
        }

        ErrorMessage = null;
        var result = await _logTradeEntryHandler.HandleAsync(
            new LogTradeEntryCommand(
                Symbol: SelectedStock.Symbol,
                CompanyName: SelectedStock.Name,
                WatchlistName: SelectedWatchlistName,
                TechnicalStrategy: SelectedStrategy.Type,
                EntryPrice: entryPrice,
                Quantity: qty,
                InitialStopLoss: stopLoss,
                Target2R: ActiveEvaluation?.Target2R,
                Target3R: ActiveEvaluation?.Target3R,
                FundamentalScoreAtEntry: SelectedStock.FundamentalScore,
                GradeAtEntry: SelectedStock.FundamentalGrade,
                EntryNotes: TradeNotesText),
            cancellationToken);

        if (result.IsSuccess && result.Value is { } trade)
        {
            IsLogTradeOpen = false;
            StatusMessage = $"Logged {trade.Quantity} {trade.Symbol} @ ₹{trade.EntryPrice:N1} (SL ₹{trade.InitialStopLoss:N1}) to Trade Journal.";
        }
        else
        {
            ErrorMessage = result.Errors.FirstOrDefault()?.Message ?? "Could not log trade.";
        }
    }

    private void RecalculatePositionSize()
    {
        if (SelectedStock is null ||
            ActiveEvaluation?.SuggestedStopLoss is not { } stop ||
            !decimal.TryParse(PortfolioCapitalText?.Replace(",", string.Empty).Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var capital) ||
            !decimal.TryParse(RiskPercentText?.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var riskPct) ||
            capital <= 0m ||
            riskPct <= 0m)
        {
            RecommendedShares = 0;
            CapitalRequired = 0m;
            PortfolioAllocationPct = 0m;
            CapitalAllocDisplay = "₹0 (0.0%)";
            return;
        }

        var entry = SelectedStock.Indicators.LatestPrice;
        var riskPerShare = entry - stop;
        if (riskPerShare <= 0m)
        {
            RecommendedShares = 0;
            CapitalRequired = 0m;
            PortfolioAllocationPct = 0m;
            CapitalAllocDisplay = "₹0 (0.0%)";
            return;
        }

        var maxRiskAmount = capital * (riskPct / 100m);
        var shares = (int)Math.Floor(maxRiskAmount / riskPerShare);
        RecommendedShares = Math.Max(0, shares);
        CapitalRequired = Math.Round(RecommendedShares * entry, 0);
        PortfolioAllocationPct = Math.Round((CapitalRequired / capital) * 100m, 1);
        CapitalAllocDisplay = $"₹{CapitalRequired:N0} ({PortfolioAllocationPct:F1}%)";
    }

    private async Task LoadTooltipsAsync(CancellationToken cancellationToken)
    {
        if (_tooltipsLoaded)
            return;

        var res = await _getAcronymDefinitionsHandler.HandleAsync(cancellationToken);
        if (!res.IsSuccess || res.Value is null)
            return;

        var defs = res.Value;
        string Lookup(string key, string fallback) =>
            defs.TryGetValue(key, out var def) ? def.TooltipText : fallback;

        RsiTooltip = Lookup("RSI", RsiTooltip);
        MacdTooltip = Lookup("MACD", MacdTooltip);
        AtrTooltip = Lookup("ATR", AtrTooltip);
        EmaTooltip = Lookup("EMA", EmaTooltip);
        SmaTooltip = Lookup("SMA", SmaTooltip);
        _tooltipsLoaded = true;
    }
}

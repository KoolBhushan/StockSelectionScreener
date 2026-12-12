// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FundamentalScreener.Application.Features.Journal;
using FundamentalScreener.Domain.Entities;
using FundamentalScreener.Domain.Enums;
using FundamentalScreener.Domain.ValueObjects;
using FundamentalScreener.Presentation.Services;
using Microsoft.Extensions.Logging;

namespace FundamentalScreener.Presentation.ViewModels;

public partial class TradeJournalViewModel : ObservableObject
{
    private readonly GetPortfolioSummaryHandler _getPortfolioSummaryHandler;
    private readonly LogTradeEntryHandler _logTradeEntryHandler;
    private readonly LogTradeExitHandler _logTradeExitHandler;
    private readonly UpdateTrailingStopHandler _updateTrailingStopHandler;
    private readonly DeleteTradeHandler _deleteTradeHandler;
    private readonly IFileSaveDialogService _fileSaveDialogService;
    private readonly ILogger<TradeJournalViewModel> _logger;

    private IReadOnlyList<TradeMetrics> _allTrades = [];

    public IReadOnlyList<string> StatusFilters { get; } =
    [
        "All",
        "Open",
        "Partially Closed",
        "Closed",
        "Stopped Out"
    ];

    public IReadOnlyList<ExitReason> ExitReasons { get; } =
    [
        ExitReason.Target2R,
        ExitReason.Target3R,
        ExitReason.TrailingStop,
        ExitReason.InitialStopLossHit,
        ExitReason.ManualExit,
        ExitReason.FundamentalExit
    ];

    public IReadOnlyList<TechnicalStrategyType> TechnicalStrategies { get; } =
        Enum.GetValues<TechnicalStrategyType>();

    public IReadOnlyList<string> StrategyWatchlists { get; } =
        [.. ScreeningStrategy.Presets.Select(p => p.Name)];

    [ObservableProperty]
    private PortfolioSummary? summary;

    [ObservableProperty]
    private ObservableCollection<TradeMetrics> filteredTrades = [];

    [ObservableProperty]
    private ObservableCollection<StrategyAttributionRow> watchlistAttribution = [];

    [ObservableProperty]
    private ObservableCollection<StrategyAttributionRow> technicalAttribution = [];

    public IReadOnlyList<(DateTime Date, double CumulativePnL)> EquityCurvePoints { get; private set; } = [];

    [ObservableProperty]
    private TradeMetrics? selectedTrade;

    [ObservableProperty]
    private ObservableCollection<string> watchlistFilters = ["All"];

    [ObservableProperty]
    private string selectedStatusFilter = "All";

    [ObservableProperty]
    private string selectedWatchlistFilter = "All";

    [ObservableProperty]
    private string searchFilter = string.Empty;

    [ObservableProperty]
    private string deployedCapitalDisplay = "₹0";

    [ObservableProperty]
    private string openRiskDisplay = "₹0";

    [ObservableProperty]
    private string unrealizedPnLDisplay = "₹0";

    [ObservableProperty]
    private string realizedPnLDisplay = "₹0";

    [ObservableProperty]
    private string winRateDisplay = "0.0%";

    [ObservableProperty]
    private string profitFactorDisplay = "0.00";

    [ObservableProperty]
    private string averageRDisplay = "0.00R";

    [ObservableProperty]
    private string? stopLossAlertMessage;

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private string statusMessage = "Log trades from Technical Analysis or click New Trade to track positions.";

    [ObservableProperty]
    private string? errorMessage;

    // Exit panel state
    [ObservableProperty]
    private bool isExitPanelOpen;

    [ObservableProperty]
    private string exitPriceText = string.Empty;

    [ObservableProperty]
    private string exitQuantityText = string.Empty;

    [ObservableProperty]
    private ExitReason selectedExitReason = ExitReason.Target2R;

    [ObservableProperty]
    private string exitChargesText = "0";

    [ObservableProperty]
    private string exitNotesText = string.Empty;

    // Trailing stop panel state
    [ObservableProperty]
    private bool isStopPanelOpen;

    [ObservableProperty]
    private string newStopLossText = string.Empty;

    // Manual new trade panel state
    [ObservableProperty]
    private bool isNewTradePanelOpen;

    [ObservableProperty]
    private string newSymbolText = string.Empty;

    [ObservableProperty]
    private string newCompanyNameText = string.Empty;

    [ObservableProperty]
    private string newWatchlistName = "Quality Compounder";

    [ObservableProperty]
    private TechnicalStrategyType newTechnicalStrategy = TechnicalStrategyType.SwingEmaPullback;

    [ObservableProperty]
    private string newEntryPriceText = string.Empty;

    [ObservableProperty]
    private string newQuantityText = string.Empty;

    [ObservableProperty]
    private string newStopLossCreateText = string.Empty;

    [ObservableProperty]
    private string newNotesText = string.Empty;

    public TradeJournalViewModel(
        GetPortfolioSummaryHandler getPortfolioSummaryHandler,
        LogTradeEntryHandler logTradeEntryHandler,
        LogTradeExitHandler logTradeExitHandler,
        UpdateTrailingStopHandler updateTrailingStopHandler,
        DeleteTradeHandler deleteTradeHandler,
        IFileSaveDialogService fileSaveDialogService,
        ILogger<TradeJournalViewModel> logger)
    {
        _getPortfolioSummaryHandler = getPortfolioSummaryHandler;
        _logTradeEntryHandler = logTradeEntryHandler;
        _logTradeExitHandler = logTradeExitHandler;
        _updateTrailingStopHandler = updateTrailingStopHandler;
        _deleteTradeHandler = deleteTradeHandler;
        _fileSaveDialogService = fileSaveDialogService;
        _logger = logger;
    }

    partial void OnSelectedStatusFilterChanged(string value) => ApplyFilters();
    partial void OnSelectedWatchlistFilterChanged(string value) => ApplyFilters();
    partial void OnSearchFilterChanged(string value) => ApplyFilters();

    [RelayCommand]
    public async Task InitializeAsync(CancellationToken cancellationToken) =>
        await LoadSummaryAsync(refreshLivePrices: false, cancellationToken);

    [RelayCommand]
    private async Task RefreshLivePricesAsync(CancellationToken cancellationToken) =>
        await LoadSummaryAsync(refreshLivePrices: true, cancellationToken);

    private async Task LoadSummaryAsync(bool refreshLivePrices, CancellationToken cancellationToken)
    {
        if (IsBusy)
            return;

        IsBusy = true;
        ErrorMessage = null;
        StatusMessage = refreshLivePrices
            ? "Refreshing live CMP from Yahoo Finance for open positions..."
            : "Loading trade journal...";

        try
        {
            var prevId = SelectedTrade?.Trade.Id;
            var result = await _getPortfolioSummaryHandler.HandleAsync(refreshLivePrices, cancellationToken);
            _allTrades = result.Trades;
            WatchlistAttribution = new ObservableCollection<StrategyAttributionRow>(result.ByWatchlist);
            TechnicalAttribution = new ObservableCollection<StrategyAttributionRow>(result.ByTechnicalStrategy);
            EquityCurvePoints = BuildEquityCurve(result.Trades);
            Summary = result;

            DeployedCapitalDisplay = $"₹{result.TotalDeployedCapital:N0}";
            OpenRiskDisplay = $"₹{result.TotalOpenRiskAmount:N0}";
            UnrealizedPnLDisplay = FormatSignedCurrency(result.TotalUnrealizedPnL);
            RealizedPnLDisplay = FormatSignedCurrency(result.TotalRealizedPnL);
            WinRateDisplay = $"{result.WinRatePct:F1}% ({result.WinningTradesCount}/{result.ClosedTradesCount})";
            ProfitFactorDisplay = $"{result.ProfitFactor:F2}";
            AverageRDisplay = $"{result.AverageRMultiple:+0.00;-0.00;0.00}R";

            StopLossAlertMessage = result.StopLossAlertsCount > 0
                ? $"{result.StopLossAlertsCount} open position(s) at or below stop-loss! Review highlighted red row(s)."
                : null;

            var watchlists = new List<string> { "All" };
            watchlists.AddRange(_allTrades
                .Select(t => t.Trade.WatchlistName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(w => w));
            var currentWf = SelectedWatchlistFilter;
            WatchlistFilters = new ObservableCollection<string>(watchlists);
            if (!WatchlistFilters.Contains(currentWf, StringComparer.OrdinalIgnoreCase))
                SelectedWatchlistFilter = "All";

            ApplyFilters(prevId);
            StatusMessage = _allTrades.Count == 0
                ? "No trades logged yet. Use Log Trade in Technical Analysis or click New Trade."
                : $"Loaded {_allTrades.Count} trade(s) ({result.OpenTradesCount} open, {result.ClosedTradesCount} closed).";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Refresh cancelled.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed loading trade journal summary");
            ErrorMessage = $"Could not load trade journal: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ApplyFilters(Guid? preferId = null)
    {
        IEnumerable<TradeMetrics> query = _allTrades;

        query = SelectedStatusFilter switch
        {
            "Open" => query.Where(t => t.Trade.Status == TradeStatus.Open),
            "Partially Closed" => query.Where(t => t.Trade.Status == TradeStatus.PartiallyClosed),
            "Closed" => query.Where(t => t.Trade.Status == TradeStatus.Closed),
            "Stopped Out" => query.Where(t => t.Trade.Status == TradeStatus.StoppedOut),
            _ => query
        };

        if (!string.IsNullOrWhiteSpace(SelectedWatchlistFilter) &&
            !SelectedWatchlistFilter.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(t => t.Trade.WatchlistName.Equals(SelectedWatchlistFilter, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(SearchFilter))
        {
            var term = SearchFilter.Trim();
            query = query.Where(t =>
                t.Trade.Symbol.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                t.Trade.CompanyName.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        var list = query.ToList();
        FilteredTrades = new ObservableCollection<TradeMetrics>(list);
        SelectedTrade = (preferId.HasValue ? list.FirstOrDefault(t => t.Trade.Id == preferId.Value) : null)
            ?? list.FirstOrDefault();
    }

    [RelayCommand]
    private void OpenExitPanel()
    {
        if (SelectedTrade is null || SelectedTrade.RemainingQuantity <= 0)
        {
            ErrorMessage = "Select an open or partially closed trade to record an exit.";
            return;
        }

        ErrorMessage = null;
        IsStopPanelOpen = false;
        IsNewTradePanelOpen = false;

        var defaultPrice = SelectedTrade.LatestPrice ?? SelectedTrade.Trade.EntryPrice;
        ExitPriceText = defaultPrice.ToString("F2", CultureInfo.InvariantCulture);
        ExitQuantityText = SelectedTrade.RemainingQuantity.ToString(CultureInfo.InvariantCulture);
        SelectedExitReason = SelectedTrade.IsStopLossHit
            ? (SelectedTrade.Trade.CurrentStopLoss > SelectedTrade.Trade.InitialStopLoss
                ? ExitReason.TrailingStop
                : ExitReason.InitialStopLossHit)
            : ExitReason.Target2R;
        ExitChargesText = "0";
        ExitNotesText = string.Empty;
        IsExitPanelOpen = true;
    }

    [RelayCommand]
    private void SetHalfExitQuantity()
    {
        if (SelectedTrade is null || SelectedTrade.RemainingQuantity <= 0)
            return;

        var half = Math.Max(1, SelectedTrade.RemainingQuantity / 2);
        ExitQuantityText = half.ToString(CultureInfo.InvariantCulture);
    }

    [RelayCommand]
    private void CancelExitPanel() => IsExitPanelOpen = false;

    [RelayCommand]
    private async Task SaveExitAsync(CancellationToken cancellationToken)
    {
        if (SelectedTrade is null)
            return;

        if (!decimal.TryParse(ExitPriceText?.Replace(",", string.Empty).Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var price) ||
            !int.TryParse(ExitQuantityText?.Replace(",", string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var qty) ||
            !decimal.TryParse(ExitChargesText?.Replace(",", string.Empty).Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var charges))
        {
            ErrorMessage = "Enter valid numeric values for Exit Price, Quantity, and Charges.";
            return;
        }

        ErrorMessage = null;
        var res = await _logTradeExitHandler.HandleAsync(
            new LogTradeExitCommand(
                SelectedTrade.Trade.Id,
                price,
                qty,
                SelectedExitReason,
                charges,
                ExitNotesText),
            cancellationToken);

        if (res.IsSuccess)
        {
            IsExitPanelOpen = false;
            await LoadSummaryAsync(refreshLivePrices: false, cancellationToken);
        }
        else
        {
            ErrorMessage = res.Errors.FirstOrDefault()?.Message ?? "Could not record exit.";
        }
    }

    [RelayCommand]
    private void OpenStopPanel()
    {
        if (SelectedTrade is null || SelectedTrade.RemainingQuantity <= 0)
        {
            ErrorMessage = "Select an open trade to update its trailing stop-loss.";
            return;
        }

        ErrorMessage = null;
        IsExitPanelOpen = false;
        IsNewTradePanelOpen = false;
        NewStopLossText = SelectedTrade.Trade.CurrentStopLoss.ToString("F2", CultureInfo.InvariantCulture);
        IsStopPanelOpen = true;
    }

    [RelayCommand]
    private void CancelStopPanel() => IsStopPanelOpen = false;

    [RelayCommand]
    private async Task SaveTrailingStopAsync(CancellationToken cancellationToken)
    {
        if (SelectedTrade is null)
            return;

        if (!decimal.TryParse(NewStopLossText?.Replace(",", string.Empty).Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var newStop))
        {
            ErrorMessage = "Enter a valid numeric Stop-Loss price.";
            return;
        }

        ErrorMessage = null;
        var res = await _updateTrailingStopHandler.HandleAsync(
            new UpdateTrailingStopCommand(SelectedTrade.Trade.Id, newStop),
            cancellationToken);

        if (res.IsSuccess)
        {
            IsStopPanelOpen = false;
            await LoadSummaryAsync(refreshLivePrices: false, cancellationToken);
        }
        else
        {
            ErrorMessage = res.Errors.FirstOrDefault()?.Message ?? "Could not update stop-loss.";
        }
    }

    [RelayCommand]
    private void OpenNewTradePanel()
    {
        ErrorMessage = null;
        IsExitPanelOpen = false;
        IsStopPanelOpen = false;
        NewSymbolText = string.Empty;
        NewCompanyNameText = string.Empty;
        NewEntryPriceText = string.Empty;
        NewQuantityText = string.Empty;
        NewStopLossCreateText = string.Empty;
        NewNotesText = string.Empty;
        IsNewTradePanelOpen = true;
    }

    [RelayCommand]
    private void CancelNewTradePanel() => IsNewTradePanelOpen = false;

    [RelayCommand]
    private async Task SaveNewTradeAsync(CancellationToken cancellationToken)
    {
        if (!decimal.TryParse(NewEntryPriceText?.Replace(",", string.Empty).Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var entryPrice) ||
            !int.TryParse(NewQuantityText?.Replace(",", string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var qty) ||
            !decimal.TryParse(NewStopLossCreateText?.Replace(",", string.Empty).Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var stopLoss))
        {
            ErrorMessage = "Enter valid numeric values for Entry Price, Quantity, and Stop-Loss.";
            return;
        }

        var sym = NewSymbolText.Trim().ToUpperInvariant();
        var name = string.IsNullOrWhiteSpace(NewCompanyNameText) ? sym : NewCompanyNameText.Trim();

        ErrorMessage = null;
        var res = await _logTradeEntryHandler.HandleAsync(
            new LogTradeEntryCommand(
                Symbol: sym,
                CompanyName: name,
                WatchlistName: NewWatchlistName,
                TechnicalStrategy: NewTechnicalStrategy,
                EntryPrice: entryPrice,
                Quantity: qty,
                InitialStopLoss: stopLoss,
                EntryNotes: NewNotesText),
            cancellationToken);

        if (res.IsSuccess)
        {
            IsNewTradePanelOpen = false;
            await LoadSummaryAsync(refreshLivePrices: true, cancellationToken);
        }
        else
        {
            ErrorMessage = res.Errors.FirstOrDefault()?.Message ?? "Could not create trade entry.";
        }
    }

    [RelayCommand]
    private async Task DeleteSelectedTradeAsync(CancellationToken cancellationToken)
    {
        if (SelectedTrade is null)
            return;

        await _deleteTradeHandler.HandleAsync(SelectedTrade.Trade.Id, cancellationToken);
        await LoadSummaryAsync(refreshLivePrices: false, cancellationToken);
    }

    [RelayCommand]
    private async Task ExportCsvAsync(CancellationToken cancellationToken)
    {
        if (_allTrades.Count == 0)
        {
            ErrorMessage = "Log at least one trade before exporting.";
            return;
        }

        var defaultName = $"trade_journal_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
        var filePath = _fileSaveDialogService.ShowCsvSaveDialog(defaultName);
        if (string.IsNullOrWhiteSpace(filePath))
            return;

        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("TradeId,Symbol,CompanyName,WatchlistName,TechnicalStrategy,Status,EntryDateUtc,EntryPrice,Quantity,RemainingQty,InitialStopLoss,CurrentStopLoss,Target2R,Target3R,LatestPrice,RealizedPnL,UnrealizedPnL,RealizedRMultiple,EntryNotes");
            foreach (var m in _allTrades)
            {
                var t = m.Trade;
                sb.AppendLine(string.Join(",",
                    EscapeCsv(t.Id.ToString()),
                    EscapeCsv(t.Symbol),
                    EscapeCsv(t.CompanyName),
                    EscapeCsv(t.WatchlistName),
                    EscapeCsv(t.TechnicalStrategy.ToString()),
                    EscapeCsv(t.Status.ToString()),
                    EscapeCsv(t.EntryDateUtc.ToString("O", CultureInfo.InvariantCulture)),
                    t.EntryPrice.ToString("F2", CultureInfo.InvariantCulture),
                    t.Quantity.ToString(CultureInfo.InvariantCulture),
                    m.RemainingQuantity.ToString(CultureInfo.InvariantCulture),
                    t.InitialStopLoss.ToString("F2", CultureInfo.InvariantCulture),
                    t.CurrentStopLoss.ToString("F2", CultureInfo.InvariantCulture),
                    t.Target2R?.ToString("F2", CultureInfo.InvariantCulture) ?? string.Empty,
                    t.Target3R?.ToString("F2", CultureInfo.InvariantCulture) ?? string.Empty,
                    m.LatestPrice?.ToString("F2", CultureInfo.InvariantCulture) ?? string.Empty,
                    m.RealizedPnL.ToString("F2", CultureInfo.InvariantCulture),
                    m.UnrealizedPnL?.ToString("F2", CultureInfo.InvariantCulture) ?? string.Empty,
                    m.RealizedRMultiple.ToString("F2", CultureInfo.InvariantCulture),
                    EscapeCsv(t.EntryNotes ?? string.Empty)));
            }

            await File.WriteAllTextAsync(filePath, sb.ToString(), Encoding.UTF8, cancellationToken);
            StatusMessage = $"Exported {_allTrades.Count} trade(s) to {filePath}.";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Export cancelled.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed exporting trade journal CSV");
            ErrorMessage = $"Export failed: {ex.Message}";
        }
    }

    private static IReadOnlyList<(DateTime Date, double CumulativePnL)> BuildEquityCurve(IReadOnlyList<TradeMetrics> trades)
    {
        var exitLegs = trades
            .SelectMany(m => m.Trade.Exits.Select(e => (
                ExitDate: e.ExitDateUtc.LocalDateTime,
                PnL: (e.ExitPrice - m.Trade.EntryPrice) * e.Quantity - e.Charges)))
            .OrderBy(x => x.ExitDate)
            .ToList();

        if (exitLegs.Count == 0)
            return [];

        var points = new List<(DateTime Date, double CumulativePnL)>
        {
            (exitLegs[0].ExitDate.AddMinutes(-1), 0d)
        };

        var running = 0m;
        foreach (var leg in exitLegs)
        {
            running += leg.PnL;
            points.Add((leg.ExitDate, (double)running));
        }

        return points;
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }

    private static string FormatSignedCurrency(decimal value) =>
        value >= 0m ? $"+₹{value:N0}" : $"-₹{Math.Abs(value):N0}";
}

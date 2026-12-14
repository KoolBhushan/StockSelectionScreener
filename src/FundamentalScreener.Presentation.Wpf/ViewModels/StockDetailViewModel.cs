// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FundamentalScreener.Application.Features.Nse;
using FundamentalScreener.Application.Features.Screening;
using FundamentalScreener.Application.Features.Watchlist;
using FundamentalScreener.Domain.ValueObjects;

namespace FundamentalScreener.Presentation.ViewModels;

public partial class StockDetailViewModel(
    GetCompanyOverviewHandler getCompanyOverviewHandler,
    GetNseEnrichmentHandler getNseEnrichmentHandler,
    SaveToWatchlistHandler saveToWatchlistHandler) : ObservableObject
{
    [ObservableProperty]
    private StockResultDto? selectedStock;

    [ObservableProperty]
    private string? watchlistMessage;

    [ObservableProperty]
    private string activeWatchlistName = "Quality Compounder";

    [ObservableProperty]
    private string? aboutText;

    [ObservableProperty]
    private string? sectorText;

    [ObservableProperty]
    private string? sectorPeDisplay;

    [ObservableProperty]
    private decimal? debtToEquity;

    [ObservableProperty]
    private decimal? interestCoverage;

    [ObservableProperty]
    private IReadOnlyList<string> prosList = [];

    [ObservableProperty]
    private IReadOnlyList<string> consList = [];

    [ObservableProperty]
    private bool isLoadingOverview;

    [ObservableProperty]
    private bool isLoadingNse;

    [ObservableProperty]
    private string nseDeliveryPctDisplay = "NA";

    [ObservableProperty]
    private string nseVwapDisplay = "NA";

    [ObservableProperty]
    private string nseCircuitDisplay = "NA";

    [ObservableProperty]
    private string? nseTradeDateDisplay;

    [ObservableProperty]
    private bool hasNseQuoteMetrics;

    [ObservableProperty]
    private IReadOnlyList<NseAnnouncementItem> nseNewsList = [];

    [ObservableProperty]
    private string? nseStatusNote;

    // Grade badge colors
    [ObservableProperty]
    private string gradeBackground = "#334155";

    [ObservableProperty]
    private string gradeBorder = "#64748B";

    // Individual score card colors (Background + Accent Border)
    [ObservableProperty]
    private string growthCardBg = "#1E222B";
    [ObservableProperty]
    private string growthCardAccent = "#38BDF8";

    [ObservableProperty]
    private string profitabilityCardBg = "#1E222B";
    [ObservableProperty]
    private string profitabilityCardAccent = "#38BDF8";

    [ObservableProperty]
    private string valuationCardBg = "#1E222B";
    [ObservableProperty]
    private string valuationCardAccent = "#38BDF8";

    [ObservableProperty]
    private string balanceSheetCardBg = "#1E222B";
    [ObservableProperty]
    private string balanceSheetCardAccent = "#38BDF8";

    [ObservableProperty]
    private string cashFlowCardBg = "#1E222B";
    [ObservableProperty]
    private string cashFlowCardAccent = "#38BDF8";

    [ObservableProperty]
    private string governanceCardBg = "#1E222B";
    [ObservableProperty]
    private string governanceCardAccent = "#38BDF8";

    public bool HasStock => SelectedStock is not null;

    partial void OnSelectedStockChanged(StockResultDto? oldValue, StockResultDto? newValue)
    {
        OnPropertyChanged(nameof(HasStock));

        if (newValue is null)
        {
            AboutText = null;
            SectorText = null;
            SectorPeDisplay = null;
            DebtToEquity = null;
            InterestCoverage = null;
            ProsList = [];
            ConsList = [];
            return;
        }

        var isSameSymbol = oldValue is not null &&
                           oldValue.Symbol.Equals(newValue.Symbol, StringComparison.OrdinalIgnoreCase);

        if (!isSameSymbol)
        {
            AboutText = newValue.About;
            SectorText = newValue.Sector;
            SectorPeDisplay = null;
            DebtToEquity = null;
            InterestCoverage = null;
            ProsList = newValue.Pros;
            ConsList = newValue.Cons;
            WatchlistMessage = null;
            NseDeliveryPctDisplay = "NA";
            NseVwapDisplay = "NA";
            NseCircuitDisplay = "NA";
            NseTradeDateDisplay = null;
            HasNseQuoteMetrics = false;
            NseNewsList = [];
            NseStatusNote = null;
        }

        UpdateColorCoding(newValue);
    }

    private void UpdateColorCoding(StockResultDto stock)
    {
        (GradeBackground, GradeBorder) = stock.Grade switch
        {
            "A+" => ("#15803D", "#4ADE80"),
            "A" => ("#0F766E", "#2DD4BF"),
            "B+" => ("#0369A1", "#38BDF8"),
            "B" => ("#4338CA", "#818CF8"),
            "C+" => ("#B45309", "#FBBF24"),
            "C" => ("#C2410C", "#FB923C"),
            _ => ("#B91C1C", "#F87171")
        };

        (GrowthCardBg, GrowthCardAccent) = ScoreColors(stock.GrowthScore);
        (ProfitabilityCardBg, ProfitabilityCardAccent) = ScoreColors(stock.ProfitabilityScore);
        (ValuationCardBg, ValuationCardAccent) = ScoreColors(stock.ValuationScore);
        (BalanceSheetCardBg, BalanceSheetCardAccent) = ScoreColors(stock.BalanceSheetScore);
        (CashFlowCardBg, CashFlowCardAccent) = ScoreColors(stock.CashFlowScore);
        (GovernanceCardBg, GovernanceCardAccent) = ScoreColors(stock.GovernanceScore);
    }

    private static (string Background, string Accent) ScoreColors(decimal score) => score switch
    {
        >= 80m => ("#122D24", "#22C55E"),
        >= 60m => ("#13263A", "#38BDF8"),
        >= 45m => ("#2E2312", "#F59E0B"),
        _ => ("#2F161B", "#EF4444")
    };

    [RelayCommand]
    private async Task AddToWatchlistAsync(CancellationToken cancellationToken)
    {
        if (SelectedStock is null)
            return;

        var watchlistName = string.IsNullOrWhiteSpace(ActiveWatchlistName)
            ? "Quality Compounder"
            : ActiveWatchlistName;

        var result = await saveToWatchlistHandler.HandleAsync(
            new SaveToWatchlistCommand(
                SelectedStock.Symbol,
                SelectedStock.Name,
                SelectedStock.CompositeScore,
                SelectedStock.Grade,
                watchlistName),
            cancellationToken);

        WatchlistMessage = result.IsSuccess
            ? $"Saved {SelectedStock.Name} ({SelectedStock.Symbol}) to '{watchlistName}' watchlist."
            : result.Errors.FirstOrDefault()?.Message;
    }

    [RelayCommand]
    public async Task LoadOverviewAsync(CancellationToken cancellationToken)
    {
        if (SelectedStock is null || IsLoadingOverview)
            return;

        var symbol = SelectedStock.Symbol;
        var name = SelectedStock.Name;

        if (NseNewsList.Count == 0 && NseDeliveryPctDisplay == "NA" && !IsLoadingNse)
        {
            _ = LoadNseAsync(symbol, cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(AboutText) && SelectedStock.IsEnriched && SelectedStock.GrowthScore > 0m)
            return;

        try
        {
            IsLoadingOverview = true;
            var result = await getCompanyOverviewHandler.HandleAsync(
                new GetCompanyOverviewQuery(symbol, name),
                cancellationToken);

            if (result.IsSuccess && result.Value is not null)
            {
                if (result.Value.ScoredDto is { } refreshed)
                {
                    SelectedStock = refreshed with
                    {
                        Rank = SelectedStock.Rank > 0 ? SelectedStock.Rank : refreshed.Rank,
                        CurrentPrice = refreshed.CurrentPrice ?? SelectedStock.CurrentPrice,
                        MarketCapCr = refreshed.MarketCapCr ?? SelectedStock.MarketCapCr,
                        PriceToEarnings = refreshed.PriceToEarnings ?? SelectedStock.PriceToEarnings,
                        PriceToBook = refreshed.PriceToBook ?? SelectedStock.PriceToBook,
                        DividendYieldPct = refreshed.DividendYieldPct ?? SelectedStock.DividendYieldPct,
                        ReturnOnEquityPct = refreshed.ReturnOnEquityPct ?? SelectedStock.ReturnOnEquityPct,
                        ReturnOnCapitalEmployedPct = refreshed.ReturnOnCapitalEmployedPct ?? SelectedStock.ReturnOnCapitalEmployedPct,
                        SalesGrowth5YrPct = refreshed.SalesGrowth5YrPct ?? SelectedStock.SalesGrowth5YrPct,
                        ProfitGrowth5YrPct = refreshed.ProfitGrowth5YrPct ?? SelectedStock.ProfitGrowth5YrPct,
                        DebtCr = refreshed.DebtCr ?? SelectedStock.DebtCr,
                        CfoToPat5Yr = refreshed.CfoToPat5Yr ?? SelectedStock.CfoToPat5Yr,
                        PromoterHoldingPct = refreshed.PromoterHoldingPct ?? SelectedStock.PromoterHoldingPct,
                        PledgedPct = refreshed.PledgedPct ?? SelectedStock.PledgedPct,
                        LatestQuarterPatCr = refreshed.LatestQuarterPatCr ?? SelectedStock.LatestQuarterPatCr
                    };
                }

                AboutText = result.Value.Enrichment.About ?? "No company description available on Screener.in.";
                SectorText = result.Value.Enrichment.Sector;
                if (result.Value.Enrichment.SectorPe is > 0m)
                {
                    SectorPeDisplay = $"{result.Value.Enrichment.SectorPe.Value:F1}";
                }
                else if (string.IsNullOrWhiteSpace(SectorPeDisplay))
                {
                    SectorPeDisplay = "-";
                }
                DebtToEquity = result.Value.Enrichment.Metrics?.DebtToEquity;
                InterestCoverage = result.Value.Enrichment.Metrics?.InterestCoverage;

                if (ProsList.Count == 0 && result.Value.Enrichment.Pros.Count > 0)
                    ProsList = result.Value.Enrichment.Pros;

                if (ConsList.Count == 0 && result.Value.Enrichment.Cons.Count > 0)
                    ConsList = result.Value.Enrichment.Cons;
            }
        }
        catch (OperationCanceledException)
        {
            // Ignore cancellation when navigating away.
        }
        finally
        {
            IsLoadingOverview = false;
        }
    }

    private async Task LoadNseAsync(string symbol, CancellationToken cancellationToken)
    {
        try
        {
            IsLoadingNse = true;
            NseStatusNote = null;
            var nseResult = await getNseEnrichmentHandler.HandleAsync(symbol, cancellationToken);

            if (SelectedStock is null || !SelectedStock.Symbol.Equals(symbol, StringComparison.OrdinalIgnoreCase))
                return;

            if (nseResult.IsSuccess && nseResult.Value is { } nse)
            {
                NseDeliveryPctDisplay = nse.DeliveryPct.HasValue ? $"{nse.DeliveryPct.Value:F1}%" : "NA";
                NseVwapDisplay = nse.Vwap.HasValue ? $"₹{nse.Vwap.Value:N1}" : "NA";
                NseCircuitDisplay = nse.LowerCircuit.HasValue && nse.UpperCircuit.HasValue
                    ? $"₹{nse.LowerCircuit.Value:N0} / ₹{nse.UpperCircuit.Value:N0} (±{nse.BandPct:0}%)"
                    : (nse.IsDynamicBand ? "Dynamic (F&O)" : "NA");
                NseTradeDateDisplay = nse.TradeDate.HasValue
                    ? $"NSE EOD: {nse.TradeDate.Value:dd-MMM-yyyy}"
                    : null;
                HasNseQuoteMetrics = nse.DeliveryPct.HasValue
                    || nse.Vwap.HasValue
                    || nse.IsDynamicBand
                    || (nse.LowerCircuit.HasValue && nse.UpperCircuit.HasValue);
                NseNewsList = nse.NewsAndAnnouncements;
                if (NseNewsList.Count == 0)
                    NseStatusNote = "No recent corporate announcements found on NSE for this symbol.";

                if ((string.IsNullOrWhiteSpace(SectorPeDisplay) || SectorPeDisplay == "-") && nse.SectorPe is > 0m)
                {
                    SectorPeDisplay = $"{nse.SectorPe.Value:F1}";
                }

                if ((SelectedStock.PriceToEarnings is null && nse.StockPe is > 0m) ||
                    (SelectedStock.MarketCapCr is null && nse.MarketCapCr is > 0m) ||
                    (SelectedStock.CurrentPrice is null && nse.LastPrice is > 0m))
                {
                    SelectedStock = SelectedStock with
                    {
                        PriceToEarnings = SelectedStock.PriceToEarnings ?? nse.StockPe,
                        MarketCapCr = SelectedStock.MarketCapCr ?? nse.MarketCapCr,
                        CurrentPrice = SelectedStock.CurrentPrice ?? nse.LastPrice
                    };
                }
            }
            else
            {
                NseStatusNote = nseResult.Errors.FirstOrDefault()?.Message ?? "NSE data unavailable right now.";
            }
        }
        catch (OperationCanceledException)
        {
            // Ignore cancellation
        }
        catch
        {
            NseStatusNote = "Could not load NSE data right now.";
        }
        finally
        {
            IsLoadingNse = false;
        }
    }
}

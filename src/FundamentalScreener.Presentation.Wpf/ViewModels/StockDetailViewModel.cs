// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FundamentalScreener.Application.Features.Screening;
using FundamentalScreener.Application.Features.Watchlist;

namespace FundamentalScreener.Presentation.ViewModels;

public partial class StockDetailViewModel(
    GetCompanyOverviewHandler getCompanyOverviewHandler,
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
    private IReadOnlyList<string> prosList = [];

    [ObservableProperty]
    private IReadOnlyList<string> consList = [];

    [ObservableProperty]
    private bool isLoadingOverview;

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

    partial void OnSelectedStockChanged(StockResultDto? value)
    {
        OnPropertyChanged(nameof(HasStock));

        if (value is null)
        {
            AboutText = null;
            SectorText = null;
            ProsList = [];
            ConsList = [];
            return;
        }

        AboutText = value.About;
        SectorText = value.Sector;
        ProsList = value.Pros;
        ConsList = value.Cons;
        WatchlistMessage = null;
        UpdateColorCoding(value);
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

        if (!string.IsNullOrWhiteSpace(AboutText) && SelectedStock.IsEnriched && SelectedStock.GrowthScore > 0m)
            return;

        try
        {
            IsLoadingOverview = true;
            var result = await getCompanyOverviewHandler.HandleAsync(
                new GetCompanyOverviewQuery(SelectedStock.Symbol, SelectedStock.Name),
                cancellationToken);

            if (result.IsSuccess && result.Value is not null)
            {
                if (result.Value.ScoredDto is { } refreshed)
                {
                    SelectedStock = refreshed with
                    {
                        Rank = SelectedStock.Rank > 0 ? SelectedStock.Rank : refreshed.Rank
                    };
                }

                AboutText = result.Value.Enrichment.About ?? "No company description available on Screener.in.";
                SectorText = result.Value.Enrichment.Sector;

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
}

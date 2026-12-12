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
    private string? aboutText;

    [ObservableProperty]
    private string? sectorText;

    [ObservableProperty]
    private IReadOnlyList<string> prosList = [];

    [ObservableProperty]
    private IReadOnlyList<string> consList = [];

    [ObservableProperty]
    private bool isLoadingOverview;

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
    }

    [RelayCommand]
    private async Task AddToWatchlistAsync(CancellationToken cancellationToken)
    {
        if (SelectedStock is null)
            return;

        var result = await saveToWatchlistHandler.HandleAsync(
            new SaveToWatchlistCommand(
                SelectedStock.Symbol,
                SelectedStock.Name,
                SelectedStock.CompositeScore,
                SelectedStock.Grade),
            cancellationToken);

        WatchlistMessage = result.IsSuccess
            ? $"Saved {SelectedStock.Name} ({SelectedStock.Symbol}) to Watchlist."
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

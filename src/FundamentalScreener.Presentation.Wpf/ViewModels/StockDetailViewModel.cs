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

        if (!string.IsNullOrWhiteSpace(AboutText))
            return;

        try
        {
            IsLoadingOverview = true;
            var result = await getCompanyOverviewHandler.HandleAsync(
                new GetCompanyOverviewQuery(SelectedStock.Symbol),
                cancellationToken);

            if (result.IsSuccess && result.Value is not null)
            {
                AboutText = result.Value.About ?? "No company description available on Screener.in.";
                SectorText = result.Value.Sector;

                if (ProsList.Count == 0 && result.Value.Pros.Count > 0)
                    ProsList = result.Value.Pros;

                if (ConsList.Count == 0 && result.Value.Cons.Count > 0)
                    ConsList = result.Value.Cons;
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

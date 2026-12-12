// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using CommunityToolkit.Mvvm.ComponentModel;

namespace FundamentalScreener.Presentation.ViewModels;

public partial class StockDetailViewModel : ObservableObject
{
    [ObservableProperty]
    private Application.Features.Screening.StockResultDto? selectedStock;

    public bool HasStock => SelectedStock is not null;

    partial void OnSelectedStockChanged(Application.Features.Screening.StockResultDto? value)
    {
        OnPropertyChanged(nameof(HasStock));
    }
}

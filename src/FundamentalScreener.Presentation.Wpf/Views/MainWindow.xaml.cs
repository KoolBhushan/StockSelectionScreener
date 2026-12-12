// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Presentation.ViewModels;
using Wpf.Ui.Abstractions;
using Wpf.Ui.Controls;

namespace FundamentalScreener.Presentation.Views;

public partial class MainWindow : FluentWindow
{
    public MainWindow(
        MainWindowViewModel viewModel,
        INavigationViewPageProvider pageProvider)
    {
        DataContext = viewModel;
        InitializeComponent();

        RootNavigation.SetPageProviderService(pageProvider);
        Loaded += (_, _) => RootNavigation.Navigate(typeof(ScreenerPage));
    }

    public void NavigateToStockDetails()
    {
        RootNavigation.Navigate(typeof(StockDetailPage));
    }

    public void NavigateToScreener()
    {
        RootNavigation.Navigate(typeof(ScreenerPage));
    }
}

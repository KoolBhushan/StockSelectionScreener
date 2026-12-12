// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FundamentalScreener.Presentation.ViewModels;

namespace FundamentalScreener.Presentation.Views;

public partial class TechnicalAnalysisPage : Page
{
    private readonly TechnicalAnalysisViewModel _viewModel;

    public TechnicalAnalysisPage(TechnicalAnalysisViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        Loaded += async (_, _) => await viewModel.InitializeCommand.ExecuteAsync(null);
    }

    private void WatchlistGrid_OnMouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (!_viewModel.PrepareStockDetailsForSelected())
            return;

        if (Window.GetWindow(this) is MainWindow mainWindow)
        {
            mainWindow.NavigateToStockDetails();
        }
    }
}

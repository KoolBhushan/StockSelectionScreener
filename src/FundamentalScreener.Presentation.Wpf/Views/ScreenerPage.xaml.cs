// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FundamentalScreener.Presentation.ViewModels;

namespace FundamentalScreener.Presentation.Views;

public partial class ScreenerPage : Page
{
    private readonly ScreenerViewModel _viewModel;

    public ScreenerPage(ScreenerViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            await _viewModel.LoadTooltipsCommand.ExecuteAsync(null);
            await _viewModel.LoadCustomPresetsCommand.ExecuteAsync(null);
        };
    }

    private void ViewDetailsButton_OnClick(object sender, RoutedEventArgs e)
    {
        NavigateToDetailsIfSelected();
    }

    private void ResultsGrid_OnMouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        NavigateToDetailsIfSelected();
    }

    private void NavigateToDetailsIfSelected()
    {
        if (_viewModel.SelectedStock is null)
            return;

        if (Window.GetWindow(this) is MainWindow mainWindow)
        {
            mainWindow.NavigateToStockDetails();
        }
    }
}

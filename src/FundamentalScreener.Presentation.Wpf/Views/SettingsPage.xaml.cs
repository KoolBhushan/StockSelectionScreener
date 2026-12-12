// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Controls;
using FundamentalScreener.Presentation.ViewModels;

namespace FundamentalScreener.Presentation.Views;

public partial class SettingsPage : Page
{
    private readonly SettingsViewModel _viewModel;

    public SettingsPage(SettingsViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();

        if (!string.IsNullOrEmpty(_viewModel.Screener.Password))
        {
            ScreenerPasswordBox.Password = _viewModel.Screener.Password;
        }
    }

    private void ScreenerPasswordBox_OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (sender is Wpf.Ui.Controls.PasswordBox passwordBox)
        {
            _viewModel.Screener.Password = passwordBox.Password;
        }
    }
}

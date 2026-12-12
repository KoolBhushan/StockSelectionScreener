// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Controls;
using FundamentalScreener.Presentation.ViewModels;

namespace FundamentalScreener.Presentation.Views;

public partial class SettingsPage : Page
{
    private readonly ScreenerViewModel _viewModel;

    public SettingsPage(ScreenerViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();

        if (!string.IsNullOrEmpty(_viewModel.Password))
        {
            ScreenerPasswordBox.Password = _viewModel.Password;
        }
    }

    private void ScreenerPasswordBox_OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (sender is Wpf.Ui.Controls.PasswordBox passwordBox)
        {
            _viewModel.Password = passwordBox.Password;
        }
    }
}

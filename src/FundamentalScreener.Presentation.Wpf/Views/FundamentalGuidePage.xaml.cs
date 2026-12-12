// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Windows.Controls;
using FundamentalScreener.Presentation.ViewModels;

namespace FundamentalScreener.Presentation.Views;

public partial class FundamentalGuidePage : Page
{
    public FundamentalGuidePage(FundamentalGuideViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
    }
}

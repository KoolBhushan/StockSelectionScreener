// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using FundamentalScreener.Presentation.Services;
using FundamentalScreener.Presentation.ViewModels;

namespace FundamentalScreener.Presentation.Views;

public partial class MarkdownGuideControl : UserControl
{
    public MarkdownGuideControl()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += OnLoaded;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is INotifyPropertyChanged oldVm)
            oldVm.PropertyChanged -= OnViewModelPropertyChanged;

        if (e.NewValue is INotifyPropertyChanged newVm)
            newVm.PropertyChanged += OnViewModelPropertyChanged;

        RenderMarkdown();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is GuideViewModelBase vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(GuideViewModelBase.MarkdownContent))
        {
            RenderMarkdown();
        }
    }

    private void RenderMarkdown()
    {
        if (DataContext is GuideViewModelBase vm && !string.IsNullOrEmpty(vm.MarkdownContent))
        {
            MarkdownViewer.Document = MarkdownFlowDocumentBuilder.Build(vm.MarkdownContent);
        }
    }
}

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
    private IReadOnlyList<GuideTocItem> _allTocItems = [];
    private bool _isTocVisible = true;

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
        if (DataContext is not GuideViewModelBase vm || string.IsNullOrEmpty(vm.MarkdownContent))
            return;

        var (doc, toc) = MarkdownFlowDocumentBuilder.BuildWithToc(vm.MarkdownContent);
        MarkdownViewer.Document = doc;
        _allTocItems = toc;
        ApplyTocFilter();
        PageScrollViewer.ScrollToTop();
    }

    private void ApplyTocFilter()
    {
        var filter = TocFilterBox.Text?.Trim();
        TocListBox.ItemsSource = string.IsNullOrWhiteSpace(filter)
            ? _allTocItems
            : _allTocItems
                .Where(i => i.Title.Contains(filter, StringComparison.OrdinalIgnoreCase))
                .ToList();
    }

    private void TocFilterBox_OnTextChanged(object sender, TextChangedEventArgs e) => ApplyTocFilter();

    private void TocListBox_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (TocListBox.SelectedItem is GuideTocItem item)
        {
            item.TargetBlock.BringIntoView();
        }
    }

    private void ToggleTocButton_OnClick(object sender, RoutedEventArgs e)
    {
        _isTocVisible = !_isTocVisible;
        TocPanel.Visibility = _isTocVisible ? Visibility.Visible : Visibility.Collapsed;
        TocColumn.Width = _isTocVisible ? new GridLength(265) : new GridLength(0);
        TocSpacerColumn.Width = _isTocVisible ? new GridLength(12) : new GridLength(0);
        ToggleTocButton.Content = _isTocVisible ? "Hide Contents" : "Show Contents";
    }
}

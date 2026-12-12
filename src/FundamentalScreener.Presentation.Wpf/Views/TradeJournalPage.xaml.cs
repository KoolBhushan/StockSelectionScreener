// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows.Controls;
using FundamentalScreener.Presentation.ViewModels;
using ScottPlot;

namespace FundamentalScreener.Presentation.Views;

public partial class TradeJournalPage : Page
{
    private readonly TradeJournalViewModel _viewModel;

    public TradeJournalPage(TradeJournalViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        Loaded += async (_, _) =>
        {
            await viewModel.InitializeCommand.ExecuteAsync(null);
            RenderEquityCurve();
        };
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TradeJournalViewModel.Summary))
            RenderEquityCurve();
    }

    private void RenderEquityCurve()
    {
        var plot = EquityPlot.Plot;
        plot.Clear();
        ApplyDarkTheme(plot);

        var points = _viewModel.EquityCurvePoints;
        if (points.Count >= 2)
        {
            var xs = points.Select(p => p.Date.ToOADate()).ToArray();
            var ys = points.Select(p => p.CumulativePnL).ToArray();
            var lineHex = ys[^1] >= 0 ? "#22C55E" : "#F87171";

            var scatter = plot.Add.ScatterLine(xs, ys, Color.FromHex(lineHex));
            scatter.LineWidth = 2.2f;

            var zeroLine = plot.Add.HorizontalLine(0);
            zeroLine.Color = Color.FromHex("#64748B");
            zeroLine.LinePattern = LinePattern.Dashed;
            zeroLine.LineWidth = 1f;

            plot.Axes.DateTimeTicksBottom();
            plot.Axes.AutoScale();
        }
        else
        {
            plot.Title("Record exits to plot realized P&L curve", size: 12);
        }

        ApplyAxisTextColor(plot);
        EquityPlot.Refresh();
    }

    private static void ApplyDarkTheme(Plot plot)
    {
        plot.FigureBackground.Color = Color.FromHex("#1B1E26");
        plot.DataBackground.Color = Color.FromHex("#14171D");
        plot.Grid.MajorLineColor = Color.FromHex("#262B36");
    }

    private static void ApplyAxisTextColor(Plot plot)
    {
        var labelColor = Color.FromHex("#F1F5F9");
        plot.Axes.Color(labelColor);
        plot.Axes.Left.TickLabelStyle.ForeColor = labelColor;
        plot.Axes.Bottom.TickLabelStyle.ForeColor = labelColor;
    }
}

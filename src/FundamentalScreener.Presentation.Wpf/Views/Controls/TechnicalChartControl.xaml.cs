// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Controls;
using FundamentalScreener.Application.Features.Technicals;
using FundamentalScreener.Domain.ValueObjects;
using FundamentalScreener.Presentation.Services;
using ScottPlot;
using Serilog;

namespace FundamentalScreener.Presentation.Views.Controls;

public partial class TechnicalChartControl : UserControl
{
    public static readonly DependencyProperty StockResultProperty = DependencyProperty.Register(
        nameof(StockResult),
        typeof(TechnicalResultDto),
        typeof(TechnicalChartControl),
        new PropertyMetadata(null, OnChartDataChanged));

    public static readonly DependencyProperty ActiveEvaluationProperty = DependencyProperty.Register(
        nameof(ActiveEvaluation),
        typeof(TechnicalStrategyEvaluation),
        typeof(TechnicalChartControl),
        new PropertyMetadata(null, OnChartDataChanged));

    public static readonly DependencyProperty PreferencesProperty = DependencyProperty.Register(
        nameof(Preferences),
        typeof(TechnicalPreferencesService),
        typeof(TechnicalChartControl),
        new PropertyMetadata(null, OnPreferencesChanged));

    private int _visibleBars = 126; // Default 6M view
    private bool _suppressSave;

    public TechnicalPreferencesService? Preferences
    {
        get => (TechnicalPreferencesService?)GetValue(PreferencesProperty);
        set => SetValue(PreferencesProperty, value);
    }

    public TechnicalResultDto? StockResult
    {
        get => (TechnicalResultDto?)GetValue(StockResultProperty);
        set => SetValue(StockResultProperty, value);
    }

    public TechnicalStrategyEvaluation? ActiveEvaluation
    {
        get => (TechnicalStrategyEvaluation?)GetValue(ActiveEvaluationProperty);
        set => SetValue(ActiveEvaluationProperty, value);
    }

    public TechnicalChartControl()
    {
        InitializeComponent();
        Loaded += (_, _) => RenderCharts();
    }

    private static void OnChartDataChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TechnicalChartControl control)
            control.RenderCharts();
    }

    private static void OnPreferencesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TechnicalChartControl control)
            control.ApplySavedPreferences();
    }

    private void ApplySavedPreferences()
    {
        var prefs = Preferences?.Current;
        if (prefs is null)
            return;

        _suppressSave = true;
        try
        {
            _visibleBars = prefs.VisibleBars > 0 ? prefs.VisibleBars : 126;
            ShowEma20Box.IsChecked = prefs.ShowEma20;
            ShowSma50Box.IsChecked = prefs.ShowSma50;
            ShowSma200Box.IsChecked = prefs.ShowSma200;
            ShowBbBox.IsChecked = prefs.ShowBollinger;
            ShowFibBox.IsChecked = prefs.ShowFibonacci;
            ShowLevelsBox.IsChecked = prefs.ShowLevels;
            Show52WBox.IsChecked = prefs.Show52WHighLow;
            if (prefs.LowerPanelIndex >= 0 && prefs.LowerPanelIndex < LowerPanelSelector.Items.Count)
                LowerPanelSelector.SelectedIndex = prefs.LowerPanelIndex;
        }
        finally
        {
            _suppressSave = false;
        }

        RenderCharts();
    }

    private void PersistChartState()
    {
        if (_suppressSave || !IsLoaded)
            return;

        Preferences?.UpdateChartState(
            _visibleBars,
            ShowEma20Box.IsChecked == true,
            ShowSma50Box.IsChecked == true,
            ShowSma200Box.IsChecked == true,
            ShowBbBox.IsChecked == true,
            ShowFibBox.IsChecked == true,
            ShowLevelsBox.IsChecked == true,
            Show52WBox.IsChecked == true,
            LowerPanelSelector.SelectedIndex);
    }

    private void RangeButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && int.TryParse(fe.Tag?.ToString(), out var bars))
        {
            _visibleBars = bars;
            PersistChartState();
            RenderCharts();
        }
    }

    private void OverlayChanged(object sender, RoutedEventArgs e)
    {
        PersistChartState();
        RenderCharts();
    }

    private void LowerPanelSelector_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded)
        {
            PersistChartState();
            RenderCharts();
        }
    }

    private void RenderCharts()
    {
        if (!IsLoaded)
            return;

        try
        {
            PricePlot.Plot.Clear();
            OscillatorPlot.Plot.Clear();

        ApplyDarkTheme(PricePlot.Plot);
        ApplyDarkTheme(OscillatorPlot.Plot);

        var stock = StockResult;
        if (stock is null || stock.Bars.Count == 0)
        {
            PricePlot.Refresh();
            OscillatorPlot.Refresh();
            return;
        }

        var total = stock.Bars.Count;
        var count = Math.Min(_visibleBars, total);
        var startIdx = total - count;

        var sliceBars = stock.Bars.Skip(startIdx).ToList();
        var dates = sliceBars.Select(b => b.Date.ToDateTime(TimeOnly.MinValue).ToOADate()).ToArray();

        // 1. Price Candlesticks
        var ohlcs = sliceBars
            .Select(b => new OHLC(
                (double)b.Open,
                (double)b.High,
                (double)b.Low,
                (double)b.Close,
                b.Date.ToDateTime(TimeOnly.MinValue),
                TimeSpan.FromDays(1)))
            .ToList();

        var candles = PricePlot.Plot.Add.Candlestick(ohlcs);
        candles.RisingColor = Color.FromHex("#22C55E");
        candles.FallingColor = Color.FromHex("#EF4444");

        var ind = stock.Indicators;

        // 2. Overlays
        if (ShowEma20Box.IsChecked == true)
            PlotNullableSeries(PricePlot.Plot, dates, ind.Ema20Series, startIdx, "#38BDF8", 1.8f, "20 EMA");

        if (ShowSma50Box.IsChecked == true)
            PlotNullableSeries(PricePlot.Plot, dates, ind.Sma50Series, startIdx, "#F59E0B", 1.8f, "50 SMA");

        if (ShowSma200Box.IsChecked == true)
            PlotNullableSeries(PricePlot.Plot, dates, ind.Sma200Series, startIdx, "#C084FC", 2.0f, "200 SMA");

        if (ShowBbBox.IsChecked == true)
        {
            PlotNullableSeries(PricePlot.Plot, dates, ind.BollingerUpperSeries, startIdx, "#64748B", 1.1f, "BB Upper");
            PlotNullableSeries(PricePlot.Plot, dates, ind.BollingerLowerSeries, startIdx, "#64748B", 1.1f, "BB Lower");
        }

        var showFib = ShowFibBox.IsChecked == true ||
                      ActiveEvaluation?.StrategyType == Domain.Enums.TechnicalStrategyType.SwingFibonacciGoldenZone;
        if (showFib && ind.Fib382.HasValue && ind.Fib500.HasValue && ind.Fib618.HasValue)
        {
            AddFibLine(PricePlot.Plot, (double)ind.Fib382.Value, "#38BDF8", $"Fib 38.2% ₹{ind.Fib382.Value:N0}");
            AddFibLine(PricePlot.Plot, (double)ind.Fib500.Value, "#F59E0B", $"Fib 50.0% ₹{ind.Fib500.Value:N0}");
            AddFibLine(PricePlot.Plot, (double)ind.Fib618.Value, "#EC4899", $"Fib 61.8% ₹{ind.Fib618.Value:N0}");
        }

        if (ShowLevelsBox.IsChecked == true && ActiveEvaluation is { } eval)
        {
            if (eval.SuggestedStopLoss.HasValue)
            {
                var stopLine = PricePlot.Plot.Add.HorizontalLine((double)eval.SuggestedStopLoss.Value);
                stopLine.Color = Color.FromHex("#EF4444");
                stopLine.LinePattern = LinePattern.Dashed;
                stopLine.LineWidth = 1.5f;
                stopLine.LegendText = $"Stop ₹{eval.SuggestedStopLoss.Value:N1}";
            }

            if (eval.Target2R.HasValue)
            {
                var t2 = PricePlot.Plot.Add.HorizontalLine((double)eval.Target2R.Value);
                t2.Color = Color.FromHex("#22C55E");
                t2.LinePattern = LinePattern.Dotted;
                t2.LineWidth = 1.5f;
                t2.LegendText = $"2R ₹{eval.Target2R.Value:N1}";
            }
        }

        if (Show52WBox.IsChecked == true)
        {
            if (ind.High52Week.HasValue)
            {
                var hi = PricePlot.Plot.Add.HorizontalLine((double)ind.High52Week.Value);
                hi.Color = Color.FromHex("#FBBF24");
                hi.LinePattern = LinePattern.DenselyDashed;
                hi.LineWidth = 1.4f;
                hi.LegendText = $"52W High ₹{ind.High52Week.Value:N1}";
            }

            if (ind.Low52Week.HasValue)
            {
                var lo = PricePlot.Plot.Add.HorizontalLine((double)ind.Low52Week.Value);
                lo.Color = Color.FromHex("#38BDF8");
                lo.LinePattern = LinePattern.DenselyDashed;
                lo.LineWidth = 1.4f;
                lo.LegendText = $"52W Low ₹{ind.Low52Week.Value:N1}";
            }
        }

        PricePlot.Plot.Axes.DateTimeTicksBottom();
        PricePlot.Plot.ShowLegend(Alignment.UpperLeft);
        PricePlot.Plot.Axes.AutoScale();
        ApplyAxisTextColor(PricePlot.Plot);

        // 3. Lower Panel (RSI / MACD / Volume)
        var mode = LowerPanelSelector.SelectedIndex;
        if (mode == 0)
        {
            PlotNullableSeries(OscillatorPlot.Plot, dates, ind.Rsi14Series, startIdx, "#A78BFA", 1.8f, "RSI (14)");
            AddRefLine(OscillatorPlot.Plot, 70, "#EF4444");
            AddRefLine(OscillatorPlot.Plot, 50, "#64748B");
            AddRefLine(OscillatorPlot.Plot, 40, "#38BDF8");
            AddRefLine(OscillatorPlot.Plot, 30, "#22C55E");
            OscillatorPlot.Plot.Axes.DateTimeTicksBottom();
            OscillatorPlot.Plot.Axes.AutoScale();
            OscillatorPlot.Plot.Axes.SetLimitsY(0, 100);
        }
        else if (mode == 1)
        {
            PlotNullableSeries(OscillatorPlot.Plot, dates, ind.MacdLineSeries, startIdx, "#38BDF8", 1.6f, "MACD");
            PlotNullableSeries(OscillatorPlot.Plot, dates, ind.MacdSignalSeries, startIdx, "#F59E0B", 1.6f, "Signal");
            AddRefLine(OscillatorPlot.Plot, 0, "#64748B");
            OscillatorPlot.Plot.Axes.DateTimeTicksBottom();
            OscillatorPlot.Plot.ShowLegend(Alignment.UpperLeft);
            OscillatorPlot.Plot.Axes.AutoScale();
        }
        else
        {
            var volBars = new List<Bar>(sliceBars.Count);
            for (var i = 0; i < sliceBars.Count; i++)
            {
                var b = sliceBars[i];
                var c = b.Close >= b.Open ? Color.FromHex("#22C55E") : Color.FromHex("#EF4444");
                volBars.Add(new Bar { Position = dates[i], Value = b.Volume, FillColor = c });
            }

            var barPlot = OscillatorPlot.Plot.Add.Bars(volBars);
            barPlot.LegendText = "Volume";
            PlotNullableSeries(OscillatorPlot.Plot, dates, ind.VolumeMa20Series, startIdx, "#F59E0B", 1.5f, "20D Avg");
            OscillatorPlot.Plot.Axes.DateTimeTicksBottom();
            OscillatorPlot.Plot.Axes.AutoScale();
        }

        ApplyAxisTextColor(OscillatorPlot.Plot);

        PricePlot.Refresh();
        OscillatorPlot.Refresh();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to render ScottPlot technical chart.");
        }
    }

    private static void PlotNullableSeries(
        Plot plot,
        double[] dates,
        IReadOnlyList<decimal?> fullSeries,
        int startIdx,
        string hexColor,
        float lineWidth,
        string legend)
    {
        var xs = new List<double>();
        var ys = new List<double>();

        for (var i = 0; i < dates.Length && (startIdx + i) < fullSeries.Count; i++)
        {
            var val = fullSeries[startIdx + i];
            if (val.HasValue)
            {
                xs.Add(dates[i]);
                ys.Add((double)val.Value);
            }
        }

        if (xs.Count < 2)
            return;

        var scatter = plot.Add.ScatterLine(xs.ToArray(), ys.ToArray(), Color.FromHex(hexColor));
        scatter.LineWidth = lineWidth;
        scatter.LegendText = legend;
    }

    private static void AddRefLine(Plot plot, double y, string hexColor)
    {
        var line = plot.Add.HorizontalLine(y);
        line.Color = Color.FromHex(hexColor);
        line.LinePattern = LinePattern.Dashed;
        line.LineWidth = 1.0f;
    }

    private static void AddFibLine(Plot plot, double y, string hexColor, string legend)
    {
        var line = plot.Add.HorizontalLine(y);
        line.Color = Color.FromHex(hexColor);
        line.LinePattern = LinePattern.DenselyDashed;
        line.LineWidth = 1.2f;
        line.LegendText = legend;
    }

    private static void ApplyDarkTheme(Plot plot)
    {
        plot.FigureBackground.Color = Color.FromHex("#1B1E26");
        plot.DataBackground.Color = Color.FromHex("#14171D");
        plot.Axes.Color(Color.FromHex("#F1F5F9"));
        plot.Grid.MajorLineColor = Color.FromHex("#262B36");
        plot.Legend.BackgroundColor = Color.FromHex("#1E222B");
        plot.Legend.FontColor = Color.FromHex("#F1F5F9");
    }

    private static void ApplyAxisTextColor(Plot plot)
    {
        var labelColor = Color.FromHex("#F1F5F9");
        plot.Axes.Color(labelColor);
        plot.Axes.Left.TickLabelStyle.ForeColor = labelColor;
        plot.Axes.Bottom.TickLabelStyle.ForeColor = labelColor;
    }
}

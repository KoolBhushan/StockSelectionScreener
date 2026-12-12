// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using FundamentalScreener.Domain.ValueObjects;

namespace FundamentalScreener.Presentation.Converters;

/// <summary>
/// Converts a <see cref="TradeMetrics"/> row into a horizontal dark-theme gradient brush
/// highlighting stop-loss breaches, profitable trades, and losing trades.
/// </summary>
public sealed class TradeRowBrushConverter : IValueConverter
{
    private static readonly Brush StopAlertBrush = CreateGradient("#4B1922", "#32161C", "#1B1E24");
    private static readonly Brush ProfitBrush = CreateGradient("#14422D", "#102C26", "#1B1E24");
    private static readonly Brush LossBrush = CreateGradient("#381920", "#27171B", "#1B1E24");
    private static readonly Brush NeutralBrush = CreateGradient("#1F2633", "#1A202B", "#161A22");

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not TradeMetrics metrics)
            return NeutralBrush;

        if (metrics.IsStopLossHit)
            return StopAlertBrush;

        var totalPnL = metrics.RealizedPnL + (metrics.UnrealizedPnL ?? 0m);
        return totalPnL switch
        {
            > 0m => ProfitBrush,
            < 0m => LossBrush,
            _ => NeutralBrush
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();

    private static LinearGradientBrush CreateGradient(string startHex, string midHex, string endHex)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 0)
        };
        brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(startHex), 0.0));
        brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(midHex), 0.45));
        brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(endHex), 1.0));
        brush.Freeze();
        return brush;
    }
}

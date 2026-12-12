// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace FundamentalScreener.Presentation.Converters;

/// <summary>
/// Converts a stock's composite fundamental score (0–100) into a horizontal
/// dark-theme <see cref="LinearGradientBrush"/> for DataGrid row highlighting.
/// </summary>
public sealed class ScoreToGradientBrushConverter : IValueConverter
{
    private static readonly Brush NeutralBrush = CreateGradient("#1F2633", "#1A202B", "#161A22");
    private static readonly Brush EliteBrush = CreateGradient("#14422D", "#102C26", "#1B1E24");
    private static readonly Brush StrongBrush = CreateGradient("#103842", "#122736", "#1B1E24");
    private static readonly Brush GoodBrush = CreateGradient("#132D4A", "#152338", "#1B1E24");
    private static readonly Brush AverageBrush = CreateGradient("#25224A", "#1E1E36", "#1B1E24");
    private static readonly Brush FairBrush = CreateGradient("#3E2A12", "#2A2117", "#1B1E24");
    private static readonly Brush WeakBrush = CreateGradient("#40171E", "#2B181C", "#1B1E24");

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is null)
            return NeutralBrush;

        var score = value switch
        {
            decimal d => d,
            double dbl => (decimal)dbl,
            int i => i,
            _ => (decimal?)null
        };

        if (score is null)
            return NeutralBrush;

        return score.Value switch
        {
            >= 85m => EliteBrush,
            >= 75m => StrongBrush,
            >= 65m => GoodBrush,
            >= 55m => AverageBrush,
            >= 45m => FairBrush,
            _ => WeakBrush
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

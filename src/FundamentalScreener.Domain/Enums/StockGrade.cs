// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

namespace FundamentalScreener.Domain.Enums;

/// <summary>
/// Letter grade assigned from a stock's composite fundamental score.
/// </summary>
public enum StockGrade
{
    APlus,
    A,
    BPlus,
    B,
    CPlus,
    C,
    D
}

public static class StockGradeExtensions
{
    public static string ToDisplayString(this StockGrade grade) => grade switch
    {
        StockGrade.APlus => "A+",
        StockGrade.A => "A",
        StockGrade.BPlus => "B+",
        StockGrade.B => "B",
        StockGrade.CPlus => "C+",
        StockGrade.C => "C",
        _ => "D"
    };
}

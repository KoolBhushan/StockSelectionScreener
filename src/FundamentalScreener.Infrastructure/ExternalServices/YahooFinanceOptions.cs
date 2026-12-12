// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

namespace FundamentalScreener.Infrastructure.ExternalServices;

public sealed class YahooFinanceOptions
{
    public const string SectionName = "YahooFinance";

    public string BaseUrl { get; init; } = "https://query1.finance.yahoo.com";
    public int TimeoutSeconds { get; init; } = 20;
    public int RequestDelayMs { get; init; } = 250;
}

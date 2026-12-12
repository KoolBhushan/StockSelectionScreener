// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

namespace FundamentalScreener.Infrastructure.ExternalServices;

public sealed class ScreenerInOptions
{
    public const string SectionName = "ScreenerIn";

    public string BaseUrl { get; init; } = "https://www.screener.in";
    public int TimeoutSeconds { get; init; } = 30;
    public int RequestDelayMs { get; init; } = 1200;
}

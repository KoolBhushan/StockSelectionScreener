// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Application.Abstractions;

namespace FundamentalScreener.Application.Features.Technicals;

public sealed record RunTechnicalScanQuery(
    IReadOnlyList<WatchlistItem> Targets,
    string Range = "2y",
    bool BypassCache = false);

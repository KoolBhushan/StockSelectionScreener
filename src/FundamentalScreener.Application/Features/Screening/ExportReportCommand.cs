// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

namespace FundamentalScreener.Application.Features.Screening;

public sealed record ExportReportCommand(
    string FilePath,
    IReadOnlyList<StockResultDto> Results);

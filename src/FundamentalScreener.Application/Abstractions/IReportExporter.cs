// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Application.Features.Screening;

namespace FundamentalScreener.Application.Abstractions;

/// <summary>
/// Port for exporting screened stock results to a file.
/// </summary>
public interface IReportExporter
{
    Task ExportCsvAsync(
        string filePath,
        IReadOnlyList<StockResultDto> results,
        CancellationToken cancellationToken);
}

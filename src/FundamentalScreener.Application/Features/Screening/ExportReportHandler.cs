// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Application.Common;

namespace FundamentalScreener.Application.Features.Screening;

public sealed class ExportReportHandler(IReportExporter exporter)
{
    public async Task<Result<string>> HandleAsync(
        ExportReportCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.FilePath))
        {
            return Result<string>.Failure(new Error("Export.PathRequired", "Export file path is required."));
        }

        if (command.Results.Count == 0)
        {
            return Result<string>.Failure(new Error("Export.NoData", "There are no screening results to export."));
        }

        await exporter.ExportCsvAsync(command.FilePath, command.Results, cancellationToken);
        return Result<string>.Success(command.FilePath);
    }
}

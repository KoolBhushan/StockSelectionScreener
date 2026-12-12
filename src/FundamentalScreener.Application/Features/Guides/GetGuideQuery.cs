// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Application.Common;

namespace FundamentalScreener.Application.Features.Guides;

public sealed record GetGuideQuery(string FileName);

public sealed class GetGuideHandler(IGuideReader guideReader)
{
    public async Task<Result<string>> HandleAsync(
        GetGuideQuery query,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query.FileName))
        {
            return Result<string>.Failure(new Error("Guide.NameRequired", "Guide file name is required."));
        }

        var content = await guideReader.ReadGuideAsync(query.FileName, cancellationToken);
        if (content is null)
        {
            return Result<string>.Failure(new Error("Guide.NotFound", $"Guide '{query.FileName}' was not found."));
        }

        return Result<string>.Success(content);
    }
}

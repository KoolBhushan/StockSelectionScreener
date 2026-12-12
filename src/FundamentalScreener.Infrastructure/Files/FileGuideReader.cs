// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Application.Abstractions;

namespace FundamentalScreener.Infrastructure.Files;

public sealed class FileGuideReader : IGuideReader
{
    private readonly string _guidesDirectory = Path.Combine(AppContext.BaseDirectory, "Guides");

    public async Task<string?> ReadGuideAsync(string fileName, CancellationToken cancellationToken)
    {
        var safeName = Path.GetFileName(fileName);
        if (string.IsNullOrWhiteSpace(safeName))
            return null;

        var fullPath = Path.Combine(_guidesDirectory, safeName);
        if (!File.Exists(fullPath))
            return null;

        return await File.ReadAllTextAsync(fullPath, cancellationToken);
    }
}

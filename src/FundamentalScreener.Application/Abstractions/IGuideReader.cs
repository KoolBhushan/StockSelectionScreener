// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

namespace FundamentalScreener.Application.Abstractions;

/// <summary>
/// Port for loading Markdown guide content.
/// </summary>
public interface IGuideReader
{
    Task<string?> ReadGuideAsync(string fileName, CancellationToken cancellationToken);
}

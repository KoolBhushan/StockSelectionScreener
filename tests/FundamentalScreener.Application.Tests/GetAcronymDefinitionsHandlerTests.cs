// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Application.Features.Guides;
using Xunit;

namespace FundamentalScreener.Application.Tests;

public sealed class GetAcronymDefinitionsHandlerTests
{
    [Fact]
    public async Task HandleAsync_ParsesMarkdownTableRowsIntoTooltipDefinitions()
    {
        const string sampleMarkdown = """
            # Cheat Sheet
            | Acronym | Full Form | Meaning in Simple Words |
            |---|---|---|
            | **P/E** | Price-to-Earnings Ratio | How many rupees you pay today for â‚¹1 of profit. |
            | **CFO / PAT** | Operating Cash Flow to Net Profit Ratio | Checks if paper profits turned into real cash. |
            """;

        var handler = new GetAcronymDefinitionsHandler(new FakeGuideReader(sampleMarkdown));
        var result = await handler.HandleAsync();

        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.TryGetValue("P/E", out var pe));
        Assert.Contains("Price-to-Earnings Ratio", pe!.TooltipText);
        Assert.True(result.Value.TryGetValue("CFO / PAT", out var cfoPat));
        Assert.Contains("Operating Cash Flow to Net Profit Ratio", cfoPat!.TooltipText);
    }

    private sealed class FakeGuideReader(string content) : IGuideReader
    {
        public Task<string?> ReadGuideAsync(string fileName, CancellationToken cancellationToken) =>
            Task.FromResult<string?>(content);
    }
}

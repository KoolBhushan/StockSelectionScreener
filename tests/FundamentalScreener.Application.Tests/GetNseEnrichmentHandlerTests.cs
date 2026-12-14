// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Application.Features.Nse;
using FundamentalScreener.Domain.ValueObjects;
using Xunit;

namespace FundamentalScreener.Application.Tests;

public sealed class GetNseEnrichmentHandlerTests
{
    [Fact]
    public async Task HandleAsync_NormalizesYahooSuffixAndReturnsEnrichment()
    {
        var stub = new StubNseClient(new NseStockEnrichment(
            Symbol: "INFY",
            LastPrice: 1620m,
            ChangePct: 1.4m,
            Vwap: 1612.5m,
            DeliveryPct: 58.3m,
            DeliveryQuantity: 1200000,
            TradedQuantity: 2058000,
            UpperCircuit: 1780m,
            LowerCircuit: 1460m,
            FetchedAtUtc: DateTimeOffset.UtcNow,
            NewsAndAnnouncements: [new NseAnnouncementItem("Board Meeting", "Q3 results", "13-Dec-2026")]));

        var handler = new GetNseEnrichmentHandler(stub);
        var result = await handler.HandleAsync("infy.ns");

        Assert.True(result.IsSuccess);
        Assert.Equal("INFY", stub.LastRequestedSymbol);
        Assert.Equal(58.3m, result.Value!.DeliveryPct);
        Assert.Single(result.Value.NewsAndAnnouncements);
    }

    [Fact]
    public async Task HandleAsync_WhenNseUnavailable_ReturnsGracefulFailure()
    {
        var stub = new StubNseClient(null);
        var handler = new GetNseEnrichmentHandler(stub);

        var result = await handler.HandleAsync("TCS");

        Assert.False(result.IsSuccess);
        Assert.Equal("Nse.Unavailable", result.Errors[0].Code);
    }

    [Fact]
    public async Task GetSnapshotAsync_CallsSnapshotMethodAndNormalizesSymbol()
    {
        var stub = new StubNseClient(new NseStockEnrichment(
            Symbol: "BEL",
            LastPrice: 295m,
            ChangePct: null,
            Vwap: 294.2m,
            DeliveryPct: 61.5m,
            DeliveryQuantity: 500000,
            TradedQuantity: 813000,
            UpperCircuit: null,
            LowerCircuit: null,
            FetchedAtUtc: DateTimeOffset.UtcNow,
            NewsAndAnnouncements: [],
            Series: "EQ",
            BandPct: null,
            IsDynamicBand: true,
            TradeDate: new DateOnly(2026, 12, 11)));

        var handler = new GetNseEnrichmentHandler(stub);
        var result = await handler.GetSnapshotAsync("bel.ns");

        Assert.True(result.IsSuccess);
        Assert.Equal("BEL", stub.LastRequestedSymbol);
        Assert.True(stub.SnapshotCalled);
        Assert.True(result.Value!.IsDynamicBand);
        Assert.Equal(61.5m, result.Value.DeliveryPct);
    }

    private sealed class StubNseClient(NseStockEnrichment? response) : INseMarketDataClient
    {
        public string? LastRequestedSymbol { get; private set; }
        public bool SnapshotCalled { get; private set; }

        public Task<NseStockEnrichment?> GetSnapshotAsync(string symbol, CancellationToken cancellationToken)
        {
            SnapshotCalled = true;
            LastRequestedSymbol = symbol;
            return Task.FromResult(response);
        }

        public Task<NseStockEnrichment?> GetEquityEnrichmentAsync(string symbol, CancellationToken cancellationToken)
        {
            LastRequestedSymbol = symbol;
            return Task.FromResult(response);
        }

        public Task<IReadOnlyList<(string Symbol, string Name)>> GetNifty50ConstituentsAsync(CancellationToken cancellationToken) =>
            Task.FromResult(Domain.Entities.Nifty50Constituents.All);
    }
}

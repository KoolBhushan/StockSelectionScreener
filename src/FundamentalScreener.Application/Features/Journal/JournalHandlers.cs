// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Application.Common;
using FundamentalScreener.Domain.Entities;
using FundamentalScreener.Domain.Enums;
using FundamentalScreener.Domain.Services;
using FundamentalScreener.Domain.ValueObjects;

namespace FundamentalScreener.Application.Features.Journal;

public sealed record LogTradeEntryCommand(
    string Symbol,
    string CompanyName,
    string WatchlistName,
    TechnicalStrategyType TechnicalStrategy,
    decimal EntryPrice,
    int Quantity,
    decimal InitialStopLoss,
    decimal? Target2R = null,
    decimal? Target3R = null,
    decimal? FundamentalScoreAtEntry = null,
    string? GradeAtEntry = null,
    string? EntryNotes = null,
    DateTimeOffset? EntryDateUtc = null);

public sealed class LogTradeEntryHandler(ITradeJournalStore store)
{
    public async Task<Result<TradeEntry>> HandleAsync(
        LogTradeEntryCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Symbol) || string.IsNullOrWhiteSpace(command.CompanyName))
        {
            return Result<TradeEntry>.Failure(
                new Error("Journal.InvalidSymbol", "Symbol and company name are required."));
        }

        if (command.EntryPrice <= 0m)
        {
            return Result<TradeEntry>.Failure(
                new Error("Journal.InvalidEntryPrice", "Entry price must be greater than zero."));
        }

        if (command.Quantity <= 0)
        {
            return Result<TradeEntry>.Failure(
                new Error("Journal.InvalidQuantity", "Quantity must be greater than zero."));
        }

        if (command.InitialStopLoss <= 0m || command.InitialStopLoss >= command.EntryPrice)
        {
            return Result<TradeEntry>.Failure(
                new Error("Journal.InvalidStopLoss", "Initial stop-loss must be positive and below entry price."));
        }

        var riskPerShare = command.EntryPrice - command.InitialStopLoss;
        var target2R = command.Target2R ?? Math.Round(command.EntryPrice + 2m * riskPerShare, 2);
        var target3R = command.Target3R ?? Math.Round(command.EntryPrice + 3m * riskPerShare, 2);

        var entry = new TradeEntry(
            Id: Guid.NewGuid(),
            Symbol: command.Symbol.Trim().ToUpperInvariant(),
            CompanyName: command.CompanyName.Trim(),
            WatchlistName: WatchlistDefaults.Normalize(command.WatchlistName),
            TechnicalStrategy: command.TechnicalStrategy,
            EntryDateUtc: command.EntryDateUtc ?? DateTimeOffset.UtcNow,
            EntryPrice: Math.Round(command.EntryPrice, 2),
            Quantity: command.Quantity,
            InitialStopLoss: Math.Round(command.InitialStopLoss, 2),
            CurrentStopLoss: Math.Round(command.InitialStopLoss, 2),
            Target2R: target2R,
            Target3R: target3R,
            FundamentalScoreAtEntry: command.FundamentalScoreAtEntry,
            GradeAtEntry: command.GradeAtEntry,
            EntryNotes: string.IsNullOrWhiteSpace(command.EntryNotes) ? null : command.EntryNotes.Trim(),
            Status: TradeStatus.Open,
            Exits: []);

        await store.AddTradeAsync(entry, cancellationToken);
        return Result<TradeEntry>.Success(entry);
    }
}

public sealed record LogTradeExitCommand(
    Guid TradeId,
    decimal ExitPrice,
    int Quantity,
    ExitReason Reason,
    decimal Charges = 0m,
    string? Notes = null,
    DateTimeOffset? ExitDateUtc = null);

public sealed class LogTradeExitHandler(ITradeJournalStore store)
{
    public async Task<Result<TradeEntry>> HandleAsync(
        LogTradeExitCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.ExitPrice <= 0m)
        {
            return Result<TradeEntry>.Failure(
                new Error("Journal.InvalidExitPrice", "Exit price must be greater than zero."));
        }

        if (command.Quantity <= 0)
        {
            return Result<TradeEntry>.Failure(
                new Error("Journal.InvalidExitQuantity", "Exit quantity must be greater than zero."));
        }

        if (command.Charges < 0m)
        {
            return Result<TradeEntry>.Failure(
                new Error("Journal.InvalidCharges", "Charges cannot be negative."));
        }

        var trade = await store.GetByIdAsync(command.TradeId, cancellationToken);
        if (trade is null)
        {
            return Result<TradeEntry>.Failure(
                new Error("Journal.NotFound", "Trade entry was not found."));
        }

        var alreadyExited = trade.Exits.Sum(e => e.Quantity);
        var remaining = trade.Quantity - alreadyExited;
        if (remaining <= 0)
        {
            return Result<TradeEntry>.Failure(
                new Error("Journal.AlreadyClosed", "This trade has no remaining open quantity."));
        }

        if (command.Quantity > remaining)
        {
            return Result<TradeEntry>.Failure(
                new Error("Journal.ExceedsRemaining", $"Exit quantity ({command.Quantity}) exceeds remaining shares ({remaining})."));
        }

        var exit = new TradeExit(
            Id: Guid.NewGuid(),
            TradeId: trade.Id,
            ExitDateUtc: command.ExitDateUtc ?? DateTimeOffset.UtcNow,
            ExitPrice: Math.Round(command.ExitPrice, 2),
            Quantity: command.Quantity,
            Reason: command.Reason,
            Charges: Math.Round(command.Charges, 2),
            Notes: string.IsNullOrWhiteSpace(command.Notes) ? null : command.Notes.Trim());

        var newRemaining = remaining - command.Quantity;
        var updatedStatus = newRemaining > 0
            ? TradeStatus.PartiallyClosed
            : command.Reason is ExitReason.InitialStopLossHit or ExitReason.TrailingStop
                ? TradeStatus.StoppedOut
                : TradeStatus.Closed;

        await store.AddExitAsync(exit, updatedStatus, cancellationToken);
        var updatedTrade = trade with
        {
            Status = updatedStatus,
            Exits = [.. trade.Exits, exit]
        };
        return Result<TradeEntry>.Success(updatedTrade);
    }
}

public sealed record UpdateTrailingStopCommand(Guid TradeId, decimal NewStopLoss);

public sealed class UpdateTrailingStopHandler(ITradeJournalStore store)
{
    public async Task<Result<TradeEntry>> HandleAsync(
        UpdateTrailingStopCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.NewStopLoss <= 0m)
        {
            return Result<TradeEntry>.Failure(
                new Error("Journal.InvalidStopLoss", "Stop-loss must be greater than zero."));
        }

        var trade = await store.GetByIdAsync(command.TradeId, cancellationToken);
        if (trade is null)
        {
            return Result<TradeEntry>.Failure(
                new Error("Journal.NotFound", "Trade entry was not found."));
        }

        if (trade.Status is TradeStatus.Closed or TradeStatus.StoppedOut)
        {
            return Result<TradeEntry>.Failure(
                new Error("Journal.AlreadyClosed", "Cannot update stop-loss on a closed trade."));
        }

        var rounded = Math.Round(command.NewStopLoss, 2);
        await store.UpdateStopAndStatusAsync(trade.Id, rounded, trade.Status, cancellationToken);
        return Result<TradeEntry>.Success(trade with { CurrentStopLoss = rounded });
    }
}

public sealed class DeleteTradeHandler(ITradeJournalStore store)
{
    public Task HandleAsync(Guid tradeId, CancellationToken cancellationToken = default) =>
        store.DeleteTradeAsync(tradeId, cancellationToken);
}

public sealed class GetPortfolioSummaryHandler(
    ITradeJournalStore store,
    ITechnicalCache technicalCache,
    IYahooFinanceClient yahooFinanceClient)
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(6);

    public async Task<PortfolioSummary> HandleAsync(
        bool refreshLivePrices = false,
        CancellationToken cancellationToken = default)
    {
        var trades = await store.GetAllAsync(cancellationToken);
        var openSymbols = trades
            .Where(t => t.Status is TradeStatus.Open or TradeStatus.PartiallyClosed)
            .Select(t => t.Symbol)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var latestPrices = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

        foreach (var symbol in openSymbols)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var cacheKey = $"{symbol}_2y";

            IReadOnlyList<OhlcvBar>? bars = null;
            if (!refreshLivePrices)
            {
                bars = await technicalCache.GetBarsAsync(cacheKey, cancellationToken);
            }

            if (bars is null || bars.Count == 0)
            {
                try
                {
                    bars = await yahooFinanceClient.GetHistoricalBarsAsync(symbol, "2y", cancellationToken);
                    if (bars.Count > 0)
                    {
                        await technicalCache.SetBarsAsync(cacheKey, bars, CacheDuration, cancellationToken);
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch
                {
                    // Graceful fallback: if network lookup fails, leave latest price null for this symbol
                    bars = await technicalCache.GetBarsAsync(cacheKey, cancellationToken);
                }
            }

            if (bars is { Count: > 0 })
            {
                latestPrices[symbol] = bars[^1].Close;
            }
        }

        return TradeAnalyticsService.SummarizePortfolio(trades, latestPrices);
    }
}

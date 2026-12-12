// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.Entities;
using FundamentalScreener.Domain.Enums;

namespace FundamentalScreener.Application.Abstractions;

/// <summary>
/// Port for persisting trade journal entries and exit legs.
/// </summary>
public interface ITradeJournalStore
{
    Task<IReadOnlyList<TradeEntry>> GetAllAsync(CancellationToken cancellationToken);

    Task<TradeEntry?> GetByIdAsync(Guid tradeId, CancellationToken cancellationToken);

    Task AddTradeAsync(TradeEntry trade, CancellationToken cancellationToken);

    Task UpdateStopAndStatusAsync(
        Guid tradeId,
        decimal currentStopLoss,
        TradeStatus status,
        CancellationToken cancellationToken);

    Task AddExitAsync(TradeExit exit, TradeStatus updatedStatus, CancellationToken cancellationToken);

    Task DeleteTradeAsync(Guid tradeId, CancellationToken cancellationToken);
}

// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.Entities;

namespace FundamentalScreener.Application.Abstractions;

/// <summary>
/// Port for persisting user-defined custom screening strategy presets.
/// </summary>
public interface IStrategyPresetStore
{
    Task<IReadOnlyList<ScreeningStrategy>> GetCustomPresetsAsync(CancellationToken cancellationToken);

    Task SaveCustomPresetsAsync(IReadOnlyList<ScreeningStrategy> presets, CancellationToken cancellationToken);
}

// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Domain.Entities;

namespace FundamentalScreener.Application.Features.Screening;

public sealed class GetStrategiesHandler(IStrategyPresetStore presetStore)
{
    public IReadOnlyList<ScreeningStrategy> Handle() => ScreeningStrategy.Presets;

    public async Task<IReadOnlyList<ScreeningStrategy>> HandleAsync(CancellationToken cancellationToken = default)
    {
        var customPresets = await presetStore.GetCustomPresetsAsync(cancellationToken);
        return [.. ScreeningStrategy.Presets, .. customPresets];
    }
}

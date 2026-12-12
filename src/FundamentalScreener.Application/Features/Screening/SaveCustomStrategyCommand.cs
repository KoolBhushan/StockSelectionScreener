// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Application.Common;
using FundamentalScreener.Domain.Entities;
using FundamentalScreener.Domain.Enums;

namespace FundamentalScreener.Application.Features.Screening;

public sealed record SaveCustomStrategyCommand(string Name, string? Description, string Query);

public sealed class SaveCustomStrategyHandler(IStrategyPresetStore presetStore)
{
    public async Task<Result<ScreeningStrategy>> HandleAsync(
        SaveCustomStrategyCommand command,
        CancellationToken cancellationToken = default)
    {
        var name = command.Name?.Trim() ?? string.Empty;
        var query = command.Query?.Trim() ?? string.Empty;
        var description = string.IsNullOrWhiteSpace(command.Description)
            ? "Custom user-defined screening strategy"
            : command.Description.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            return Result<ScreeningStrategy>.Failure(
                new Error("Strategy.NameRequired", "Preset name is required."));
        }

        if (string.IsNullOrWhiteSpace(query))
        {
            return Result<ScreeningStrategy>.Failure(
                new Error("Strategy.QueryRequired", "Screener.in query is required."));
        }

        if (ScreeningStrategy.Presets.Any(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            return Result<ScreeningStrategy>.Failure(
                new Error("Strategy.BuiltInConflict", $"'{name}' is a built-in preset. Please choose a different name."));
        }

        var existing = (await presetStore.GetCustomPresetsAsync(cancellationToken)).ToList();
        var newPreset = new ScreeningStrategy(StrategyType.Custom, name, description, query, IsCustom: true);

        var idx = existing.FindIndex(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (idx >= 0)
            existing[idx] = newPreset;
        else
            existing.Add(newPreset);

        await presetStore.SaveCustomPresetsAsync(existing, cancellationToken);
        return Result<ScreeningStrategy>.Success(newPreset);
    }
}

public sealed record DeleteCustomStrategyCommand(string Name);

public sealed class DeleteCustomStrategyHandler(IStrategyPresetStore presetStore)
{
    public async Task<Result<string>> HandleAsync(
        DeleteCustomStrategyCommand command,
        CancellationToken cancellationToken = default)
    {
        var name = command.Name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result<string>.Failure(new Error("Strategy.NameRequired", "Preset name is required."));
        }

        var existing = (await presetStore.GetCustomPresetsAsync(cancellationToken)).ToList();
        var removed = existing.RemoveAll(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (removed == 0)
        {
            return Result<string>.Failure(new Error("Strategy.NotFound", $"Custom preset '{name}' was not found."));
        }

        await presetStore.SaveCustomPresetsAsync(existing, cancellationToken);
        return Result<string>.Success(name);
    }
}

// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Text.Json;
using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Domain.Entities;
using FundamentalScreener.Domain.Enums;

namespace FundamentalScreener.Infrastructure.Files;

public sealed class JsonStrategyPresetStore : IStrategyPresetStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _filePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FundamentalScreener",
        "custom_strategies.json");

    public async Task<IReadOnlyList<ScreeningStrategy>> GetCustomPresetsAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath))
            return [];

        await using var stream = File.OpenRead(_filePath);
        var items = await JsonSerializer.DeserializeAsync<List<CustomPresetDto>>(stream, JsonOptions, cancellationToken);
        if (items is null || items.Count == 0)
            return [];

        return items
            .Where(i => !string.IsNullOrWhiteSpace(i.Name) && !string.IsNullOrWhiteSpace(i.Query))
            .Select(i => new ScreeningStrategy(
                StrategyType.Custom,
                i.Name,
                i.Description ?? "Custom user-defined screening strategy",
                i.Query,
                IsCustom: true))
            .ToList()
            .AsReadOnly();
    }

    public async Task SaveCustomPresetsAsync(
        IReadOnlyList<ScreeningStrategy> presets,
        CancellationToken cancellationToken)
    {
        var dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        var payload = presets
            .Select(p => new CustomPresetDto(p.Name, p.Description, p.DefaultQuery))
            .ToList();

        await using var stream = File.Create(_filePath);
        await JsonSerializer.SerializeAsync(stream, payload, JsonOptions, cancellationToken);
    }

    private sealed record CustomPresetDto(string Name, string? Description, string Query);
}

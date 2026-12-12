// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Application.Features.Screening;
using FundamentalScreener.Domain.Entities;
using Xunit;

namespace FundamentalScreener.Application.Tests;

public sealed class SaveCustomStrategyHandlerTests
{
    [Fact]
    public async Task SaveAndDelete_CustomStrategy_WorksAndRejectsBuiltInName()
    {
        var store = new InMemoryPresetStore();
        var saveHandler = new SaveCustomStrategyHandler(store);
        var deleteHandler = new DeleteCustomStrategyHandler(store);
        var getHandler = new GetStrategiesHandler(store);

        // Built-in name collision should fail
        var conflict = await saveHandler.HandleAsync(new SaveCustomStrategyCommand(
            "Quality Compounder",
            "Duplicate",
            "Market Capitalization > 500"));
        Assert.False(conflict.IsSuccess);
        Assert.Equal("Strategy.BuiltInConflict", conflict.Errors[0].Code);

        // Valid custom preset should save and appear in GetStrategiesHandler
        var saved = await saveHandler.HandleAsync(new SaveCustomStrategyCommand(
            "SmallCap Gems",
            "High ROCE small caps",
            "Market Capitalization > 500 AND Return on capital employed > 25"));
        Assert.True(saved.IsSuccess);
        Assert.True(saved.Value!.IsCustom);

        var all = await getHandler.HandleAsync();
        Assert.Contains(all, s => s.Name == "SmallCap Gems" && s.IsCustom);

        // Delete should remove it
        var deleted = await deleteHandler.HandleAsync(new DeleteCustomStrategyCommand("SmallCap Gems"));
        Assert.True(deleted.IsSuccess);

        var afterDelete = await getHandler.HandleAsync();
        Assert.DoesNotContain(afterDelete, s => s.Name == "SmallCap Gems");
    }

    private sealed class InMemoryPresetStore : IStrategyPresetStore
    {
        private List<ScreeningStrategy> _items = [];

        public Task<IReadOnlyList<ScreeningStrategy>> GetCustomPresetsAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ScreeningStrategy>>(_items.ToList());

        public Task SaveCustomPresetsAsync(IReadOnlyList<ScreeningStrategy> presets, CancellationToken cancellationToken)
        {
            _items = presets.ToList();
            return Task.CompletedTask;
        }
    }
}

// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Application.Features.Guides;
using FundamentalScreener.Application.Features.Journal;
using FundamentalScreener.Application.Features.Nse;
using FundamentalScreener.Application.Features.Screening;
using FundamentalScreener.Application.Features.Technicals;
using FundamentalScreener.Application.Features.Watchlist;
using FundamentalScreener.Domain.Services;
using Microsoft.Extensions.DependencyInjection;

namespace FundamentalScreener.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<FundamentalScoringService>();
        services.AddSingleton<TechnicalIndicatorService>();
        services.AddSingleton<TechnicalStrategyEvaluator>();

        services.AddTransient<GetStrategiesHandler>();
        services.AddTransient<SaveCustomStrategyHandler>();
        services.AddTransient<DeleteCustomStrategyHandler>();
        services.AddTransient<RunScreenHandler>();
        services.AddTransient<GetCompanyOverviewHandler>();
        services.AddTransient<ExportReportHandler>();
        services.AddTransient<GetGuideHandler>();
        services.AddTransient<GetAcronymDefinitionsHandler>();
        services.AddTransient<GetWatchlistHandler>();
        services.AddTransient<SaveToWatchlistHandler>();
        services.AddTransient<RemoveFromWatchlistHandler>();
        services.AddTransient<RunTechnicalScanHandler>();
        services.AddTransient<LogTradeEntryHandler>();
        services.AddTransient<LogTradeExitHandler>();
        services.AddTransient<UpdateTrailingStopHandler>();
        services.AddTransient<DeleteTradeHandler>();
        services.AddTransient<GetPortfolioSummaryHandler>();
        services.AddTransient<GetNseEnrichmentHandler>();
        return services;
    }
}

// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Net;
using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Infrastructure.ExternalServices;
using FundamentalScreener.Infrastructure.Files;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FundamentalScreener.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<ScreenerInOptions>()
            .Bind(configuration.GetSection(ScreenerInOptions.SectionName))
            .Validate(o => Uri.TryCreate(o.BaseUrl, UriKind.Absolute, out _),
                "ScreenerIn:BaseUrl must be an absolute URI.")
            .ValidateOnStart();

        services.AddOptions<YahooFinanceOptions>()
            .Bind(configuration.GetSection(YahooFinanceOptions.SectionName))
            .Validate(o => Uri.TryCreate(o.BaseUrl, UriKind.Absolute, out _),
                "YahooFinance:BaseUrl must be an absolute URI.")
            .ValidateOnStart();

        services.AddSingleton<CookieContainer>();

        services.AddHttpClient<IScreenerDataSource, ScreenerInClient>((sp, client) =>
            {
                var opts = configuration.GetSection(ScreenerInOptions.SectionName).Get<ScreenerInOptions>()
                           ?? new ScreenerInOptions();
                client.BaseAddress = new Uri(opts.BaseUrl);
                client.Timeout = TimeSpan.FromSeconds(opts.TimeoutSeconds);
                client.DefaultRequestHeaders.UserAgent.ParseAdd(
                    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
            })
            .ConfigurePrimaryHttpMessageHandler(sp => new HttpClientHandler
            {
                CookieContainer = sp.GetRequiredService<CookieContainer>(),
                UseCookies = true,
                AllowAutoRedirect = true
            });

        services.AddHttpClient<IYahooFinanceClient, YahooFinanceClient>(client =>
        {
            var opts = configuration.GetSection(YahooFinanceOptions.SectionName).Get<YahooFinanceOptions>()
                       ?? new YahooFinanceOptions();
            client.BaseAddress = new Uri(opts.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(opts.TimeoutSeconds);
            client.DefaultRequestHeaders.UserAgent.ParseAdd(
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
        });

        services.AddHttpClient<INseMarketDataClient, NseIndiaClient>(client =>
            {
                client.BaseAddress = new Uri("https://www.nseindia.com");
                client.Timeout = TimeSpan.FromSeconds(15);
                client.DefaultRequestHeaders.UserAgent.ParseAdd(
                    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36");
            })
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                CookieContainer = new CookieContainer(),
                UseCookies = true,
                AllowAutoRedirect = true,
                AutomaticDecompression = DecompressionMethods.All
            });

        services.AddSingleton<IReportExporter, CsvReportExporter>();
        services.AddSingleton<IGuideReader, FileGuideReader>();
        services.AddSingleton<IStrategyPresetStore, JsonStrategyPresetStore>();
        services.AddSingleton<IScreenCache, JsonFileScreenCache>();
        services.AddSingleton<ITechnicalCache, JsonFileTechnicalCache>();
        services.AddSingleton<IWatchlistStore, JsonWatchlistStore>();
        services.AddSingleton<ITradeJournalStore>(_ => new SqliteTradeJournalStore());

        return services;
    }
}

// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Windows;
using FundamentalScreener.Application;
using FundamentalScreener.Infrastructure;
using FundamentalScreener.Presentation.Services;
using FundamentalScreener.Presentation.ViewModels;
using FundamentalScreener.Presentation.Views;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Wpf.Ui.Abstractions;

namespace FundamentalScreener.Presentation;

public partial class App : System.Windows.Application
{
    private IHost? _host;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _host = Host.CreateDefaultBuilder()
            .ConfigureAppConfiguration((_, config) =>
            {
                config.AddJsonFile("appsettings.json", optional: true, reloadOnChange: false);
            })
            .ConfigureServices((context, services) =>
            {
                services.AddApplication();
                services.AddInfrastructure(context.Configuration);

                services.AddSingleton<INavigationViewPageProvider, PageService>();
                services.AddSingleton<IFileSaveDialogService, FileSaveDialogService>();

                services.AddSingleton<MainWindowViewModel>();
                services.AddSingleton<ScreenerViewModel>();
                services.AddSingleton<StockDetailViewModel>();
                services.AddSingleton<TechnicalAnalysisViewModel>();
                services.AddSingleton<FundamentalGuideViewModel>();
                services.AddSingleton<TechnicalGuideViewModel>();
                services.AddSingleton<AcronymsGuideViewModel>();

                services.AddSingleton<MainWindow>();
                services.AddSingleton<ScreenerPage>();
                services.AddSingleton<StockDetailPage>();
                services.AddSingleton<TechnicalAnalysisPage>();
                services.AddSingleton<SettingsPage>();
                services.AddSingleton<FundamentalGuidePage>();
                services.AddSingleton<TechnicalGuidePage>();
                services.AddSingleton<AcronymsGuidePage>();
            })
            .Build();

        await _host.StartAsync();

        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }

        base.OnExit(e);
    }
}

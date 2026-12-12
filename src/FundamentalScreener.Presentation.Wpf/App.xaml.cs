// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.IO;
using System.Windows;
using System.Windows.Threading;
using FundamentalScreener.Application;
using FundamentalScreener.Infrastructure;
using FundamentalScreener.Presentation.Services;
using FundamentalScreener.Presentation.ViewModels;
using FundamentalScreener.Presentation.Views;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Wpf.Ui.Abstractions;

namespace FundamentalScreener.Presentation;

public partial class App : System.Windows.Application
{
    private IHost? _host;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var loggingService = new LoggingLevelService();
        Directory.CreateDirectory(loggingService.LogDirectory);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.ControlledBy(loggingService.LevelSwitch)
            .Enrich.FromLogContext()
            .WriteTo.Debug()
            .WriteTo.File(
                Path.Combine(loggingService.LogDirectory, "screener-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 14)
            .CreateLogger();

        HookGlobalExceptionHandlers();
        Log.Information("Starting FundamentalScreener at log level {Level}", loggingService.CurrentLevel);

        _host = Host.CreateDefaultBuilder()
            .UseSerilog()
            .ConfigureAppConfiguration((_, config) =>
            {
                config.AddJsonFile("appsettings.json", optional: true, reloadOnChange: false);
            })
            .ConfigureServices((context, services) =>
            {
                services.AddSingleton(loggingService);
                services.AddApplication();
                services.AddInfrastructure(context.Configuration);

                services.AddSingleton<INavigationViewPageProvider, PageService>();
                services.AddSingleton<IFileSaveDialogService, FileSaveDialogService>();
                services.AddSingleton<TechnicalPreferencesService>();

                services.AddSingleton<MainWindowViewModel>();
                services.AddSingleton<ScreenerViewModel>();
                services.AddSingleton<StockDetailViewModel>();
                services.AddSingleton<TechnicalAnalysisViewModel>();
                services.AddSingleton<TradeJournalViewModel>();
                services.AddSingleton<SettingsViewModel>();
                services.AddSingleton<FundamentalGuideViewModel>();
                services.AddSingleton<TechnicalGuideViewModel>();
                services.AddSingleton<AcronymsGuideViewModel>();

                services.AddSingleton<MainWindow>();
                services.AddSingleton<ScreenerPage>();
                services.AddSingleton<StockDetailPage>();
                services.AddSingleton<TechnicalAnalysisPage>();
                services.AddSingleton<TradeJournalPage>();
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

        Log.Information("FundamentalScreener shutting down.");
        await Log.CloseAndFlushAsync();
        base.OnExit(e);
    }

    private void HookGlobalExceptionHandlers()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnCurrentDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Fatal(e.Exception, "Unhandled UI dispatcher exception.");
        MessageBox.Show(
            $"An unexpected error occurred:\n{e.Exception.Message}\n\nDetails were written to the log folder.",
            "FundamentalScreener Error",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }

    private static void OnCurrentDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            Log.Fatal(ex, "Unhandled AppDomain exception (IsTerminating={IsTerminating}).", e.IsTerminating);
        }
        Log.CloseAndFlush();
    }

    private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        Log.Error(e.Exception, "Unobserved background task exception.");
        e.SetObserved();
    }
}

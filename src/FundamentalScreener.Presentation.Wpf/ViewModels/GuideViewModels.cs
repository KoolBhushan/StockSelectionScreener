// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FundamentalScreener.Application.Features.Guides;

namespace FundamentalScreener.Presentation.ViewModels;

public abstract partial class GuideViewModelBase(GetGuideHandler getGuideHandler, string fileName, string title)
    : ObservableObject
{
    [ObservableProperty]
    private string pageTitle = title;

    [ObservableProperty]
    private string markdownContent = string.Empty;

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private string? errorMessage;

    private bool _isLoaded;

    [RelayCommand]
    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        if (_isLoaded || IsLoading)
            return;

        try
        {
            IsLoading = true;
            ErrorMessage = null;

            var result = await getGuideHandler.HandleAsync(new GetGuideQuery(fileName), cancellationToken);
            if (result.IsSuccess && result.Value is not null)
            {
                MarkdownContent = result.Value;
                _isLoaded = true;
            }
            else
            {
                ErrorMessage = result.Errors.FirstOrDefault()?.Message ?? "Unable to load guide.";
            }
        }
        catch (OperationCanceledException)
        {
            // Ignore cancellation on navigation.
        }
        finally
        {
            IsLoading = false;
        }
    }
}

public sealed class FundamentalGuideViewModel(GetGuideHandler getGuideHandler)
    : GuideViewModelBase(
        getGuideHandler,
        "fundamental-analysis-indian-market-guide.md",
        "Fundamental Analysis Guide");

public sealed class TechnicalGuideViewModel(GetGuideHandler getGuideHandler)
    : GuideViewModelBase(
        getGuideHandler,
        "technical-analysis-indian-market-guide.md",
        "Technical Analysis Guide");

public sealed class AcronymsGuideViewModel(GetGuideHandler getGuideHandler)
    : GuideViewModelBase(
        getGuideHandler,
        "investing-acronyms-cheatsheet.md",
        "Investing Acronyms Cheat Sheet");

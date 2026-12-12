// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Text.RegularExpressions;
using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Application.Common;

namespace FundamentalScreener.Application.Features.Guides;

public sealed record AcronymDefinition(string Acronym, string FullForm, string Meaning)
{
    public string TooltipText => $"{Acronym} â€” {FullForm}\n{Meaning}";
}

public sealed partial class GetAcronymDefinitionsHandler(IGuideReader guideReader)
{
    private const string CheatsheetFileName = "investing-acronyms-cheatsheet.md";

    public async Task<Result<IReadOnlyDictionary<string, AcronymDefinition>>> HandleAsync(
        CancellationToken cancellationToken = default)
    {
        var markdown = await guideReader.ReadGuideAsync(CheatsheetFileName, cancellationToken);
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return Result<IReadOnlyDictionary<string, AcronymDefinition>>.Failure(
                new Error("Acronyms.NotFound", $"Could not read {CheatsheetFileName}."));
        }

        var map = new Dictionary<string, AcronymDefinition>(StringComparer.OrdinalIgnoreCase);

        foreach (var rawLine in markdown.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            if (!line.StartsWith('|') || line.StartsWith("| Acronym", StringComparison.OrdinalIgnoreCase) || line.StartsWith("|---"))
                continue;

            var parts = line.Split('|', StringSplitOptions.TrimEntries);
            if (parts.Length < 4)
                continue;

            var acronym = StripMarkdown(parts[1]);
            var fullForm = StripMarkdown(parts[2]);
            var meaning = StripMarkdown(parts[3]);

            if (!string.IsNullOrWhiteSpace(acronym) && !string.IsNullOrWhiteSpace(meaning))
            {
                map[acronym] = new AcronymDefinition(acronym, fullForm, meaning);
            }
        }

        return Result<IReadOnlyDictionary<string, AcronymDefinition>>.Success(map);
    }

    private static string StripMarkdown(string input)
    {
        var cleaned = MarkdownFormatRegex().Replace(input, string.Empty);
        return cleaned.Trim();
    }

    [GeneratedRegex(@"(\*\*|`|\*)")]
    private static partial Regex MarkdownFormatRegex();
}

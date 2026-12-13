// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using Markdig;
using Markdig.Extensions.Tables;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace FundamentalScreener.Presentation.Services;

public sealed record GuideTocItem(string Title, int Level, System.Windows.Documents.Block TargetBlock)
{
    public Thickness Indent => new((Math.Clamp(Level, 1, 3) - 1) * 12, 2, 0, 2);
    public FontWeight Weight => Level == 1 ? FontWeights.SemiBold : FontWeights.Normal;
    public double ItemFontSize => Level == 1 ? 13 : (Level == 2 ? 12.5 : 12);
    public Brush ItemForeground => Level switch
    {
        1 => new SolidColorBrush(Color.FromRgb(96, 205, 255)),
        2 => new SolidColorBrush(Color.FromRgb(226, 232, 240)),
        _ => new SolidColorBrush(Color.FromRgb(148, 163, 184))
    };
}

/// <summary>
/// Converts Markdown text into a dark-themed WPF FlowDocument using Markdig.
/// </summary>
public static class MarkdownFlowDocumentBuilder
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .Build();

    private static readonly Brush TextPrimaryBrush = Freeze(new SolidColorBrush(Color.FromRgb(240, 240, 240)));
    private static readonly Brush TextSecondaryBrush = Freeze(new SolidColorBrush(Color.FromRgb(185, 192, 204)));
    private static readonly Brush AccentBrush = Freeze(new SolidColorBrush(Color.FromRgb(96, 205, 255)));
    private static readonly Brush CodeBackgroundBrush = Freeze(new SolidColorBrush(Color.FromRgb(42, 45, 52)));
    private static readonly Brush TableHeaderBrush = Freeze(new SolidColorBrush(Color.FromRgb(45, 49, 58)));
    private static readonly Brush TableAltRowBrush = Freeze(new SolidColorBrush(Color.FromRgb(34, 37, 43)));
    private static readonly Brush BorderBrush = Freeze(new SolidColorBrush(Color.FromRgb(64, 68, 78)));
    private static readonly Brush QuoteBackgroundBrush = Freeze(new SolidColorBrush(Color.FromRgb(36, 42, 52)));

    public static FlowDocument Build(string markdown) => BuildWithToc(markdown).Document;

    public static (FlowDocument Document, IReadOnlyList<GuideTocItem> Toc) BuildWithToc(string markdown)
    {
        var doc = new FlowDocument
        {
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 14,
            Foreground = TextPrimaryBrush,
            PagePadding = new Thickness(56, 44, 56, 56),
            ColumnWidth = double.PositiveInfinity
        };

        var toc = new List<GuideTocItem>();
        var parsed = Markdown.Parse(markdown ?? string.Empty, Pipeline);
        foreach (var block in parsed)
        {
            var converted = ConvertBlock(block, toc);
            if (converted is not null)
                doc.Blocks.Add(converted);
        }

        return (doc, toc.AsReadOnly());
    }

    private static System.Windows.Documents.Block? ConvertBlock(
        Markdig.Syntax.Block block,
        List<GuideTocItem>? toc = null)
    {
        switch (block)
        {
            case HeadingBlock heading:
                return ConvertHeading(heading, toc);

            case ParagraphBlock paragraph:
                return ConvertParagraph(paragraph);

            case ListBlock list:
                return ConvertList(list);

            case QuoteBlock quote:
                return ConvertQuote(quote);

            case CodeBlock code:
                return ConvertCodeBlock(code);

            case Markdig.Extensions.Tables.Table mdTable:
                return ConvertTable(mdTable);

            case ThematicBreakBlock:
                return new BlockUIContainer(new System.Windows.Controls.Separator
                {
                    Margin = new Thickness(0, 12, 0, 12),
                    Background = BorderBrush
                });

            default:
                return null;
        }
    }

    private static Paragraph ConvertHeading(HeadingBlock heading, List<GuideTocItem>? toc = null)
    {
        var (fontSize, topMargin, brush) = heading.Level switch
        {
            1 => (26.0, 8.0, AccentBrush),
            2 => (20.0, 18.0, AccentBrush),
            3 => (16.5, 14.0, TextPrimaryBrush),
            _ => (15.0, 10.0, TextPrimaryBrush)
        };

        var p = new Paragraph
        {
            FontSize = fontSize,
            FontWeight = FontWeights.SemiBold,
            Foreground = brush,
            Margin = new Thickness(0, topMargin, 0, 6)
        };

        AppendInlines(p.Inlines, heading.Inline);

        if (toc is not null && heading.Level <= 3)
        {
            var title = ExtractPlainText(heading.Inline).Trim();
            if (!string.IsNullOrWhiteSpace(title))
                toc.Add(new GuideTocItem(title, heading.Level, p));
        }

        return p;
    }

    private static string ExtractPlainText(ContainerInline? container)
    {
        if (container is null)
            return string.Empty;

        var sb = new System.Text.StringBuilder();
        foreach (var inline in container)
        {
            switch (inline)
            {
                case LiteralInline lit:
                    sb.Append(lit.Content.ToString());
                    break;
                case CodeInline code:
                    sb.Append(code.Content);
                    break;
                case ContainerInline child:
                    sb.Append(ExtractPlainText(child));
                    break;
            }
        }

        return sb.ToString();
    }

    private static Paragraph ConvertParagraph(ParagraphBlock paragraph)
    {
        var p = new Paragraph
        {
            Margin = new Thickness(0, 0, 0, 8),
            LineHeight = 22
        };
        AppendInlines(p.Inlines, paragraph.Inline);
        return p;
    }

    private static System.Windows.Documents.List ConvertList(ListBlock list)
    {
        var wpfList = new System.Windows.Documents.List
        {
            MarkerStyle = list.IsOrdered ? TextMarkerStyle.Decimal : TextMarkerStyle.Disc,
            Margin = new Thickness(0, 0, 0, 10),
            Padding = new Thickness(22, 0, 0, 0)
        };

        foreach (var item in list.OfType<ListItemBlock>())
        {
            var listItem = new ListItem();
            foreach (var child in item)
            {
                var converted = ConvertBlock(child);
                if (converted is not null)
                    listItem.Blocks.Add(converted);
            }
            wpfList.ListItems.Add(listItem);
        }

        return wpfList;
    }

    private static Section ConvertQuote(QuoteBlock quote)
    {
        var section = new Section
        {
            Background = QuoteBackgroundBrush,
            BorderBrush = AccentBrush,
            BorderThickness = new Thickness(3, 0, 0, 0),
            Padding = new Thickness(12, 8, 12, 4),
            Margin = new Thickness(0, 6, 0, 12),
            Foreground = TextSecondaryBrush
        };

        foreach (var child in quote)
        {
            var converted = ConvertBlock(child);
            if (converted is not null)
                section.Blocks.Add(converted);
        }

        return section;
    }

    private static Paragraph ConvertCodeBlock(CodeBlock code)
    {
        var text = code.Lines.ToString();
        return new Paragraph(new Run(text))
        {
            FontFamily = new FontFamily("Consolas"),
            FontSize = 13,
            Background = CodeBackgroundBrush,
            Padding = new Thickness(12, 10, 12, 10),
            Margin = new Thickness(0, 4, 0, 12)
        };
    }

    private static System.Windows.Documents.Table ConvertTable(Markdig.Extensions.Tables.Table mdTable)
    {
        var table = new System.Windows.Documents.Table
        {
            CellSpacing = 0,
            BorderBrush = BorderBrush,
            BorderThickness = new Thickness(1),
            Margin = new Thickness(0, 6, 0, 14)
        };

        var colCount = mdTable.ColumnDefinitions.Count;
        for (var i = 0; i < colCount; i++)
        {
            table.Columns.Add(new TableColumn());
        }

        var rowGroup = new TableRowGroup();
        var bodyRowIndex = 0;

        foreach (var mdRow in mdTable.OfType<Markdig.Extensions.Tables.TableRow>())
        {
            var wpfRow = new System.Windows.Documents.TableRow
            {
                Background = mdRow.IsHeader
                    ? TableHeaderBrush
                    : (bodyRowIndex % 2 == 1 ? TableAltRowBrush : Brushes.Transparent)
            };

            if (!mdRow.IsHeader)
                bodyRowIndex++;

            foreach (var mdCell in mdRow.OfType<Markdig.Extensions.Tables.TableCell>())
            {
                var wpfCell = new System.Windows.Documents.TableCell
                {
                    BorderBrush = BorderBrush,
                    BorderThickness = new Thickness(0, 0, 1, 1),
                    Padding = new Thickness(10, 7, 10, 7)
                };

                foreach (var child in mdCell)
                {
                    var converted = ConvertBlock(child);
                    if (converted is Paragraph p)
                    {
                        p.Margin = new Thickness(0);
                        p.LineHeight = 20;
                        if (mdRow.IsHeader)
                            p.FontWeight = FontWeights.SemiBold;
                        wpfCell.Blocks.Add(p);
                    }
                    else if (converted is not null)
                    {
                        wpfCell.Blocks.Add(converted);
                    }
                }

                wpfRow.Cells.Add(wpfCell);
            }

            rowGroup.Rows.Add(wpfRow);
        }

        table.RowGroups.Add(rowGroup);
        return table;
    }

    private static void AppendInlines(InlineCollection target, ContainerInline? container)
    {
        if (container is null)
            return;

        foreach (var inline in container)
        {
            switch (inline)
            {
                case LiteralInline literal:
                    target.Add(new Run(literal.Content.ToString()));
                    break;

                case LineBreakInline:
                    target.Add(new LineBreak());
                    break;

                case CodeInline code:
                    target.Add(new Run($" {code.Content} ")
                    {
                        FontFamily = new FontFamily("Consolas"),
                        FontSize = 13,
                        Background = CodeBackgroundBrush,
                        Foreground = AccentBrush
                    });
                    break;

                case EmphasisInline emphasis:
                    var span = new Span();
                    if (emphasis.DelimiterCount >= 2)
                        span.FontWeight = FontWeights.SemiBold;
                    else
                        span.FontStyle = FontStyles.Italic;

                    AppendInlines(span.Inlines, emphasis);
                    target.Add(span);
                    break;

                case LinkInline link:
                    var linkSpan = new Span { Foreground = AccentBrush };
                    AppendInlines(linkSpan.Inlines, link);
                    target.Add(linkSpan);
                    break;

                case ContainerInline childContainer:
                    AppendInlines(target, childContainer);
                    break;
            }
        }
    }

    private static Brush Freeze(SolidColorBrush brush)
    {
        brush.Freeze();
        return brush;
    }
}

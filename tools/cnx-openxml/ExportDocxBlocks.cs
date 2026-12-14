using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using Drawing = DocumentFormat.OpenXml.Drawing;
using Pic = DocumentFormat.OpenXml.Drawing.Pictures;
using Word = DocumentFormat.OpenXml.Wordprocessing;
using Wp = DocumentFormat.OpenXml.Drawing.Wordprocessing;

namespace Cnx.OpenXml;

internal static partial class DocxExporter
{
    private const int MaxDocxImageBytes = 16 * 1024 * 1024;

    private sealed record RenderContext(
        MainDocumentPart Main,
        Word.Body Body,
        DocxThemePalette Theme,
        int ContentWidthTwips,
        double DefaultFirstLineChars,
        string BaseDir,
        Func<int> NextImageIndex,
        Func<uint> NextDocPrId);

    private static void RenderBlock(RenderContext ctx, DocxBlockSpec block)
    {
        var kind = (block.Type ?? "paragraph").Trim().ToLowerInvariant();
        switch (kind)
        {
            case "heading":
                RenderHeading(ctx, block);
                break;

            case "paragraph":
                RenderParagraph(ctx, block);
                break;

            case "markdown":
                if (!string.IsNullOrWhiteSpace(block.Text))
                {
                    foreach (var sub in ParseMarkdownToBlocks(block.Text!))
                    {
                        RenderBlock(ctx, sub);
                    }
                }
                break;

            case "bullet_list" or "bullets" or "unordered_list":
                RenderList(ctx, block, OrderedNumId: false);
                break;

            case "ordered_list" or "numbered_list":
                RenderList(ctx, block, OrderedNumId: true);
                break;

            case "table":
                RenderTable(ctx, block);
                break;

            case "callout" or "admonition" or "quote":
                RenderCallout(ctx, block);
                break;

            case "code_block" or "code":
                RenderCodeBlock(ctx, block);
                break;

            case "kpi_cards" or "kpis" or "metrics":
                if (block.Cards is { Count: > 0 })
                {
                    RenderKpiCards(ctx, block.Cards);
                }
                break;

            case "key_value" or "metadata":
                if (block.KeyValues is { Count: > 0 })
                {
                    AppendKeyValueTable(ctx.Main, ctx.Body, block.KeyValues, ctx.Theme, ctx.ContentWidthTwips);
                }
                break;

            case "image":
                RenderImageBlock(ctx, block);
                break;

            case "signature" or "signatures":
                RenderSignatureBlock(ctx, block);
                break;

            case "divider" or "hr" or "rule":
                ctx.Body.AppendChild(new Word.Paragraph(
                    new Word.ParagraphProperties(
                        new Word.ParagraphBorders(
                            new Word.BottomBorder
                            {
                                Val = Word.BorderValues.Single,
                                Color = ctx.Theme.BorderColor,
                                Size = 6U,
                                Space = 4U,
                            }),
                        new Word.SpacingBetweenLines { Before = "140", After = "180" })));
                break;

            case "page_break":
                ctx.Body.AppendChild(new Word.Paragraph(
                    new Word.Run(new Word.Break { Type = Word.BreakValues.Page })));
                break;

            default:
                RenderParagraph(ctx, block);
                break;
        }
    }

    private static void RenderHeading(RenderContext ctx, DocxBlockSpec block)
    {
        var level = Math.Clamp(block.Level ?? 1, 1, 4);
        var styleId = $"Heading{level}";
        var pPr = new Word.ParagraphProperties(new Word.ParagraphStyleId { Val = styleId });
        if (ParseJustification(block.Align) is { } jc)
        {
            pPr.AppendChild(new Word.Justification { Val = jc });
        }

        var p = new Word.Paragraph(pPr);
        var text = block.Text ?? block.Title ?? "";
        var halfPts = level switch { 1 => 32, 2 => 27, 3 => 24, _ => 22 };
        var color = level <= 2 ? ctx.Theme.PrimaryColor : (level == 3 ? ctx.Theme.AccentColor : ctx.Theme.BodyTextColor);
        AppendInlineFormattedRuns(ctx.Main, p, text, ctx.Theme, halfPts: halfPts, forceBold: true, defaultColor: color, isHeadingFont: true);
        ctx.Body.AppendChild(p);
    }

    private static void RenderParagraph(RenderContext ctx, DocxBlockSpec block)
    {
        var pPr = new Word.ParagraphProperties(
            new Word.ParagraphStyleId { Val = "Normal" },
            new Word.SpacingBetweenLines
            {
                After = "130",
                Line = ctx.Theme.LineTwips.ToString(CultureInfo.InvariantCulture),
                LineRule = Word.LineSpacingRuleValues.Auto,
            });

        var indentChars = block.FirstLineIndentChars ?? ctx.DefaultFirstLineChars;
        if (indentChars > 0)
        {
            var indentTwips = (int)Math.Round(indentChars * ctx.Theme.BodyHalfPts * 10.0);
            pPr.AppendChild(new Word.Indentation
            {
                FirstLine = indentTwips.ToString(CultureInfo.InvariantCulture),
            });
        }

        if (ParseJustification(block.Align) is { } jc)
        {
            pPr.AppendChild(new Word.Justification { Val = jc });
        }

        var p = new Word.Paragraph(pPr);
        if (block.Runs is { Count: > 0 })
        {
            foreach (var r in block.Runs)
            {
                AppendExplicitRun(ctx.Main, p, r, ctx.Theme);
            }
        }
        else if (!string.IsNullOrEmpty(block.Text))
        {
            AppendInlineFormattedRuns(ctx.Main, p, block.Text!, ctx.Theme);
        }

        ctx.Body.AppendChild(p);
    }

    private static void RenderList(RenderContext ctx, DocxBlockSpec block, bool OrderedNumId)
    {
        var numId = OrderedNumId ? DocxExporter.OrderedNumId : BulletNumId;
        if (block.RichItems is { Count: > 0 })
        {
            foreach (var item in block.RichItems)
            {
                RenderListItemRecursive(ctx, item, numId, item.Level ?? 0);
            }
        }
        else if (block.Items is { Count: > 0 })
        {
            foreach (var text in block.Items)
            {
                AppendSingleListParagraph(ctx, text, numId, 0);
            }
        }
    }

    private static void RenderListItemRecursive(RenderContext ctx, DocxListItemSpec item, int numId, int level)
    {
        var clamped = Math.Clamp(level, 0, 2);
        AppendSingleListParagraph(ctx, item.Text, numId, clamped);
        if (item.Children is { Count: > 0 })
        {
            foreach (var child in item.Children)
            {
                RenderListItemRecursive(ctx, child, numId, child.Level ?? (clamped + 1));
            }
        }
    }

    private static void AppendSingleListParagraph(RenderContext ctx, string text, int numId, int level)
    {
        var pPr = new Word.ParagraphProperties(
            new Word.NumberingProperties(
                new Word.NumberingLevelReference { Val = level },
                new Word.NumberingId { Val = numId }),
            new Word.SpacingBetweenLines
            {
                Before = "20",
                After = "70",
                Line = ctx.Theme.LineTwips.ToString(CultureInfo.InvariantCulture),
                LineRule = Word.LineSpacingRuleValues.Auto,
            });
        var p = new Word.Paragraph(pPr);
        AppendInlineFormattedRuns(ctx.Main, p, text, ctx.Theme);
        ctx.Body.AppendChild(p);
    }

    private static void RenderTable(RenderContext ctx, DocxBlockSpec block)
    {
        var styleMode = (block.TableStyle ?? ctx.Theme.DefaultTableStyle).Trim().ToLowerInvariant();
        var isThreeLine = styleMode == "three-line";
        var isZebra = styleMode == "zebra";

        var colSpecs = new List<DocxTableColumnSpec>();
        if (block.Columns is { Count: > 0 })
        {
            colSpecs.AddRange(block.Columns);
        }
        else if (block.Headers is { Count: > 0 })
        {
            foreach (var h in block.Headers)
            {
                colSpecs.Add(new DocxTableColumnSpec { Header = h });
            }
        }

        var richRows = new List<List<DocxTableCellSpec>>();
        if (block.RichRows is { Count: > 0 })
        {
            richRows.AddRange(block.RichRows);
        }
        else if (block.Rows is { Count: > 0 })
        {
            foreach (var r in block.Rows)
            {
                richRows.Add(r.Select(cellText => new DocxTableCellSpec { Text = cellText }).ToList());
            }
        }

        var colCount = Math.Max(
            colSpecs.Count,
            richRows.Select(r => r.Sum(c => Math.Max(1, c.ColSpan ?? 1))).DefaultIfEmpty(0).Max());
        if (colCount == 0)
        {
            return;
        }

        var colWidths = ComputeColumnWidthsTwips(colSpecs, colCount, ctx.ContentWidthTwips);

        var tblBorders = isThreeLine
            ? new Word.TableBorders(
                new Word.TopBorder { Val = Word.BorderValues.Single, Color = "111827", Size = 12U },
                new Word.LeftBorder { Val = Word.BorderValues.None },
                new Word.BottomBorder { Val = Word.BorderValues.Single, Color = "111827", Size = 12U },
                new Word.RightBorder { Val = Word.BorderValues.None },
                new Word.InsideHorizontalBorder { Val = Word.BorderValues.None },
                new Word.InsideVerticalBorder { Val = Word.BorderValues.None })
            : new Word.TableBorders(
                new Word.TopBorder { Val = Word.BorderValues.Single, Color = ctx.Theme.BorderColor, Size = 6U },
                new Word.LeftBorder { Val = Word.BorderValues.Single, Color = ctx.Theme.BorderColor, Size = 6U },
                new Word.BottomBorder { Val = Word.BorderValues.Single, Color = ctx.Theme.BorderColor, Size = 6U },
                new Word.RightBorder { Val = Word.BorderValues.Single, Color = ctx.Theme.BorderColor, Size = 6U },
                new Word.InsideHorizontalBorder { Val = Word.BorderValues.Single, Color = ctx.Theme.BorderColor, Size = 4U },
                new Word.InsideVerticalBorder { Val = Word.BorderValues.Single, Color = ctx.Theme.BorderColor, Size = 4U });

        var tblPr = new Word.TableProperties
        {
            TableWidth = new Word.TableWidth { Width = ctx.ContentWidthTwips.ToString(CultureInfo.InvariantCulture), Type = Word.TableWidthUnitValues.Dxa },
            TableJustification = new Word.TableJustification { Val = Word.TableRowAlignmentValues.Center },
            TableBorders = tblBorders,
            TableLayout = new Word.TableLayout { Type = Word.TableLayoutValues.Fixed },
            TableCellMarginDefault = new Word.TableCellMarginDefault
            {
                TopMargin = new Word.TopMargin { Width = "110", Type = Word.TableWidthUnitValues.Dxa },
                TableCellLeftMargin = new Word.TableCellLeftMargin { Width = 140, Type = Word.TableWidthValues.Dxa },
                BottomMargin = new Word.BottomMargin { Width = "110", Type = Word.TableWidthUnitValues.Dxa },
                TableCellRightMargin = new Word.TableCellRightMargin { Width = 140, Type = Word.TableWidthValues.Dxa },
            },
        };

        var grid = new Word.TableGrid(
            colWidths.Select(w => new Word.GridColumn { Width = w.ToString(CultureInfo.InvariantCulture) }));

        var table = new Word.Table(tblPr, grid);

        if (colSpecs.Count > 0 && colSpecs.Any(c => !string.IsNullOrWhiteSpace(c.Header)))
        {
            var tr = new Word.TableRow(
                new Word.TableRowProperties(
                    new Word.CantSplit(),
                    new Word.TableHeader()));

            for (var cIdx = 0; cIdx < colCount; cIdx++)
            {
                var spec = cIdx < colSpecs.Count ? colSpecs[cIdx] : new DocxTableColumnSpec();
                var tcPr = new Word.TableCellProperties(
                    new Word.TableCellWidth { Width = colWidths[cIdx].ToString(CultureInfo.InvariantCulture), Type = Word.TableWidthUnitValues.Dxa });

                if (isThreeLine)
                {
                    tcPr.AppendChild(new Word.TableCellBorders(
                        new Word.TopBorder { Val = Word.BorderValues.Single, Color = "111827", Size = 12U },
                        new Word.BottomBorder { Val = Word.BorderValues.Single, Color = "111827", Size = 6U }));
                }
                else
                {
                    tcPr.AppendChild(new Word.Shading
                    {
                        Val = Word.ShadingPatternValues.Clear,
                        Color = "auto",
                        Fill = ctx.Theme.TableHeaderFill,
                    });
                }
                tcPr.AppendChild(new Word.TableCellVerticalAlignment { Val = Word.TableVerticalAlignmentValues.Center });

                var pPr = new Word.ParagraphProperties(
                    new Word.KeepNext(),
                    new Word.SpacingBetweenLines { Before = "20", After = "20", Line = "250", LineRule = Word.LineSpacingRuleValues.Auto });
                if (ParseJustification(spec.Align) is { } jc)
                {
                    pPr.AppendChild(new Word.Justification { Val = jc });
                }

                var p = new Word.Paragraph(pPr);
                var headerColor = isThreeLine ? "111827" : ctx.Theme.TableHeaderText;
                AppendInlineFormattedRuns(
                    ctx.Main,
                    p,
                    spec.Header,
                    ctx.Theme,
                    halfPts: Math.Max(19, ctx.Theme.BodyHalfPts - 1),
                    forceBold: true,
                    defaultColor: headerColor,
                    isHeadingFont: true);

                tr.AppendChild(new Word.TableCell(tcPr, p));
            }
            table.AppendChild(tr);
        }

        for (var rIdx = 0; rIdx < richRows.Count; rIdx++)
        {
            var rowCells = richRows[rIdx];
            var tr = new Word.TableRow(new Word.TableRowProperties(new Word.CantSplit()));
            var gridCursor = 0;

            foreach (var cellSpec in rowCells)
            {
                if (gridCursor >= colCount) break;
                var span = Math.Clamp(cellSpec.ColSpan ?? 1, 1, colCount - gridCursor);
                var cellWidth = 0;
                for (var k = 0; k < span; k++)
                {
                    cellWidth += colWidths[gridCursor + k];
                }

                var tcPr = new Word.TableCellProperties(
                    new Word.TableCellWidth { Width = cellWidth.ToString(CultureInfo.InvariantCulture), Type = Word.TableWidthUnitValues.Dxa });
                if (span > 1)
                {
                    tcPr.AppendChild(new Word.GridSpan { Val = span });
                }
                if (!string.IsNullOrEmpty(cellSpec.VMerge))
                {
                    tcPr.AppendChild(new Word.VerticalMerge
                    {
                        Val = string.Equals(cellSpec.VMerge, "restart", StringComparison.OrdinalIgnoreCase)
                            ? Word.MergedCellValues.Restart
                            : Word.MergedCellValues.Continue,
                    });
                }

                var fill = !string.IsNullOrWhiteSpace(cellSpec.Fill)
                    ? NormalizeHexColor(cellSpec.Fill, "")
                    : (isZebra && !isThreeLine && (rIdx % 2 == 1) ? ctx.Theme.TableZebraFill : "");
                if (!string.IsNullOrEmpty(fill))
                {
                    tcPr.AppendChild(new Word.Shading
                    {
                        Val = Word.ShadingPatternValues.Clear,
                        Color = "auto",
                        Fill = fill,
                    });
                }
                tcPr.AppendChild(new Word.TableCellVerticalAlignment { Val = Word.TableVerticalAlignmentValues.Center });

                var effectiveAlign = cellSpec.Align ?? (gridCursor < colSpecs.Count ? colSpecs[gridCursor].Align : null);
                var pPr = new Word.ParagraphProperties(
                    new Word.SpacingBetweenLines { Before = "15", After = "15", Line = "260", LineRule = Word.LineSpacingRuleValues.Auto });
                if (ParseJustification(effectiveAlign) is { } jc)
                {
                    pPr.AppendChild(new Word.Justification { Val = jc });
                }

                var p = new Word.Paragraph(pPr);
                var color = NormalizeHexColor(cellSpec.Color, ctx.Theme.BodyTextColor);
                AppendInlineFormattedRuns(
                    ctx.Main,
                    p,
                    cellSpec.Text ?? "",
                    ctx.Theme,
                    halfPts: Math.Max(19, ctx.Theme.BodyHalfPts - 1),
                    forceBold: cellSpec.Bold == true,
                    defaultColor: color);

                tr.AppendChild(new Word.TableCell(tcPr, p));
                gridCursor += span;
            }

            while (gridCursor < colCount)
            {
                var tcPr = new Word.TableCellProperties(
                    new Word.TableCellWidth { Width = colWidths[gridCursor].ToString(CultureInfo.InvariantCulture), Type = Word.TableWidthUnitValues.Dxa });
                if (isZebra && !isThreeLine && (rIdx % 2 == 1))
                {
                    tcPr.AppendChild(new Word.Shading
                    {
                        Val = Word.ShadingPatternValues.Clear,
                        Color = "auto",
                        Fill = ctx.Theme.TableZebraFill,
                    });
                }
                tr.AppendChild(new Word.TableCell(tcPr, new Word.Paragraph()));
                gridCursor++;
            }

            table.AppendChild(tr);
        }

        ctx.Body.AppendChild(table);
        ctx.Body.AppendChild(new Word.Paragraph(
            new Word.ParagraphProperties(
                new Word.SpacingBetweenLines { Before = "0", After = "120" })));
    }

    private static int[] ComputeColumnWidthsTwips(List<DocxTableColumnSpec> cols, int colCount, int totalTwips)
    {
        var weights = new double[colCount];
        for (var i = 0; i < colCount; i++)
        {
            var pct = i < cols.Count ? cols[i].WidthPct : null;
            weights[i] = pct is > 0 ? pct.Value : 1.0;
        }
        var sum = weights.Sum();
        var result = new int[colCount];
        var allocated = 0;
        for (var i = 0; i < colCount - 1; i++)
        {
            var w = Math.Max(480, (int)Math.Round(totalTwips * (weights[i] / sum)));
            result[i] = w;
            allocated += w;
        }
        result[colCount - 1] = Math.Max(480, totalTwips - allocated);
        return result;
    }

    internal static void AppendKeyValueTable(
        MainDocumentPart main,
        Word.Body body,
        List<DocxKeyValueItem> items,
        DocxThemePalette theme,
        int contentWidthTwips)
    {
        var keyWidth = Math.Max(1600, (int)Math.Round(contentWidthTwips * 0.28));
        var valWidth = Math.Max(2000, contentWidthTwips - keyWidth);

        var tblPr = new Word.TableProperties
        {
            TableWidth = new Word.TableWidth { Width = contentWidthTwips.ToString(CultureInfo.InvariantCulture), Type = Word.TableWidthUnitValues.Dxa },
            TableBorders = new Word.TableBorders(
                new Word.TopBorder { Val = Word.BorderValues.Single, Color = theme.BorderColor, Size = 6U },
                new Word.LeftBorder { Val = Word.BorderValues.Single, Color = theme.BorderColor, Size = 6U },
                new Word.BottomBorder { Val = Word.BorderValues.Single, Color = theme.BorderColor, Size = 6U },
                new Word.RightBorder { Val = Word.BorderValues.Single, Color = theme.BorderColor, Size = 6U },
                new Word.InsideHorizontalBorder { Val = Word.BorderValues.Single, Color = theme.BorderColor, Size = 4U },
                new Word.InsideVerticalBorder { Val = Word.BorderValues.Single, Color = theme.BorderColor, Size = 4U }),
            TableLayout = new Word.TableLayout { Type = Word.TableLayoutValues.Fixed },
            TableCellMarginDefault = new Word.TableCellMarginDefault
            {
                TopMargin = new Word.TopMargin { Width = "95", Type = Word.TableWidthUnitValues.Dxa },
                TableCellLeftMargin = new Word.TableCellLeftMargin { Width = 140, Type = Word.TableWidthValues.Dxa },
                BottomMargin = new Word.BottomMargin { Width = "95", Type = Word.TableWidthUnitValues.Dxa },
                TableCellRightMargin = new Word.TableCellRightMargin { Width = 140, Type = Word.TableWidthValues.Dxa },
            },
        };

        var tbl = new Word.Table(
            tblPr,
            new Word.TableGrid(
                new Word.GridColumn { Width = keyWidth.ToString(CultureInfo.InvariantCulture) },
                new Word.GridColumn { Width = valWidth.ToString(CultureInfo.InvariantCulture) }));

        foreach (var item in items)
        {
            var keyP = new Word.Paragraph(
                new Word.ParagraphProperties(
                    new Word.SpacingBetweenLines { Before = "15", After = "15", Line = "250", LineRule = Word.LineSpacingRuleValues.Auto }));
            AppendInlineFormattedRuns(main, keyP, item.Key, theme, halfPts: 20, forceBold: true, defaultColor: theme.PrimaryColor, isHeadingFont: true);

            var valP = new Word.Paragraph(
                new Word.ParagraphProperties(
                    new Word.SpacingBetweenLines { Before = "15", After = "15", Line = "250", LineRule = Word.LineSpacingRuleValues.Auto }));
            AppendInlineFormattedRuns(main, valP, item.Value, theme, halfPts: 20);

            var keyCell = new Word.TableCell(
                new Word.TableCellProperties(
                    new Word.TableCellWidth { Width = keyWidth.ToString(CultureInfo.InvariantCulture), Type = Word.TableWidthUnitValues.Dxa },
                    new Word.Shading { Val = Word.ShadingPatternValues.Clear, Color = "auto", Fill = theme.TableZebraFill },
                    new Word.TableCellVerticalAlignment { Val = Word.TableVerticalAlignmentValues.Center }),
                keyP);

            var valCell = new Word.TableCell(
                new Word.TableCellProperties(
                    new Word.TableCellWidth { Width = valWidth.ToString(CultureInfo.InvariantCulture), Type = Word.TableWidthUnitValues.Dxa },
                    new Word.TableCellVerticalAlignment { Val = Word.TableVerticalAlignmentValues.Center }),
                valP);

            tbl.AppendChild(new Word.TableRow(new Word.TableRowProperties(new Word.CantSplit()), keyCell, valCell));
        }

        body.AppendChild(tbl);
        body.AppendChild(new Word.Paragraph(
            new Word.ParagraphProperties(new Word.SpacingBetweenLines { Before = "0", After = "120" })));
    }

    private static void RenderCallout(RenderContext ctx, DocxBlockSpec block)
    {
        var (accent, fill, titleColor) = (block.Tone ?? "info").Trim().ToLowerInvariant() switch
        {
            "warning" or "warn" => ("D97706", "FFFBEB", "92400E"),
            "danger" or "error" or "risk" => ("DC2626", "FEF2F2", "991B1B"),
            "tip" or "success" => ("059669", "ECFDF5", "065F46"),
            _ => (ctx.Theme.AccentColor, "EFF6FF", ctx.Theme.PrimaryColor),
        };

        var tblPr = new Word.TableProperties
        {
            TableWidth = new Word.TableWidth { Width = ctx.ContentWidthTwips.ToString(CultureInfo.InvariantCulture), Type = Word.TableWidthUnitValues.Dxa },
            TableBorders = new Word.TableBorders(
                new Word.TopBorder { Val = Word.BorderValues.Single, Color = fill, Size = 4U },
                new Word.LeftBorder { Val = Word.BorderValues.Single, Color = accent, Size = 24U },
                new Word.BottomBorder { Val = Word.BorderValues.Single, Color = fill, Size = 4U },
                new Word.RightBorder { Val = Word.BorderValues.Single, Color = fill, Size = 4U }),
            TableLayout = new Word.TableLayout { Type = Word.TableLayoutValues.Fixed },
            TableCellMarginDefault = new Word.TableCellMarginDefault
            {
                TopMargin = new Word.TopMargin { Width = "130", Type = Word.TableWidthUnitValues.Dxa },
                TableCellLeftMargin = new Word.TableCellLeftMargin { Width = 200, Type = Word.TableWidthValues.Dxa },
                BottomMargin = new Word.BottomMargin { Width = "130", Type = Word.TableWidthUnitValues.Dxa },
                TableCellRightMargin = new Word.TableCellRightMargin { Width = 180, Type = Word.TableWidthValues.Dxa },
            },
        };

        var tc = new Word.TableCell(
            new Word.TableCellProperties(
                new Word.TableCellWidth { Width = ctx.ContentWidthTwips.ToString(CultureInfo.InvariantCulture), Type = Word.TableWidthUnitValues.Dxa },
                new Word.Shading { Val = Word.ShadingPatternValues.Clear, Color = "auto", Fill = fill }));

        if (!string.IsNullOrWhiteSpace(block.Title))
        {
            var titleP = new Word.Paragraph(
                new Word.ParagraphProperties(
                    new Word.KeepNext(),
                    new Word.SpacingBetweenLines { Before = "0", After = "60", Line = "260", LineRule = Word.LineSpacingRuleValues.Auto }));
            AppendInlineFormattedRuns(ctx.Main, titleP, block.Title!, ctx.Theme, halfPts: 21, forceBold: true, defaultColor: titleColor, isHeadingFont: true);
            tc.AppendChild(titleP);
        }

        var bodyP = new Word.Paragraph(
            new Word.ParagraphProperties(
                new Word.SpacingBetweenLines { Before = "0", After = "0", Line = "276", LineRule = Word.LineSpacingRuleValues.Auto }));
        AppendInlineFormattedRuns(ctx.Main, bodyP, block.Text ?? "", ctx.Theme, halfPts: 20);
        tc.AppendChild(bodyP);

        var tbl = new Word.Table(
            tblPr,
            new Word.TableGrid(new Word.GridColumn { Width = ctx.ContentWidthTwips.ToString(CultureInfo.InvariantCulture) }),
            new Word.TableRow(new Word.TableRowProperties(new Word.CantSplit()), tc));

        ctx.Body.AppendChild(tbl);
        ctx.Body.AppendChild(new Word.Paragraph(
            new Word.ParagraphProperties(new Word.SpacingBetweenLines { Before = "0", After = "120" })));
    }

    private static void RenderCodeBlock(RenderContext ctx, DocxBlockSpec block)
    {
        var codeText = (block.Code ?? block.Text ?? "").Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        var tblPr = new Word.TableProperties
        {
            TableWidth = new Word.TableWidth { Width = ctx.ContentWidthTwips.ToString(CultureInfo.InvariantCulture), Type = Word.TableWidthUnitValues.Dxa },
            TableBorders = new Word.TableBorders(
                new Word.TopBorder { Val = Word.BorderValues.Single, Color = ctx.Theme.BorderColor, Size = 4U },
                new Word.LeftBorder { Val = Word.BorderValues.Single, Color = ctx.Theme.BorderColor, Size = 4U },
                new Word.BottomBorder { Val = Word.BorderValues.Single, Color = ctx.Theme.BorderColor, Size = 4U },
                new Word.RightBorder { Val = Word.BorderValues.Single, Color = ctx.Theme.BorderColor, Size = 4U }),
            TableLayout = new Word.TableLayout { Type = Word.TableLayoutValues.Fixed },
            TableCellMarginDefault = new Word.TableCellMarginDefault
            {
                TopMargin = new Word.TopMargin { Width = "120", Type = Word.TableWidthUnitValues.Dxa },
                TableCellLeftMargin = new Word.TableCellLeftMargin { Width = 160, Type = Word.TableWidthValues.Dxa },
                BottomMargin = new Word.BottomMargin { Width = "120", Type = Word.TableWidthUnitValues.Dxa },
                TableCellRightMargin = new Word.TableCellRightMargin { Width = 160, Type = Word.TableWidthValues.Dxa },
            },
        };

        var tc = new Word.TableCell(
            new Word.TableCellProperties(
                new Word.TableCellWidth { Width = ctx.ContentWidthTwips.ToString(CultureInfo.InvariantCulture), Type = Word.TableWidthUnitValues.Dxa },
                new Word.Shading { Val = Word.ShadingPatternValues.Clear, Color = "auto", Fill = ctx.Theme.CodeFill }));

        if (!string.IsNullOrWhiteSpace(block.Language))
        {
            tc.AppendChild(new Word.Paragraph(
                new Word.ParagraphProperties(
                    new Word.KeepNext(),
                    new Word.SpacingBetweenLines { Before = "0", After = "60", Line = "220", LineRule = Word.LineSpacingRuleValues.Auto }),
                new Word.Run(
                    new Word.RunProperties(
                        BuildRunFonts(ctx.Theme.MonoFont, ctx.Theme.EastAsiaBodyFont),
                        new Word.Bold(),
                        new Word.Color { Val = ctx.Theme.MutedTextColor },
                        new Word.FontSize { Val = "16" },
                        new Word.FontSizeComplexScript { Val = "16" }),
                    CreatePreservedText(block.Language!.ToUpperInvariant()))));
        }

        var lines = codeText.Split('\n');
        var codeRun = new Word.Run(
            new Word.RunProperties(
                BuildRunFonts(ctx.Theme.MonoFont, ctx.Theme.EastAsiaBodyFont),
                new Word.Color { Val = "0F172A" },
                new Word.FontSize { Val = "18" },
                new Word.FontSizeComplexScript { Val = "18" }));

        for (var i = 0; i < lines.Length; i++)
        {
            if (i > 0)
            {
                codeRun.AppendChild(new Word.Break());
            }
            codeRun.AppendChild(CreatePreservedText(lines[i]));
        }

        tc.AppendChild(new Word.Paragraph(
            new Word.ParagraphProperties(
                new Word.SpacingBetweenLines { Before = "0", After = "0", Line = "250", LineRule = Word.LineSpacingRuleValues.Auto }),
            codeRun));

        ctx.Body.AppendChild(new Word.Table(
            tblPr,
            new Word.TableGrid(new Word.GridColumn { Width = ctx.ContentWidthTwips.ToString(CultureInfo.InvariantCulture) }),
            new Word.TableRow(tc)));
        ctx.Body.AppendChild(new Word.Paragraph(
            new Word.ParagraphProperties(new Word.SpacingBetweenLines { Before = "0", After = "120" })));
    }

    private static void RenderKpiCards(RenderContext ctx, List<DocxKpiCardItem> cards)
    {
        var count = Math.Clamp(cards.Count, 1, 6);
        var slice = cards.Take(count).ToList();
        var colWidth = ctx.ContentWidthTwips / count;

        var tblPr = new Word.TableProperties
        {
            TableWidth = new Word.TableWidth { Width = (colWidth * count).ToString(CultureInfo.InvariantCulture), Type = Word.TableWidthUnitValues.Dxa },
            TableBorders = new Word.TableBorders(
                new Word.TopBorder { Val = Word.BorderValues.Single, Color = ctx.Theme.BorderColor, Size = 6U },
                new Word.LeftBorder { Val = Word.BorderValues.Single, Color = ctx.Theme.BorderColor, Size = 6U },
                new Word.BottomBorder { Val = Word.BorderValues.Single, Color = ctx.Theme.BorderColor, Size = 6U },
                new Word.RightBorder { Val = Word.BorderValues.Single, Color = ctx.Theme.BorderColor, Size = 6U },
                new Word.InsideHorizontalBorder { Val = Word.BorderValues.None },
                new Word.InsideVerticalBorder { Val = Word.BorderValues.Single, Color = ctx.Theme.BorderColor, Size = 6U }),
            TableLayout = new Word.TableLayout { Type = Word.TableLayoutValues.Fixed },
            TableCellMarginDefault = new Word.TableCellMarginDefault
            {
                TopMargin = new Word.TopMargin { Width = "140", Type = Word.TableWidthUnitValues.Dxa },
                TableCellLeftMargin = new Word.TableCellLeftMargin { Width = 160, Type = Word.TableWidthValues.Dxa },
                BottomMargin = new Word.BottomMargin { Width = "140", Type = Word.TableWidthUnitValues.Dxa },
                TableCellRightMargin = new Word.TableCellRightMargin { Width = 160, Type = Word.TableWidthValues.Dxa },
            },
        };

        var grid = new Word.TableGrid(
            Enumerable.Range(0, count).Select(_ => new Word.GridColumn { Width = colWidth.ToString(CultureInfo.InvariantCulture) }));
        var row = new Word.TableRow(new Word.TableRowProperties(new Word.CantSplit()));

        foreach (var card in slice)
        {
            var tc = new Word.TableCell(
                new Word.TableCellProperties(
                    new Word.TableCellWidth { Width = colWidth.ToString(CultureInfo.InvariantCulture), Type = Word.TableWidthUnitValues.Dxa },
                    new Word.TableCellBorders(
                        new Word.TopBorder { Val = Word.BorderValues.Single, Color = ctx.Theme.AccentColor, Size = 16U }),
                    new Word.Shading { Val = Word.ShadingPatternValues.Clear, Color = "auto", Fill = ctx.Theme.TableZebraFill }));

            tc.AppendChild(new Word.Paragraph(
                new Word.ParagraphProperties(new Word.SpacingBetweenLines { Before = "0", After = "40", Line = "220", LineRule = Word.LineSpacingRuleValues.Auto }),
                new Word.Run(
                    new Word.RunProperties(
                        BuildRunFonts(ctx.Theme.LatinBodyFont, ctx.Theme.EastAsiaBodyFont),
                        new Word.Color { Val = ctx.Theme.MutedTextColor },
                        new Word.FontSize { Val = "18" },
                        new Word.FontSizeComplexScript { Val = "18" }),
                    CreatePreservedText(card.Label))));

            tc.AppendChild(new Word.Paragraph(
                new Word.ParagraphProperties(new Word.SpacingBetweenLines { Before = "0", After = "30", Line = "280", LineRule = Word.LineSpacingRuleValues.Auto }),
                new Word.Run(
                    new Word.RunProperties(
                        BuildRunFonts(ctx.Theme.LatinHeadingFont, ctx.Theme.EastAsiaHeadingFont),
                        new Word.Bold(),
                        new Word.Color { Val = ctx.Theme.PrimaryColor },
                        new Word.FontSize { Val = "34" },
                        new Word.FontSizeComplexScript { Val = "34" }),
                    CreatePreservedText(card.Value))));

            if (!string.IsNullOrWhiteSpace(card.Delta))
            {
                tc.AppendChild(new Word.Paragraph(
                    new Word.ParagraphProperties(new Word.SpacingBetweenLines { Before = "0", After = "0", Line = "220", LineRule = Word.LineSpacingRuleValues.Auto }),
                    new Word.Run(
                        new Word.RunProperties(
                            BuildRunFonts(ctx.Theme.LatinBodyFont, ctx.Theme.EastAsiaBodyFont),
                            new Word.Bold(),
                            new Word.Color { Val = ctx.Theme.AccentColor },
                            new Word.FontSize { Val = "18" },
                            new Word.FontSizeComplexScript { Val = "18" }),
                        CreatePreservedText(card.Delta!))));
            }

            row.AppendChild(tc);
        }

        ctx.Body.AppendChild(new Word.Table(tblPr, grid, row));
        ctx.Body.AppendChild(new Word.Paragraph(
            new Word.ParagraphProperties(new Word.SpacingBetweenLines { Before = "0", After = "140" })));
    }

    private static void RenderSignatureBlock(RenderContext ctx, DocxBlockSpec block)
    {
        var colW = ctx.ContentWidthTwips / 2;
        var tblPr = new Word.TableProperties
        {
            TableWidth = new Word.TableWidth { Width = (colW * 2).ToString(CultureInfo.InvariantCulture), Type = Word.TableWidthUnitValues.Dxa },
            TableBorders = new Word.TableBorders(
                new Word.TopBorder { Val = Word.BorderValues.None },
                new Word.LeftBorder { Val = Word.BorderValues.None },
                new Word.BottomBorder { Val = Word.BorderValues.None },
                new Word.RightBorder { Val = Word.BorderValues.None },
                new Word.InsideHorizontalBorder { Val = Word.BorderValues.None },
                new Word.InsideVerticalBorder { Val = Word.BorderValues.None }),
            TableLayout = new Word.TableLayout { Type = Word.TableLayoutValues.Fixed },
            TableCellMarginDefault = new Word.TableCellMarginDefault
            {
                TopMargin = new Word.TopMargin { Width = "200", Type = Word.TableWidthUnitValues.Dxa },
                TableCellLeftMargin = new Word.TableCellLeftMargin { Width = 120, Type = Word.TableWidthValues.Dxa },
                BottomMargin = new Word.BottomMargin { Width = "120", Type = Word.TableWidthUnitValues.Dxa },
                TableCellRightMargin = new Word.TableCellRightMargin { Width = 240, Type = Word.TableWidthValues.Dxa },
            },
        };

        Word.TableCell MakePartyCell(string party, string? dateText)
        {
            var tc = new Word.TableCell(
                new Word.TableCellProperties(
                    new Word.TableCellWidth { Width = colW.ToString(CultureInfo.InvariantCulture), Type = Word.TableWidthUnitValues.Dxa }));
            var p1 = new Word.Paragraph(
                new Word.ParagraphProperties(new Word.SpacingBetweenLines { Before = "120", After = "360" }));
            AppendInlineFormattedRuns(ctx.Main, p1, party, ctx.Theme, forceBold: true, defaultColor: ctx.Theme.PrimaryColor);
            tc.AppendChild(p1);

            var p2 = new Word.Paragraph(
                new Word.ParagraphProperties(new Word.SpacingBetweenLines { Before = "0", After = "160" }));
            AppendInlineFormattedRuns(ctx.Main, p2, "授权签字 / 盖章：____________________", ctx.Theme);
            tc.AppendChild(p2);

            var p3 = new Word.Paragraph(
                new Word.ParagraphProperties(new Word.SpacingBetweenLines { Before = "0", After = "0" }));
            AppendInlineFormattedRuns(ctx.Main, p3, $"日期：{dateText ?? "____ 年 __ 月 __ 日"}", ctx.Theme, defaultColor: ctx.Theme.MutedTextColor);
            tc.AppendChild(p3);
            return tc;
        }

        ctx.Body.AppendChild(new Word.Table(
            tblPr,
            new Word.TableGrid(
                new Word.GridColumn { Width = colW.ToString(CultureInfo.InvariantCulture) },
                new Word.GridColumn { Width = colW.ToString(CultureInfo.InvariantCulture) }),
            new Word.TableRow(
                new Word.TableRowProperties(new Word.CantSplit()),
                MakePartyCell(block.LeftParty ?? "甲方（委托方）", block.DateText),
                MakePartyCell(block.RightParty ?? "乙方（承建方）", block.DateText))));
    }

    private static void RenderImageBlock(RenderContext ctx, DocxBlockSpec block)
    {
        byte[] bytes;
        string mime;

        if (!string.IsNullOrWhiteSpace(block.DataBase64))
        {
            bytes = Convert.FromBase64String(block.DataBase64.Trim());
            mime = block.MimeType ?? DetectMimeFromBytes(bytes);
        }
        else if (!string.IsNullOrWhiteSpace(block.Path))
        {
            var resolved = Path.IsPathRooted(block.Path)
                ? block.Path!
                : Path.GetFullPath(Path.Combine(ctx.BaseDir, block.Path!));
            if (!File.Exists(resolved))
            {
                throw new InvalidOperationException($"image file not found: {resolved}");
            }
            bytes = File.ReadAllBytes(resolved);
            mime = block.MimeType ?? DetectMimeFromBytes(bytes);
        }
        else
        {
            throw new InvalidOperationException("image block requires 'path' or 'dataBase64'");
        }

        if (bytes.Length == 0 || bytes.Length > MaxDocxImageBytes)
        {
            throw new InvalidOperationException("image bytes exceed 16 MiB bound");
        }

        var (natW, natH) = DetectImageDimensions(bytes, mime);
        var wPx = block.WidthPx is > 0 ? block.WidthPx.Value : natW;
        var hPx = block.HeightPx is > 0 ? block.HeightPx.Value : natH;
        if (block.WidthPx is > 0 && block.HeightPx is null && natW > 0)
        {
            hPx = Math.Max(1, (int)Math.Round((double)wPx * natH / natW));
        }

        var cx = wPx * EmusPerPixel;
        var cy = hPx * EmusPerPixel;
        var maxWidthEmus = block.MaxWidthMm is > 0
            ? (long)Math.Round(block.MaxWidthMm.Value * EmusPerMm)
            : (long)Math.Round((ctx.ContentWidthTwips / TwipsPerMm) * EmusPerMm);
        if (cx > maxWidthEmus && cx > 0)
        {
            var scale = (double)maxWidthEmus / cx;
            cx = maxWidthEmus;
            cy = Math.Max(EmusPerPixel, (long)Math.Round(cy * scale));
        }

        var partType = mime == "image/jpeg" ? ImagePartType.Jpeg : ImagePartType.Png;
        var imagePart = ctx.Main.AddImagePart(partType);
        using (var ms = new MemoryStream(bytes))
        {
            imagePart.FeedData(ms);
        }
        var relId = ctx.Main.GetIdOfPart(imagePart);
        var imgNum = ctx.NextImageIndex();
        var docPrId = ctx.NextDocPrId();
        var name = $"Figure {imgNum}";
        var alt = block.Caption ?? block.Title ?? name;

        var drawing = new Word.Drawing(
            new Wp.Inline(
                new Wp.Extent { Cx = cx, Cy = cy },
                new Wp.EffectExtent { LeftEdge = 0L, TopEdge = 0L, RightEdge = 0L, BottomEdge = 0L },
                new Wp.DocProperties { Id = docPrId, Name = name, Description = alt },
                new Wp.NonVisualGraphicFrameDrawingProperties(
                    new Drawing.GraphicFrameLocks { NoChangeAspect = true }),
                new Drawing.Graphic(
                    new Drawing.GraphicData(
                        new Pic.Picture(
                            new Pic.NonVisualPictureProperties(
                                new Pic.NonVisualDrawingProperties { Id = 0U, Name = name },
                                new Pic.NonVisualPictureDrawingProperties()),
                            new Pic.BlipFill(
                                new Drawing.Blip
                                {
                                    Embed = relId,
                                    CompressionState = Drawing.BlipCompressionValues.Print,
                                },
                                new Drawing.Stretch(new Drawing.FillRectangle())),
                            new Pic.ShapeProperties(
                                new Drawing.Transform2D(
                                    new Drawing.Offset { X = 0L, Y = 0L },
                                    new Drawing.Extents { Cx = cx, Cy = cy }),
                                new Drawing.PresetGeometry(new Drawing.AdjustValueList())
                                {
                                    Preset = Drawing.ShapeTypeValues.Rectangle,
                                }))
                    )
                    {
                        Uri = "http://schemas.openxmlformats.org/drawingml/2006/picture",
                    })
            )
            {
                DistanceFromTop = 0U,
                DistanceFromBottom = 0U,
                DistanceFromLeft = 0U,
                DistanceFromRight = 0U,
            });

        var jc = ParseJustification(block.Align) ?? Word.JustificationValues.Center;
        var imgP = new Word.Paragraph(
            new Word.ParagraphProperties(
                new Word.KeepNext(),
                new Word.SpacingBetweenLines { Before = "120", After = string.IsNullOrWhiteSpace(block.Caption) ? "160" : "40" },
                new Word.Justification { Val = jc }),
            new Word.Run(drawing));
        ctx.Body.AppendChild(imgP);

        if (!string.IsNullOrWhiteSpace(block.Caption))
        {
            var capP = new Word.Paragraph(
                new Word.ParagraphProperties(
                    new Word.ParagraphStyleId { Val = "Caption" },
                    new Word.Justification { Val = jc }));
            AppendInlineFormattedRuns(ctx.Main, capP, block.Caption!, ctx.Theme, halfPts: 18, defaultColor: ctx.Theme.MutedTextColor);
            ctx.Body.AppendChild(capP);
        }
    }

    private static string DetectMimeFromBytes(byte[] bytes)
    {
        if (bytes.Length >= 8
            && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
        {
            return "image/png";
        }
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
        {
            return "image/jpeg";
        }
        throw new InvalidOperationException("only PNG and JPEG images are supported");
    }

    private static (int Width, int Height) DetectImageDimensions(byte[] bytes, string mime)
    {
        if (mime == "image/png" && bytes.Length >= 24)
        {
            var w = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
            var h = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
            if (w > 0 && h > 0) return (w, h);
        }
        else if (mime == "image/jpeg" && bytes.Length >= 4)
        {
            var i = 2;
            while (i + 9 < bytes.Length)
            {
                if (bytes[i] != 0xFF) { i++; continue; }
                var marker = bytes[i + 1];
                if (marker == 0xFF) { i++; continue; }
                if (marker is 0xD8 or 0xD9) { i += 2; continue; }
                var segLen = (bytes[i + 2] << 8) | bytes[i + 3];
                if (segLen < 2 || i + 2 + segLen > bytes.Length) break;
                if (marker is 0xC0 or 0xC1 or 0xC2)
                {
                    var h = (bytes[i + 5] << 8) | bytes[i + 6];
                    var w = (bytes[i + 7] << 8) | bytes[i + 8];
                    if (w > 0 && h > 0) return (w, h);
                }
                i += 2 + segLen;
            }
        }
        return (480, 320);
    }

    private static Word.JustificationValues? ParseJustification(string? align)
    {
        return align?.Trim().ToLowerInvariant() switch
        {
            "center" or "centre" => Word.JustificationValues.Center,
            "right" or "end" => Word.JustificationValues.Right,
            "justify" or "both" => Word.JustificationValues.Both,
            "left" or "start" => Word.JustificationValues.Left,
            _ => null,
        };
    }

    private static void AppendExplicitRun(
        MainDocumentPart main,
        Word.Paragraph paragraph,
        DocxRunSpec spec,
        DocxThemePalette theme)
    {
        var isCode = spec.Code == true;
        var rPr = new Word.RunProperties(
            BuildRunFonts(
                isCode ? theme.MonoFont : theme.LatinBodyFont,
                theme.EastAsiaBodyFont));

        if (spec.Bold == true)
        {
            rPr.AppendChild(new Word.Bold());
            rPr.AppendChild(new Word.BoldComplexScript());
        }
        if (spec.Italic == true)
        {
            rPr.AppendChild(new Word.Italic());
            rPr.AppendChild(new Word.ItalicComplexScript());
        }
        if (spec.Strike == true)
        {
            rPr.AppendChild(new Word.Strike());
        }

        var hasLink = !string.IsNullOrWhiteSpace(spec.Url)
            && Uri.TryCreate(spec.Url.Trim(), UriKind.Absolute, out var linkUri)
            && (linkUri.Scheme == Uri.UriSchemeHttps || linkUri.Scheme == Uri.UriSchemeHttp || linkUri.Scheme == Uri.UriSchemeMailto);
        var defaultColor = hasLink ? theme.AccentColor : theme.BodyTextColor;
        rPr.AppendChild(new Word.Color { Val = NormalizeHexColor(spec.Color, defaultColor) });

        var halfPts = spec.FontSizePt is > 0
            ? (int)Math.Round(spec.FontSizePt.Value * 2.0)
            : (isCode ? Math.Max(16, theme.BodyHalfPts - 2) : theme.BodyHalfPts);
        rPr.AppendChild(new Word.FontSize { Val = halfPts.ToString(CultureInfo.InvariantCulture) });
        rPr.AppendChild(new Word.FontSizeComplexScript { Val = halfPts.ToString(CultureInfo.InvariantCulture) });

        if (spec.Underline == true || hasLink)
        {
            rPr.AppendChild(new Word.Underline { Val = Word.UnderlineValues.Single });
        }

        var fill = !string.IsNullOrWhiteSpace(spec.Fill)
            ? NormalizeHexColor(spec.Fill, "")
            : (isCode ? theme.CodeFill : "");
        if (!string.IsNullOrEmpty(fill))
        {
            rPr.AppendChild(new Word.Shading { Val = Word.ShadingPatternValues.Clear, Color = "auto", Fill = fill });
        }

        var run = BuildMultilineRun(rPr, spec.Text ?? "");
        if (hasLink && Uri.TryCreate(spec.Url!.Trim(), UriKind.Absolute, out var validUri))
        {
            var rel = main.AddHyperlinkRelationship(validUri, true);
            paragraph.AppendChild(new Word.Hyperlink(run)
            {
                Id = rel.Id,
                History = OnOffValue.FromBoolean(true),
            });
        }
        else
        {
            paragraph.AppendChild(run);
        }
    }

    internal static void AppendInlineFormattedRuns(
        MainDocumentPart main,
        Word.Paragraph paragraph,
        string text,
        DocxThemePalette theme,
        int? halfPts = null,
        bool forceBold = false,
        string? defaultColor = null,
        bool isHeadingFont = false)
    {
        if (string.IsNullOrEmpty(text)) return;

        var baseHalfPts = halfPts ?? theme.BodyHalfPts;
        var baseColor = defaultColor ?? theme.BodyTextColor;
        var latinFont = isHeadingFont ? theme.LatinHeadingFont : theme.LatinBodyFont;
        var eastAsiaFont = isHeadingFont ? theme.EastAsiaHeadingFont : theme.EastAsiaBodyFont;

        foreach (var token in TokenizeInlineMarkdown(text))
        {
            var rPr = new Word.RunProperties(
                BuildRunFonts(
                    token.Code ? theme.MonoFont : latinFont,
                    eastAsiaFont));

            if (forceBold || token.Bold)
            {
                rPr.AppendChild(new Word.Bold());
                rPr.AppendChild(new Word.BoldComplexScript());
            }
            if (token.Italic)
            {
                rPr.AppendChild(new Word.Italic());
                rPr.AppendChild(new Word.ItalicComplexScript());
            }
            if (token.Strike)
            {
                rPr.AppendChild(new Word.Strike());
            }

            Uri? validLink = null;
            if (!string.IsNullOrEmpty(token.Url)
                && Uri.TryCreate(token.Url, UriKind.Absolute, out var parsed)
                && (parsed.Scheme == Uri.UriSchemeHttps || parsed.Scheme == Uri.UriSchemeHttp || parsed.Scheme == Uri.UriSchemeMailto))
            {
                validLink = parsed;
            }

            var color = validLink is not null ? theme.AccentColor : (token.Code ? "0F172A" : baseColor);
            rPr.AppendChild(new Word.Color { Val = color });

            var sz = token.Code ? Math.Max(16, baseHalfPts - 2) : baseHalfPts;
            rPr.AppendChild(new Word.FontSize { Val = sz.ToString(CultureInfo.InvariantCulture) });
            rPr.AppendChild(new Word.FontSizeComplexScript { Val = sz.ToString(CultureInfo.InvariantCulture) });

            if (validLink is not null)
            {
                rPr.AppendChild(new Word.Underline { Val = Word.UnderlineValues.Single });
            }
            if (token.Code)
            {
                rPr.AppendChild(new Word.Shading { Val = Word.ShadingPatternValues.Clear, Color = "auto", Fill = theme.CodeFill });
            }

            var run = BuildMultilineRun(rPr, token.Text);
            if (validLink is not null)
            {
                var rel = main.AddHyperlinkRelationship(validLink, true);
                paragraph.AppendChild(new Word.Hyperlink(run)
                {
                    Id = rel.Id,
                    History = OnOffValue.FromBoolean(true),
                });
            }
            else
            {
                paragraph.AppendChild(run);
            }
        }
    }

    private static Word.Run BuildMultilineRun(Word.RunProperties rPr, string raw)
    {
        var run = new Word.Run(rPr);
        var normalized = raw.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        var lines = normalized.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            if (i > 0)
            {
                run.AppendChild(new Word.Break());
            }
            run.AppendChild(CreatePreservedText(lines[i]));
        }
        return run;
    }

    private readonly record struct InlineToken(
        string Text,
        bool Bold,
        bool Italic,
        bool Strike,
        bool Code,
        string? Url);

    private static List<InlineToken> TokenizeInlineMarkdown(string input)
    {
        var tokens = new List<InlineToken>();
        var i = 0;
        var plainStart = 0;

        void FlushPlain(int end)
        {
            if (end > plainStart)
            {
                tokens.Add(new InlineToken(input[plainStart..end], false, false, false, false, null));
            }
        }

        while (i < input.Length)
        {
            if (input[i] == '`')
            {
                var close = input.IndexOf('`', i + 1);
                if (close > i + 1)
                {
                    FlushPlain(i);
                    tokens.Add(new InlineToken(input[(i + 1)..close], false, false, false, true, null));
                    i = close + 1;
                    plainStart = i;
                    continue;
                }
            }

            if (i + 3 < input.Length && input[i] == '*' && input[i + 1] == '*')
            {
                var close = input.IndexOf("**", i + 2, StringComparison.Ordinal);
                if (close > i + 2)
                {
                    FlushPlain(i);
                    tokens.Add(new InlineToken(input[(i + 2)..close], true, false, false, false, null));
                    i = close + 2;
                    plainStart = i;
                    continue;
                }
            }

            if (i + 3 < input.Length && input[i] == '~' && input[i + 1] == '~')
            {
                var close = input.IndexOf("~~", i + 2, StringComparison.Ordinal);
                if (close > i + 2)
                {
                    FlushPlain(i);
                    tokens.Add(new InlineToken(input[(i + 2)..close], false, false, true, false, null));
                    i = close + 2;
                    plainStart = i;
                    continue;
                }
            }

            if (input[i] == '*' && (i + 1 < input.Length && input[i + 1] != '*' && !char.IsWhiteSpace(input[i + 1])))
            {
                var close = input.IndexOf('*', i + 1);
                if (close > i + 1)
                {
                    FlushPlain(i);
                    tokens.Add(new InlineToken(input[(i + 1)..close], false, true, false, false, null));
                    i = close + 1;
                    plainStart = i;
                    continue;
                }
            }

            if (input[i] == '[')
            {
                var closeBracket = input.IndexOf(']', i + 1);
                if (closeBracket > i + 1 && closeBracket + 1 < input.Length && input[closeBracket + 1] == '(')
                {
                    var closeParen = input.IndexOf(')', closeBracket + 2);
                    if (closeParen > closeBracket + 2)
                    {
                        var label = input[(i + 1)..closeBracket];
                        var url = input[(closeBracket + 2)..closeParen].Trim();
                        FlushPlain(i);
                        var isBoldLabel = label.Length > 4 && label.StartsWith("**", StringComparison.Ordinal) && label.EndsWith("**", StringComparison.Ordinal);
                        if (isBoldLabel) label = label[2..^2];
                        tokens.Add(new InlineToken(label, isBoldLabel, false, false, false, url));
                        i = closeParen + 1;
                        plainStart = i;
                        continue;
                    }
                }
            }

            i++;
        }

        FlushPlain(input.Length);
        return tokens;
    }

    internal static List<DocxBlockSpec> ParseMarkdownToBlocks(string markdown)
    {
        var result = new List<DocxBlockSpec>();
        var lines = markdown.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
        var i = 0;

        while (i < lines.Length)
        {
            var raw = lines[i];
            var trimmed = raw.Trim();

            if (trimmed.Length == 0)
            {
                i++;
                continue;
            }

            // Fenced code block
            if (trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                var lang = trimmed[3..].Trim();
                i++;
                var codeLines = new List<string>();
                while (i < lines.Length && !lines[i].TrimStart().StartsWith("```", StringComparison.Ordinal))
                {
                    codeLines.Add(lines[i]);
                    i++;
                }
                if (i < lines.Length) i++;
                result.Add(new DocxBlockSpec
                {
                    Type = "code_block",
                    Language = string.IsNullOrEmpty(lang) ? null : lang,
                    Code = string.Join("\n", codeLines),
                });
                continue;
            }

            // Horizontal divider
            if (trimmed is "---" or "***" or "___")
            {
                result.Add(new DocxBlockSpec { Type = "divider" });
                i++;
                continue;
            }

            // ATX Heading
            if (trimmed[0] == '#')
            {
                var hashes = 0;
                while (hashes < trimmed.Length && trimmed[hashes] == '#') hashes++;
                if (hashes <= 6 && hashes < trimmed.Length && trimmed[hashes] == ' ')
                {
                    result.Add(new DocxBlockSpec
                    {
                        Type = "heading",
                        Level = Math.Min(4, hashes),
                        Text = trimmed[(hashes + 1)..].Trim(),
                    });
                    i++;
                    continue;
                }
            }

            // Markdown pipe table
            if (trimmed.StartsWith('|') && i + 1 < lines.Length && IsMarkdownTableSeparator(lines[i + 1].Trim()))
            {
                var headers = SplitMarkdownTableRow(trimmed);
                var aligns = ParseMarkdownTableAlignments(lines[i + 1].Trim(), headers.Count);
                i += 2;
                var rows = new List<List<string>>();
                while (i < lines.Length && lines[i].Trim().StartsWith('|'))
                {
                    rows.Add(SplitMarkdownTableRow(lines[i].Trim()));
                    i++;
                }
                result.Add(new DocxBlockSpec
                {
                    Type = "table",
                    Columns = headers.Select((h, idx) => new DocxTableColumnSpec
                    {
                        Header = h,
                        Align = idx < aligns.Count ? aligns[idx] : null,
                    }).ToList(),
                    Rows = rows,
                });
                continue;
            }

            // Blockquote / Callout
            if (trimmed.StartsWith('>'))
            {
                var quoteLines = new List<string>();
                while (i < lines.Length && lines[i].TrimStart().StartsWith('>'))
                {
                    var q = lines[i].TrimStart()[1..];
                    if (q.StartsWith(' ')) q = q[1..];
                    quoteLines.Add(q);
                    i++;
                }
                string? title = null;
                var tone = "info";
                if (quoteLines.Count > 0 && quoteLines[0].StartsWith("[!", StringComparison.Ordinal))
                {
                    var endTag = quoteLines[0].IndexOf(']');
                    if (endTag > 2)
                    {
                        var tag = quoteLines[0][2..endTag].Trim().ToLowerInvariant();
                        tone = tag switch
                        {
                            "warning" or "caution" => "warning",
                            "important" or "danger" => "danger",
                            "tip" => "tip",
                            _ => "info",
                        };
                        var rest = quoteLines[0][(endTag + 1)..].Trim();
                        title = string.IsNullOrEmpty(rest) ? tag.ToUpperInvariant() : rest;
                        quoteLines.RemoveAt(0);
                    }
                }
                result.Add(new DocxBlockSpec
                {
                    Type = "callout",
                    Tone = tone,
                    Title = title,
                    Text = string.Join("\n", quoteLines).Trim(),
                });
                continue;
            }

            // Unordered list
            if (TryParseBulletLine(raw, out _, out _))
            {
                var items = new List<DocxListItemSpec>();
                while (i < lines.Length && TryParseBulletLine(lines[i], out var lvl, out var itemText))
                {
                    items.Add(new DocxListItemSpec { Level = lvl, Text = itemText });
                    i++;
                }
                result.Add(new DocxBlockSpec { Type = "bullet_list", RichItems = items });
                continue;
            }

            // Ordered list
            if (TryParseOrderedLine(raw, out _, out _))
            {
                var items = new List<DocxListItemSpec>();
                while (i < lines.Length && TryParseOrderedLine(lines[i], out var lvl, out var itemText))
                {
                    items.Add(new DocxListItemSpec { Level = lvl, Text = itemText });
                    i++;
                }
                result.Add(new DocxBlockSpec { Type = "ordered_list", RichItems = items });
                continue;
            }

            // Regular paragraph (coalesce consecutive plain lines)
            var paraLines = new List<string> { trimmed };
            i++;
            while (i < lines.Length)
            {
                var nextRaw = lines[i];
                var nextTrim = nextRaw.Trim();
                if (nextTrim.Length == 0
                    || nextTrim.StartsWith("```", StringComparison.Ordinal)
                    || nextTrim is "---" or "***" or "___"
                    || nextTrim[0] == '#'
                    || nextTrim.StartsWith('|')
                    || nextTrim.StartsWith('>')
                    || TryParseBulletLine(nextRaw, out _, out _)
                    || TryParseOrderedLine(nextRaw, out _, out _))
                {
                    break;
                }
                paraLines.Add(nextTrim);
                i++;
            }
            result.Add(new DocxBlockSpec
            {
                Type = "paragraph",
                Text = string.Join(" ", paraLines),
            });
        }

        return result;
    }

    private static bool TryParseBulletLine(string raw, out int level, out string text)
    {
        level = 0;
        text = "";
        var spaces = 0;
        while (spaces < raw.Length && (raw[spaces] == ' ' || raw[spaces] == '\t'))
        {
            spaces += raw[spaces] == '\t' ? 2 : 1;
        }
        var rest = raw.TrimStart();
        if (rest.Length >= 2 && rest[0] is '-' or '*' or '+' && rest[1] == ' ')
        {
            level = Math.Clamp(spaces / 2, 0, 2);
            text = rest[2..].Trim();
            return true;
        }
        return false;
    }

    private static bool TryParseOrderedLine(string raw, out int level, out string text)
    {
        level = 0;
        text = "";
        var spaces = 0;
        var idx = 0;
        while (idx < raw.Length && (raw[idx] == ' ' || raw[idx] == '\t'))
        {
            spaces += raw[idx] == '\t' ? 2 : 1;
            idx++;
        }
        var digitStart = idx;
        while (idx < raw.Length && char.IsAsciiDigit(raw[idx])) idx++;
        if (idx > digitStart && idx + 1 < raw.Length && raw[idx] is '.' or ')' && raw[idx + 1] == ' ')
        {
            level = Math.Clamp(spaces / 2, 0, 2);
            text = raw[(idx + 2)..].Trim();
            return true;
        }
        return false;
    }

    private static bool IsMarkdownTableSeparator(string line)
    {
        if (!line.StartsWith('|')) return false;
        var cells = SplitMarkdownTableRow(line);
        return cells.Count > 0 && cells.All(c =>
        {
            var t = c.Trim();
            if (t.StartsWith(':')) t = t[1..];
            if (t.EndsWith(':')) t = t[..^1];
            return t.Length >= 3 && t.All(ch => ch == '-');
        });
    }

    private static List<string> SplitMarkdownTableRow(string line)
    {
        var trimmed = line.Trim();
        if (trimmed.StartsWith('|')) trimmed = trimmed[1..];
        if (trimmed.EndsWith('|')) trimmed = trimmed[..^1];
        return trimmed.Split('|').Select(c => c.Trim()).ToList();
    }

    private static List<string?> ParseMarkdownTableAlignments(string line, int expectedCount)
    {
        var cells = SplitMarkdownTableRow(line);
        var list = new List<string?>(expectedCount);
        for (var i = 0; i < expectedCount; i++)
        {
            var raw = i < cells.Count ? cells[i].Trim() : "";
            var left = raw.StartsWith(':');
            var right = raw.EndsWith(':');
            list.Add((left, right) switch
            {
                (true, true) => "center",
                (false, true) => "right",
                (true, false) => "left",
                _ => null,
            });
        }
        return list;
    }
}

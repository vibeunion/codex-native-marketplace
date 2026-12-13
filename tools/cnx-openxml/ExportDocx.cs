using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using Word = DocumentFormat.OpenXml.Wordprocessing;

namespace Cnx.OpenXml;

internal sealed class ExportDocxSpec
{
    [JsonPropertyName("theme")]
    public string? Theme { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("subtitle")]
    public string? Subtitle { get; set; }

    [JsonPropertyName("author")]
    public string? Author { get; set; }

    [JsonPropertyName("subject")]
    public string? Subject { get; set; }

    [JsonPropertyName("language")]
    public string? Language { get; set; }

    [JsonPropertyName("pageSize")]
    public string? PageSize { get; set; }

    [JsonPropertyName("orientation")]
    public string? Orientation { get; set; }

    [JsonPropertyName("marginsMm")]
    public DocxMarginsSpec? MarginsMm { get; set; }

    [JsonPropertyName("firstLineIndentChars")]
    public double? FirstLineIndentChars { get; set; }

    [JsonPropertyName("cover")]
    public DocxCoverSpec? Cover { get; set; }

    [JsonPropertyName("toc")]
    public bool? Toc { get; set; }

    [JsonPropertyName("tocTitle")]
    public string? TocTitle { get; set; }

    [JsonPropertyName("headerText")]
    public string? HeaderText { get; set; }

    [JsonPropertyName("footerText")]
    public string? FooterText { get; set; }

    [JsonPropertyName("pageNumbers")]
    public bool? PageNumbers { get; set; }

    [JsonPropertyName("markdown")]
    public string? Markdown { get; set; }

    [JsonPropertyName("blocks")]
    public List<DocxBlockSpec>? Blocks { get; set; }
}

internal sealed class DocxMarginsSpec
{
    [JsonPropertyName("top")]
    public double? Top { get; set; }

    [JsonPropertyName("bottom")]
    public double? Bottom { get; set; }

    [JsonPropertyName("left")]
    public double? Left { get; set; }

    [JsonPropertyName("right")]
    public double? Right { get; set; }
}

internal sealed class DocxCoverSpec
{
    [JsonPropertyName("badge")]
    public string? Badge { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = "";

    [JsonPropertyName("subtitle")]
    public string? Subtitle { get; set; }

    [JsonPropertyName("metadata")]
    public List<DocxKeyValueItem>? Metadata { get; set; }

    [JsonPropertyName("pageBreakAfter")]
    public bool? PageBreakAfter { get; set; }
}

internal sealed class DocxKeyValueItem
{
    [JsonPropertyName("key")]
    public string Key { get; set; } = "";

    [JsonPropertyName("value")]
    public string Value { get; set; } = "";
}

internal sealed class DocxKpiCardItem
{
    [JsonPropertyName("label")]
    public string Label { get; set; } = "";

    [JsonPropertyName("value")]
    public string Value { get; set; } = "";

    [JsonPropertyName("delta")]
    public string? Delta { get; set; }
}

internal sealed class DocxRunSpec
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = "";

    [JsonPropertyName("bold")]
    public bool? Bold { get; set; }

    [JsonPropertyName("italic")]
    public bool? Italic { get; set; }

    [JsonPropertyName("underline")]
    public bool? Underline { get; set; }

    [JsonPropertyName("strike")]
    public bool? Strike { get; set; }

    [JsonPropertyName("code")]
    public bool? Code { get; set; }

    [JsonPropertyName("color")]
    public string? Color { get; set; }

    [JsonPropertyName("fill")]
    public string? Fill { get; set; }

    [JsonPropertyName("fontSizePt")]
    public double? FontSizePt { get; set; }

    [JsonPropertyName("url")]
    public string? Url { get; set; }
}

internal sealed class DocxListItemSpec
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = "";

    [JsonPropertyName("level")]
    public int? Level { get; set; }

    [JsonPropertyName("children")]
    public List<DocxListItemSpec>? Children { get; set; }
}

internal sealed class DocxTableColumnSpec
{
    [JsonPropertyName("header")]
    public string Header { get; set; } = "";

    [JsonPropertyName("widthPct")]
    public double? WidthPct { get; set; }

    [JsonPropertyName("align")]
    public string? Align { get; set; }
}

internal sealed class DocxTableCellSpec
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = "";

    [JsonPropertyName("bold")]
    public bool? Bold { get; set; }

    [JsonPropertyName("color")]
    public string? Color { get; set; }

    [JsonPropertyName("fill")]
    public string? Fill { get; set; }

    [JsonPropertyName("align")]
    public string? Align { get; set; }

    [JsonPropertyName("colSpan")]
    public int? ColSpan { get; set; }

    [JsonPropertyName("vMerge")]
    public string? VMerge { get; set; }
}

internal sealed class DocxBlockSpec
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "paragraph";

    [JsonPropertyName("level")]
    public int? Level { get; set; }

    [JsonPropertyName("text")]
    public string? Text { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("tone")]
    public string? Tone { get; set; }

    [JsonPropertyName("language")]
    public string? Language { get; set; }

    [JsonPropertyName("code")]
    public string? Code { get; set; }

    [JsonPropertyName("align")]
    public string? Align { get; set; }

    [JsonPropertyName("firstLineIndentChars")]
    public double? FirstLineIndentChars { get; set; }

    [JsonPropertyName("runs")]
    public List<DocxRunSpec>? Runs { get; set; }

    [JsonPropertyName("items")]
    public List<string>? Items { get; set; }

    [JsonPropertyName("richItems")]
    public List<DocxListItemSpec>? RichItems { get; set; }

    [JsonPropertyName("keyValues")]
    public List<DocxKeyValueItem>? KeyValues { get; set; }

    [JsonPropertyName("cards")]
    public List<DocxKpiCardItem>? Cards { get; set; }

    [JsonPropertyName("tableStyle")]
    public string? TableStyle { get; set; }

    [JsonPropertyName("columns")]
    public List<DocxTableColumnSpec>? Columns { get; set; }

    [JsonPropertyName("headers")]
    public List<string>? Headers { get; set; }

    [JsonPropertyName("rows")]
    public List<List<string>>? Rows { get; set; }

    [JsonPropertyName("richRows")]
    public List<List<DocxTableCellSpec>>? RichRows { get; set; }

    [JsonPropertyName("path")]
    public string? Path { get; set; }

    [JsonPropertyName("dataBase64")]
    public string? DataBase64 { get; set; }

    [JsonPropertyName("mimeType")]
    public string? MimeType { get; set; }

    [JsonPropertyName("widthPx")]
    public int? WidthPx { get; set; }

    [JsonPropertyName("heightPx")]
    public int? HeightPx { get; set; }

    [JsonPropertyName("maxWidthMm")]
    public double? MaxWidthMm { get; set; }

    [JsonPropertyName("caption")]
    public string? Caption { get; set; }

    [JsonPropertyName("leftParty")]
    public string? LeftParty { get; set; }

    [JsonPropertyName("rightParty")]
    public string? RightParty { get; set; }

    [JsonPropertyName("dateText")]
    public string? DateText { get; set; }
}

internal sealed class ExportDocxOutput
{
    [JsonPropertyName("outputPath")]
    public string OutputPath { get; set; } = "";

    [JsonPropertyName("theme")]
    public string Theme { get; set; } = "";

    [JsonPropertyName("blockCount")]
    public int BlockCount { get; set; }

    [JsonPropertyName("paragraphCount")]
    public int ParagraphCount { get; set; }

    [JsonPropertyName("tableCount")]
    public int TableCount { get; set; }

    [JsonPropertyName("imageCount")]
    public int ImageCount { get; set; }

    [JsonPropertyName("valid")]
    public bool Valid { get; set; }

    [JsonPropertyName("validationErrorCount")]
    public int ValidationErrorCount { get; set; }
}

internal sealed record DocxThemePalette(
    string Name,
    string LatinBodyFont,
    string EastAsiaBodyFont,
    string LatinHeadingFont,
    string EastAsiaHeadingFont,
    string MonoFont,
    string PrimaryColor,
    string AccentColor,
    string BodyTextColor,
    string MutedTextColor,
    string BorderColor,
    string TableHeaderFill,
    string TableHeaderText,
    string TableZebraFill,
    string CodeFill,
    string DefaultTableStyle,
    int BodyHalfPts,
    int LineTwips,
    double DefaultFirstLineChars);

internal static partial class DocxExporter
{
    private const double TwipsPerMm = 56.6929133858;
    private const long EmusPerMm = 36_000L;
    private const long EmusPerPixel = 9_525L;
    internal const int BulletNumId = 1;
    internal const int OrderedNumId = 2;

    public static bool TryParseArgs(string[] args, out string specPath, out string outputPath)
    {
        specPath = "";
        outputPath = "";
        if (args.Length != 5 || args[0] != "export-docx")
        {
            return false;
        }

        string? spec = null;
        string? output = null;
        for (var i = 1; i < args.Length; i += 2)
        {
            var flag = args[i];
            var value = args[i + 1];
            if (string.IsNullOrEmpty(value) || value.StartsWith('-'))
            {
                return false;
            }
            switch (flag)
            {
                case "--spec":
                    if (spec is not null) return false;
                    spec = value;
                    break;
                case "--output":
                    if (output is not null) return false;
                    output = value;
                    break;
                default:
                    return false;
            }
        }

        if (spec is null || output is null)
        {
            return false;
        }
        specPath = spec;
        outputPath = output;
        return true;
    }

    public static ExportDocxOutput Execute(string specPath, string outputPath)
    {
        if (!File.Exists(specPath))
        {
            throw new InvalidOperationException("spec file does not exist");
        }
        var json = File.ReadAllText(specPath);
        var spec = JsonSerializer.Deserialize(json, SpecJsonContext.Default.ExportDocxSpec)
            ?? throw new InvalidOperationException("export-docx spec JSON must not be null");
        var baseDir = Path.GetDirectoryName(Path.GetFullPath(specPath)) ?? Directory.GetCurrentDirectory();
        return ExecuteSpec(spec, outputPath, baseDir);
    }

    public static ExportDocxOutput ExecuteSpec(ExportDocxSpec spec, string outputPath, string? baseDir = null)
    {
        if (!string.Equals(Path.GetExtension(outputPath), ".docx", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("output extension must be .docx");
        }

        var fullOutput = Path.GetFullPath(outputPath);
        var outDir = Path.GetDirectoryName(fullOutput);
        if (!string.IsNullOrEmpty(outDir))
        {
            Directory.CreateDirectory(outDir);
        }

        var theme = ResolveTheme(spec.Theme);
        var isChinese = !string.Equals(spec.Language, "en", StringComparison.OrdinalIgnoreCase);
        var (pageWidthTwips, pageHeightTwips, landscape) = ResolvePageGeometry(spec.PageSize, spec.Orientation);
        var topMargin = MmToTwips(spec.MarginsMm?.Top ?? 24.0);
        var bottomMargin = MmToTwips(spec.MarginsMm?.Bottom ?? 24.0);
        var leftMargin = MmToTwips(spec.MarginsMm?.Left ?? 26.0);
        var rightMargin = MmToTwips(spec.MarginsMm?.Right ?? 26.0);
        var contentWidthTwips = Math.Max(2880, (int)pageWidthTwips - leftMargin - rightMargin);

        var blocks = new List<DocxBlockSpec>();
        if (spec.Blocks is not null)
        {
            blocks.AddRange(spec.Blocks);
        }
        if (!string.IsNullOrWhiteSpace(spec.Markdown))
        {
            blocks.AddRange(ParseMarkdownToBlocks(spec.Markdown));
        }

        var imageCounter = 0;
        var nextDocPrId = 1u;

        if (File.Exists(fullOutput))
        {
            File.Delete(fullOutput);
        }

        using (var doc = WordprocessingDocument.Create(fullOutput, WordprocessingDocumentType.Document))
        {
            doc.PackageProperties.Title = spec.Title ?? spec.Cover?.Title ?? "";
            doc.PackageProperties.Subject = spec.Subject ?? spec.Subtitle ?? "";
            doc.PackageProperties.Creator = spec.Author ?? "Codex Native OpenXML Engine";
            doc.PackageProperties.Created = DateTime.UtcNow;
            doc.PackageProperties.Modified = DateTime.UtcNow;

            var main = doc.AddMainDocumentPart();
            var stylesPart = main.AddNewPart<StyleDefinitionsPart>();
            stylesPart.Styles = BuildStylesheet(theme);
            stylesPart.Styles.Save();

            var settingsPart = main.AddNewPart<DocumentSettingsPart>();
            settingsPart.Settings = new Word.Settings(
                new Word.UpdateFieldsOnOpen { Val = true });
            settingsPart.Settings.Save();

            var numberingPart = main.AddNewPart<NumberingDefinitionsPart>();
            numberingPart.Numbering = BuildNumbering(theme);
            numberingPart.Numbering.Save();

            var body = new Word.Body();
            var defaultIndent = spec.FirstLineIndentChars ?? theme.DefaultFirstLineChars;

            var hasCover = spec.Cover is not null && !string.IsNullOrWhiteSpace(spec.Cover.Title);
            if (hasCover)
            {
                AppendCoverBlock(main, body, spec.Cover!, theme, contentWidthTwips);
            }
            else if (!string.IsNullOrWhiteSpace(spec.Title))
            {
                AppendTitleBanner(main, body, spec.Title!, spec.Subtitle, spec.Author, theme);
            }

            if (spec.Toc == true)
            {
                var tocHeading = !string.IsNullOrWhiteSpace(spec.TocTitle)
                    ? spec.TocTitle!
                    : (isChinese ? "目录" : "Table of Contents");
                AppendTableOfContents(body, tocHeading, isChinese, theme);
            }

            var ctx = new RenderContext(
                main,
                body,
                theme,
                contentWidthTwips,
                defaultIndent,
                baseDir ?? Directory.GetCurrentDirectory(),
                () => ++imageCounter,
                () => nextDocPrId++);

            foreach (var block in blocks)
            {
                RenderBlock(ctx, block);
            }

            // Ensure body has at least one paragraph so WordprocessingML is always non-empty.
            if (!body.Elements<Word.Paragraph>().Any())
            {
                body.AppendChild(new Word.Paragraph());
            }

            var sectPr = new Word.SectionProperties();
            var headerLabel = spec.HeaderText ?? spec.Title ?? spec.Cover?.Title;
            if (!string.IsNullOrWhiteSpace(headerLabel))
            {
                var headerPart = main.AddNewPart<HeaderPart>();
                headerPart.Header = BuildRunningHeader(headerLabel!, theme);
                headerPart.Header.Save();
                sectPr.AppendChild(new Word.HeaderReference
                {
                    Type = Word.HeaderFooterValues.Default,
                    Id = main.GetIdOfPart(headerPart),
                });
            }

            var wantPageNumbers = spec.PageNumbers ?? true;
            if (wantPageNumbers || !string.IsNullOrWhiteSpace(spec.FooterText))
            {
                var footerPart = main.AddNewPart<FooterPart>();
                footerPart.Footer = BuildRunningFooter(
                    spec.FooterText,
                    wantPageNumbers,
                    isChinese,
                    theme,
                    contentWidthTwips);
                footerPart.Footer.Save();
                sectPr.AppendChild(new Word.FooterReference
                {
                    Type = Word.HeaderFooterValues.Default,
                    Id = main.GetIdOfPart(footerPart),
                });
            }

            var pgSz = new Word.PageSize
            {
                Width = pageWidthTwips,
                Height = pageHeightTwips,
            };
            if (landscape)
            {
                pgSz.Orient = Word.PageOrientationValues.Landscape;
            }
            sectPr.AppendChild(pgSz);

            sectPr.AppendChild(new Word.PageMargin
            {
                Top = topMargin,
                Right = (uint)rightMargin,
                Bottom = bottomMargin,
                Left = (uint)leftMargin,
                Header = (uint)MmToTwips(12.5),
                Footer = (uint)MmToTwips(12.5),
                Gutter = 0U,
            });

            if (hasCover)
            {
                sectPr.AppendChild(new Word.TitlePage());
            }

            body.AppendChild(sectPr);
            main.Document = new Word.Document(body);
            main.Document.Save();
        }

        int paragraphCount;
        int tableCount;
        int validationErrors;
        using (var verifyDoc = WordprocessingDocument.Open(fullOutput, false))
        {
            var verifyBody = verifyDoc.MainDocumentPart?.Document?.Body;
            paragraphCount = verifyBody?.Descendants<Word.Paragraph>().Count() ?? 0;
            tableCount = verifyBody?.Descendants<Word.Table>().Count() ?? 0;
            var validator = new OpenXmlValidator(FileFormatVersions.Office2019);
            var errs = validator.Validate(verifyDoc).ToList();
            validationErrors = errs.Count;
            if (validationErrors > 0)
            {
                var first = errs[0];
                throw new InvalidOperationException(
                    $"Generated DOCX failed ECMA-376 validation ({validationErrors} error(s)): {first.Description} at {first.Path?.XPath}");
            }
        }

        return new ExportDocxOutput
        {
            OutputPath = fullOutput,
            Theme = theme.Name,
            BlockCount = blocks.Count,
            ParagraphCount = paragraphCount,
            TableCount = tableCount,
            ImageCount = imageCounter,
            Valid = validationErrors == 0,
            ValidationErrorCount = validationErrors,
        };
    }

    internal static DocxThemePalette ResolveTheme(string? raw)
    {
        var key = (raw ?? "business-blue").Trim().ToLowerInvariant();
        return key switch
        {
            "gov-formal" or "government-red" or "official" => new DocxThemePalette(
                Name: "gov-formal",
                LatinBodyFont: "Times New Roman",
                EastAsiaBodyFont: "FangSong",
                LatinHeadingFont: "Times New Roman",
                EastAsiaHeadingFont: "SimHei",
                MonoFont: "Consolas",
                PrimaryColor: "991B1B",
                AccentColor: "B91C1C",
                BodyTextColor: "111827",
                MutedTextColor: "4B5563",
                BorderColor: "D1D5DB",
                TableHeaderFill: "FEF2F2",
                TableHeaderText: "7F1D1D",
                TableZebraFill: "FAFAFA",
                CodeFill: "F3F4F6",
                DefaultTableStyle: "grid",
                BodyHalfPts: 24,
                LineTwips: 360,
                DefaultFirstLineChars: 2.0),

            "tech-slate" or "engineering" => new DocxThemePalette(
                Name: "tech-slate",
                LatinBodyFont: "Calibri",
                EastAsiaBodyFont: "PingFang SC",
                LatinHeadingFont: "Calibri",
                EastAsiaHeadingFont: "PingFang SC",
                MonoFont: "Consolas",
                PrimaryColor: "0F172A",
                AccentColor: "0284C7",
                BodyTextColor: "1E293B",
                MutedTextColor: "64748B",
                BorderColor: "CBD5E1",
                TableHeaderFill: "0F172A",
                TableHeaderText: "FFFFFF",
                TableZebraFill: "F8FAFC",
                CodeFill: "F1F5F9",
                DefaultTableStyle: "zebra",
                BodyHalfPts: 21,
                LineTwips: 310,
                DefaultFirstLineChars: 0.0),

            "academic-clean" or "academic" or "paper" => new DocxThemePalette(
                Name: "academic-clean",
                LatinBodyFont: "Times New Roman",
                EastAsiaBodyFont: "SimSun",
                LatinHeadingFont: "Times New Roman",
                EastAsiaHeadingFont: "SimHei",
                MonoFont: "Consolas",
                PrimaryColor: "111827",
                AccentColor: "374151",
                BodyTextColor: "111827",
                MutedTextColor: "4B5563",
                BorderColor: "9CA3AF",
                TableHeaderFill: "FFFFFF",
                TableHeaderText: "111827",
                TableZebraFill: "FFFFFF",
                CodeFill: "F9FAFB",
                DefaultTableStyle: "three-line",
                BodyHalfPts: 22,
                LineTwips: 330,
                DefaultFirstLineChars: 0.0),

            _ => new DocxThemePalette(
                Name: "business-blue",
                LatinBodyFont: "Calibri",
                EastAsiaBodyFont: "PingFang SC",
                LatinHeadingFont: "Calibri",
                EastAsiaHeadingFont: "PingFang SC",
                MonoFont: "Consolas",
                PrimaryColor: "1B365D",
                AccentColor: "2563EB",
                BodyTextColor: "1F2937",
                MutedTextColor: "6B7280",
                BorderColor: "D1D5DB",
                TableHeaderFill: "1B365D",
                TableHeaderText: "FFFFFF",
                TableZebraFill: "F8FAFC",
                CodeFill: "F1F5F9",
                DefaultTableStyle: "zebra",
                BodyHalfPts: 21,
                LineTwips: 312,
                DefaultFirstLineChars: 0.0),
        };
    }

    private static (uint Width, uint Height, bool Landscape) ResolvePageGeometry(string? pageSize, string? orientation)
    {
        var (wMm, hMm) = (pageSize ?? "A4").Trim().ToUpperInvariant() switch
        {
            "LETTER" => (215.9, 279.4),
            "LEGAL" => (215.9, 355.6),
            _ => (210.0, 297.0),
        };
        var landscape = string.Equals(orientation?.Trim(), "landscape", StringComparison.OrdinalIgnoreCase);
        var w = (uint)MmToTwips(landscape ? hMm : wMm);
        var h = (uint)MmToTwips(landscape ? wMm : hMm);
        return (w, h, landscape);
    }

    internal static int MmToTwips(double mm)
    {
        return (int)Math.Round(Math.Clamp(mm, 5.0, 120.0) * TwipsPerMm);
    }

    internal static string NormalizeHexColor(string? raw, string fallback)
    {
        if (string.IsNullOrWhiteSpace(raw)) return fallback;
        var clean = raw.Trim().TrimStart('#').ToUpperInvariant();
        return clean.Length == 6 && clean.All(Uri.IsHexDigit) ? clean : fallback;
    }

    internal static Word.RunFonts BuildRunFonts(string latin, string eastAsia)
    {
        return new Word.RunFonts
        {
            Ascii = latin,
            HighAnsi = latin,
            EastAsia = eastAsia,
            ComplexScript = latin,
        };
    }

    private static Word.Styles BuildStylesheet(DocxThemePalette theme)
    {
        var docDefaults = new Word.DocDefaults(
            new Word.RunPropertiesDefault(
                new Word.RunPropertiesBaseStyle(
                    BuildRunFonts(theme.LatinBodyFont, theme.EastAsiaBodyFont),
                    new Word.Color { Val = theme.BodyTextColor },
                    new Word.FontSize { Val = theme.BodyHalfPts.ToString(CultureInfo.InvariantCulture) },
                    new Word.FontSizeComplexScript { Val = theme.BodyHalfPts.ToString(CultureInfo.InvariantCulture) })),
            new Word.ParagraphPropertiesDefault(
                new Word.ParagraphPropertiesBaseStyle(
                    new Word.WidowControl(),
                    new Word.Kinsoku(),
                    new Word.WordWrap(),
                    new Word.SpacingBetweenLines
                    {
                        After = "120",
                        Line = theme.LineTwips.ToString(CultureInfo.InvariantCulture),
                        LineRule = Word.LineSpacingRuleValues.Auto,
                    })));

        var styles = new Word.Styles(docDefaults);

        styles.AppendChild(CreateParagraphStyle(
            id: "Normal",
            name: "Normal",
            basedOn: null,
            next: null,
            isDefault: true,
            uiPriority: 1,
            pPr: new Word.StyleParagraphProperties(
                new Word.WidowControl(),
                new Word.SpacingBetweenLines
                {
                    After = "120",
                    Line = theme.LineTwips.ToString(CultureInfo.InvariantCulture),
                    LineRule = Word.LineSpacingRuleValues.Auto,
                }),
            rPr: new Word.StyleRunProperties(
                BuildRunFonts(theme.LatinBodyFont, theme.EastAsiaBodyFont),
                new Word.Color { Val = theme.BodyTextColor },
                new Word.FontSize { Val = theme.BodyHalfPts.ToString(CultureInfo.InvariantCulture) },
                new Word.FontSizeComplexScript { Val = theme.BodyHalfPts.ToString(CultureInfo.InvariantCulture) })));

        styles.AppendChild(CreateParagraphStyle(
            id: "Title",
            name: "Title",
            basedOn: "Normal",
            next: "Normal",
            isDefault: false,
            uiPriority: 10,
            pPr: new Word.StyleParagraphProperties(
                new Word.KeepNext(),
                new Word.KeepLines(),
                new Word.SpacingBetweenLines { Before = "120", After = "120", Line = "280", LineRule = Word.LineSpacingRuleValues.Auto }),
            rPr: new Word.StyleRunProperties(
                BuildRunFonts(theme.LatinHeadingFont, theme.EastAsiaHeadingFont),
                new Word.Bold(),
                new Word.BoldComplexScript(),
                new Word.Color { Val = theme.PrimaryColor },
                new Word.FontSize { Val = "44" },
                new Word.FontSizeComplexScript { Val = "44" })));

        styles.AppendChild(CreateParagraphStyle(
            id: "Subtitle",
            name: "Subtitle",
            basedOn: "Normal",
            next: "Normal",
            isDefault: false,
            uiPriority: 11,
            pPr: new Word.StyleParagraphProperties(
                new Word.KeepNext(),
                new Word.SpacingBetweenLines { Before = "40", After = "200", Line = "280", LineRule = Word.LineSpacingRuleValues.Auto }),
            rPr: new Word.StyleRunProperties(
                BuildRunFonts(theme.LatinBodyFont, theme.EastAsiaBodyFont),
                new Word.Color { Val = theme.MutedTextColor },
                new Word.FontSize { Val = "24" },
                new Word.FontSizeComplexScript { Val = "24" })));

        (string Id, string Name, int HalfPts, string Before, string After, int Level, string Color, bool BottomRule)[] headings =
        [
            ("Heading1", "heading 1", 32, "320", "140", 0, theme.PrimaryColor, true),
            ("Heading2", "heading 2", 27, "260", "110", 1, theme.PrimaryColor, false),
            ("Heading3", "heading 3", 24, "200", "80", 2, theme.AccentColor, false),
            ("Heading4", "heading 4", 22, "160", "60", 3, theme.BodyTextColor, false),
        ];

        foreach (var h in headings)
        {
            var spPr = new Word.StyleParagraphProperties(
                new Word.KeepNext(),
                new Word.KeepLines(),
                new Word.WidowControl());
            if (h.BottomRule)
            {
                spPr.AppendChild(new Word.ParagraphBorders(
                    new Word.BottomBorder
                    {
                        Val = Word.BorderValues.Single,
                        Color = theme.AccentColor,
                        Size = 8U,
                        Space = 4U,
                    }));
            }
            spPr.AppendChild(new Word.SpacingBetweenLines
            {
                Before = h.Before,
                After = h.After,
                Line = "276",
                LineRule = Word.LineSpacingRuleValues.Auto,
            });
            spPr.AppendChild(new Word.OutlineLevel { Val = h.Level });

            var srPr = new Word.StyleRunProperties(
                BuildRunFonts(theme.LatinHeadingFont, theme.EastAsiaHeadingFont),
                new Word.Bold(),
                new Word.BoldComplexScript(),
                new Word.Color { Val = h.Color },
                new Word.FontSize { Val = h.HalfPts.ToString(CultureInfo.InvariantCulture) },
                new Word.FontSizeComplexScript { Val = h.HalfPts.ToString(CultureInfo.InvariantCulture) });

            styles.AppendChild(CreateParagraphStyle(
                h.Id,
                h.Name,
                basedOn: "Normal",
                next: "Normal",
                isDefault: false,
                uiPriority: 9,
                pPr: spPr,
                rPr: srPr));
        }

        styles.AppendChild(CreateParagraphStyle(
            id: "Caption",
            name: "caption",
            basedOn: "Normal",
            next: "Normal",
            isDefault: false,
            uiPriority: 35,
            pPr: new Word.StyleParagraphProperties(
                new Word.KeepLines(),
                new Word.SpacingBetweenLines { Before = "60", After = "160", Line = "240", LineRule = Word.LineSpacingRuleValues.Auto },
                new Word.Justification { Val = Word.JustificationValues.Center }),
            rPr: new Word.StyleRunProperties(
                BuildRunFonts(theme.LatinBodyFont, theme.EastAsiaBodyFont),
                new Word.Italic(),
                new Word.Color { Val = theme.MutedTextColor },
                new Word.FontSize { Val = "18" },
                new Word.FontSizeComplexScript { Val = "18" })));

        return styles;
    }

    private static Word.Style CreateParagraphStyle(
        string id,
        string name,
        string? basedOn,
        string? next,
        bool isDefault,
        int uiPriority,
        Word.StyleParagraphProperties pPr,
        Word.StyleRunProperties rPr)
    {
        var style = new Word.Style
        {
            Type = Word.StyleValues.Paragraph,
            StyleId = id,
            Default = isDefault ? OnOffValue.FromBoolean(true) : null,
        };
        style.AppendChild(new Word.StyleName { Val = name });
        if (!string.IsNullOrEmpty(basedOn))
        {
            style.AppendChild(new Word.BasedOn { Val = basedOn });
        }
        if (!string.IsNullOrEmpty(next))
        {
            style.AppendChild(new Word.NextParagraphStyle { Val = next });
        }
        style.AppendChild(new Word.UIPriority { Val = uiPriority });
        style.AppendChild(new Word.PrimaryStyle());
        style.AppendChild(pPr);
        style.AppendChild(rPr);
        return style;
    }

    private static Word.Numbering BuildNumbering(DocxThemePalette theme)
    {
        var bulletAbs = new Word.AbstractNum { AbstractNumberId = 1 };
        bulletAbs.AppendChild(new Word.MultiLevelType { Val = Word.MultiLevelValues.HybridMultilevel });
        string[] glyphs = ["•", "◦", "▪"];
        for (var lvl = 0; lvl < 3; lvl++)
        {
            var left = ((lvl + 1) * 420).ToString(CultureInfo.InvariantCulture);
            bulletAbs.AppendChild(new Word.Level(
                new Word.StartNumberingValue { Val = 1 },
                new Word.NumberingFormat { Val = Word.NumberFormatValues.Bullet },
                new Word.LevelText { Val = glyphs[lvl] },
                new Word.LevelJustification { Val = Word.LevelJustificationValues.Left },
                new Word.PreviousParagraphProperties(
                    new Word.Indentation { Left = left, Hanging = "260" }),
                new Word.NumberingSymbolRunProperties(
                    BuildRunFonts(theme.LatinBodyFont, theme.EastAsiaBodyFont),
                    new Word.Color { Val = theme.AccentColor })
            )
            { LevelIndex = lvl });
        }

        var orderedAbs = new Word.AbstractNum { AbstractNumberId = 2 };
        orderedAbs.AppendChild(new Word.MultiLevelType { Val = Word.MultiLevelValues.HybridMultilevel });
        Word.NumberFormatValues[] ordFormats =
        [
            Word.NumberFormatValues.Decimal,
            Word.NumberFormatValues.LowerLetter,
            Word.NumberFormatValues.LowerRoman,
        ];
        string[] ordPatterns = ["%1.", "%2)", "%3."];
        for (var lvl = 0; lvl < 3; lvl++)
        {
            var left = ((lvl + 1) * 440).ToString(CultureInfo.InvariantCulture);
            orderedAbs.AppendChild(new Word.Level(
                new Word.StartNumberingValue { Val = 1 },
                new Word.NumberingFormat { Val = ordFormats[lvl] },
                new Word.LevelText { Val = ordPatterns[lvl] },
                new Word.LevelJustification { Val = Word.LevelJustificationValues.Left },
                new Word.PreviousParagraphProperties(
                    new Word.Indentation { Left = left, Hanging = "300" }),
                new Word.NumberingSymbolRunProperties(
                    BuildRunFonts(theme.LatinHeadingFont, theme.EastAsiaHeadingFont),
                    new Word.Bold(),
                    new Word.Color { Val = theme.PrimaryColor })
            )
            { LevelIndex = lvl });
        }

        // ECMA-376 requires all AbstractNum elements before all NumberingInstance elements.
        return new Word.Numbering(
            bulletAbs,
            orderedAbs,
            new Word.NumberingInstance(new Word.AbstractNumId { Val = 1 }) { NumberID = BulletNumId },
            new Word.NumberingInstance(new Word.AbstractNumId { Val = 2 }) { NumberID = OrderedNumId });
    }

    private static Word.Header BuildRunningHeader(string text, DocxThemePalette theme)
    {
        var pPr = new Word.ParagraphProperties(
            new Word.ParagraphBorders(
                new Word.BottomBorder
                {
                    Val = Word.BorderValues.Single,
                    Color = theme.BorderColor,
                    Size = 4U,
                    Space = 4U,
                }),
            new Word.SpacingBetweenLines { After = "0", Line = "240", LineRule = Word.LineSpacingRuleValues.Auto },
            new Word.Justification { Val = Word.JustificationValues.Right });

        var run = new Word.Run(
            new Word.RunProperties(
                BuildRunFonts(theme.LatinBodyFont, theme.EastAsiaBodyFont),
                new Word.Color { Val = theme.MutedTextColor },
                new Word.FontSize { Val = "18" },
                new Word.FontSizeComplexScript { Val = "18" }),
            CreatePreservedText(text));

        return new Word.Header(new Word.Paragraph(pPr, run));
    }

    private static Word.Footer BuildRunningFooter(
        string? leftText,
        bool includePageNumbers,
        bool isChinese,
        DocxThemePalette theme,
        int contentWidthTwips)
    {
        var pPr = new Word.ParagraphProperties(
            new Word.ParagraphBorders(
                new Word.TopBorder
                {
                    Val = Word.BorderValues.Single,
                    Color = theme.BorderColor,
                    Size = 4U,
                    Space = 4U,
                }),
            new Word.Tabs(
                new Word.TabStop
                {
                    Val = Word.TabStopValues.Right,
                    Position = contentWidthTwips,
                }),
            new Word.SpacingBetweenLines { Before = "40", After = "0", Line = "240", LineRule = Word.LineSpacingRuleValues.Auto });

        Word.RunProperties FooterRPr() => new(
            BuildRunFonts(theme.LatinBodyFont, theme.EastAsiaBodyFont),
            new Word.Color { Val = theme.MutedTextColor },
            new Word.FontSize { Val = "18" },
            new Word.FontSizeComplexScript { Val = "18" });

        var p = new Word.Paragraph(pPr);
        if (!string.IsNullOrWhiteSpace(leftText))
        {
            p.AppendChild(new Word.Run(FooterRPr(), CreatePreservedText(leftText!)));
        }

        if (includePageNumbers)
        {
            p.AppendChild(new Word.Run(FooterRPr(), new Word.TabChar()));
            if (isChinese)
            {
                p.AppendChild(new Word.Run(FooterRPr(), CreatePreservedText("第 ")));
                p.AppendChild(new Word.SimpleField(new Word.Run(FooterRPr(), new Word.Text("1"))) { Instruction = " PAGE " });
                p.AppendChild(new Word.Run(FooterRPr(), CreatePreservedText(" 页 / 共 ")));
                p.AppendChild(new Word.SimpleField(new Word.Run(FooterRPr(), new Word.Text("1"))) { Instruction = " NUMPAGES " });
                p.AppendChild(new Word.Run(FooterRPr(), CreatePreservedText(" 页")));
            }
            else
            {
                p.AppendChild(new Word.Run(FooterRPr(), CreatePreservedText("Page ")));
                p.AppendChild(new Word.SimpleField(new Word.Run(FooterRPr(), new Word.Text("1"))) { Instruction = " PAGE " });
                p.AppendChild(new Word.Run(FooterRPr(), CreatePreservedText(" of ")));
                p.AppendChild(new Word.SimpleField(new Word.Run(FooterRPr(), new Word.Text("1"))) { Instruction = " NUMPAGES " });
            }
        }

        return new Word.Footer(p);
    }

    private static void AppendCoverBlock(
        MainDocumentPart main,
        Word.Body body,
        DocxCoverSpec cover,
        DocxThemePalette theme,
        int contentWidthTwips)
    {
        body.AppendChild(new Word.Paragraph(
            new Word.ParagraphProperties(
                new Word.SpacingBetweenLines { Before = "1440", After = "240" })));

        if (!string.IsNullOrWhiteSpace(cover.Badge))
        {
            var badgeRun = new Word.Run(
                new Word.RunProperties(
                    BuildRunFonts(theme.LatinHeadingFont, theme.EastAsiaHeadingFont),
                    new Word.Bold(),
                    new Word.Color { Val = theme.AccentColor },
                    new Word.Spacing { Val = 40 },
                    new Word.FontSize { Val = "20" },
                    new Word.FontSizeComplexScript { Val = "20" }),
                CreatePreservedText(cover.Badge!.ToUpperInvariant()));
            body.AppendChild(new Word.Paragraph(
                new Word.ParagraphProperties(
                    new Word.SpacingBetweenLines { Before = "120", After = "160" }),
                badgeRun));
        }

        var titleRun = new Word.Run(
            new Word.RunProperties(
                BuildRunFonts(theme.LatinHeadingFont, theme.EastAsiaHeadingFont),
                new Word.Bold(),
                new Word.BoldComplexScript(),
                new Word.Color { Val = theme.PrimaryColor },
                new Word.FontSize { Val = "56" },
                new Word.FontSizeComplexScript { Val = "56" }),
            CreatePreservedText(cover.Title));
        body.AppendChild(new Word.Paragraph(
            new Word.ParagraphProperties(
                new Word.ParagraphBorders(
                    new Word.BottomBorder
                    {
                        Val = Word.BorderValues.Single,
                        Color = theme.AccentColor,
                        Size = 18U,
                        Space = 10U,
                    }),
                new Word.SpacingBetweenLines { Before = "80", After = "280", Line = "320", LineRule = Word.LineSpacingRuleValues.Auto }),
            titleRun));

        if (!string.IsNullOrWhiteSpace(cover.Subtitle))
        {
            var subP = new Word.Paragraph(
                new Word.ParagraphProperties(
                    new Word.SpacingBetweenLines { Before = "120", After = "640", Line = "300", LineRule = Word.LineSpacingRuleValues.Auto }));
            AppendInlineFormattedRuns(main, subP, cover.Subtitle!, theme, halfPts: 26, defaultColor: theme.MutedTextColor);
            body.AppendChild(subP);
        }

        if (cover.Metadata is { Count: > 0 })
        {
            body.AppendChild(new Word.Paragraph(
                new Word.ParagraphProperties(
                    new Word.SpacingBetweenLines { Before = "960", After = "120" })));
            AppendKeyValueTable(main, body, cover.Metadata, theme, contentWidthTwips);
        }

        if (cover.PageBreakAfter ?? true)
        {
            body.AppendChild(new Word.Paragraph(new Word.Run(new Word.Break { Type = Word.BreakValues.Page })));
        }
    }

    private static void AppendTitleBanner(
        MainDocumentPart main,
        Word.Body body,
        string title,
        string? subtitle,
        string? author,
        DocxThemePalette theme)
    {
        var titleP = new Word.Paragraph(
            new Word.ParagraphProperties(
                new Word.ParagraphStyleId { Val = "Title" },
                new Word.KeepNext()));
        AppendInlineFormattedRuns(main, titleP, title, theme, halfPts: 44, forceBold: true, defaultColor: theme.PrimaryColor);
        body.AppendChild(titleP);

        var subLine = subtitle;
        if (!string.IsNullOrWhiteSpace(author))
        {
            subLine = string.IsNullOrWhiteSpace(subLine) ? author : $"{subLine}  ·  {author}";
        }
        if (!string.IsNullOrWhiteSpace(subLine))
        {
            var subP = new Word.Paragraph(
                new Word.ParagraphProperties(
                    new Word.ParagraphStyleId { Val = "Subtitle" }));
            AppendInlineFormattedRuns(main, subP, subLine!, theme, halfPts: 22, defaultColor: theme.MutedTextColor);
            body.AppendChild(subP);
        }

        body.AppendChild(new Word.Paragraph(
            new Word.ParagraphProperties(
                new Word.ParagraphBorders(
                    new Word.BottomBorder
                    {
                        Val = Word.BorderValues.Single,
                        Color = theme.AccentColor,
                        Size = 12U,
                        Space = 4U,
                    }),
                new Word.SpacingBetweenLines { Before = "0", After = "240" })));
    }

    private static void AppendTableOfContents(
        Word.Body body,
        string headingText,
        bool isChinese,
        DocxThemePalette theme)
    {
        var headingRun = new Word.Run(
            new Word.RunProperties(
                BuildRunFonts(theme.LatinHeadingFont, theme.EastAsiaHeadingFont),
                new Word.Bold(),
                new Word.Color { Val = theme.PrimaryColor },
                new Word.FontSize { Val = "28" },
                new Word.FontSizeComplexScript { Val = "28" }),
            CreatePreservedText(headingText));
        body.AppendChild(new Word.Paragraph(
            new Word.ParagraphProperties(
                new Word.KeepNext(),
                new Word.SpacingBetweenLines { Before = "120", After = "160" }),
            headingRun));

        var hint = isChinese
            ? "（在 Word / WPS 中打开时自动刷新目录，或右键选择“更新域”）"
            : "(Table of Contents updates automatically on open in Word, or right-click -> Update Field)";
        var tocParagraph = new Word.Paragraph(
            new Word.ParagraphProperties(
                new Word.SpacingBetweenLines { Before = "60", After = "280" }),
            new Word.Run(new Word.FieldChar { FieldCharType = Word.FieldCharValues.Begin }),
            new Word.Run(new Word.FieldCode(" TOC \\o \"1-3\" \\h \\z \\u ")
            {
                Space = SpaceProcessingModeValues.Preserve,
            }),
            new Word.Run(new Word.FieldChar { FieldCharType = Word.FieldCharValues.Separate }),
            new Word.Run(
                new Word.RunProperties(
                    BuildRunFonts(theme.LatinBodyFont, theme.EastAsiaBodyFont),
                    new Word.Italic(),
                    new Word.Color { Val = theme.MutedTextColor },
                    new Word.FontSize { Val = "19" },
                    new Word.FontSizeComplexScript { Val = "19" }),
                CreatePreservedText(hint)),
            new Word.Run(new Word.FieldChar { FieldCharType = Word.FieldCharValues.End }));

        body.AppendChild(tocParagraph);
    }

    internal static Word.Text CreatePreservedText(string value)
    {
        var clean = SanitizeXmlChars(value);
        var text = new Word.Text(clean);
        if (clean.Length > 0 && (char.IsWhiteSpace(clean[0]) || char.IsWhiteSpace(clean[^1]) || clean.Contains("  ", StringComparison.Ordinal)))
        {
            text.Space = SpaceProcessingModeValues.Preserve;
        }
        return text;
    }

    internal static string SanitizeXmlChars(string? input)
    {
        if (string.IsNullOrEmpty(input)) return "";
        var needsClean = false;
        foreach (var ch in input)
        {
            if (ch < 0x20 && ch is not ('\t' or '\n' or '\r'))
            {
                needsClean = true;
                break;
            }
        }
        if (!needsClean) return input;
        var chars = input.Where(ch => ch >= 0x20 || ch is '\t' or '\n' or '\r').ToArray();
        return new string(chars);
    }
}

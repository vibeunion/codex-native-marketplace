using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Cnx.OpenXml;

internal static class McpServer
{
    private const int MaxMcpFrameBytes = 32 * 1024 * 1024;

    public static async Task<int> RunAsync()
    {
        await using var stdin = Console.OpenStandardInput();
        await using var stdout = Console.OpenStandardOutput();
        return await RunLoopAsync(stdin, stdout);
    }

    internal static async Task<int> RunLoopAsync(Stream input, Stream output)
    {
        var lineBuffer = new List<byte>(4096);
        var single = new byte[1];

        while (true)
        {
            lineBuffer.Clear();
            var eof = false;
            while (true)
            {
                var read = await input.ReadAsync(single.AsMemory(0, 1));
                if (read == 0)
                {
                    eof = lineBuffer.Count == 0;
                    break;
                }
                if (single[0] == (byte)'\n')
                {
                    break;
                }
                if (lineBuffer.Count >= MaxMcpFrameBytes)
                {
                    throw new InvalidOperationException("MCP input line exceeded 32 MiB limit");
                }
                lineBuffer.Add(single[0]);
            }

            if (eof)
            {
                return 0;
            }

            var firstLine = Encoding.UTF8.GetString(lineBuffer.ToArray()).TrimEnd('\r');
            if (string.IsNullOrWhiteSpace(firstLine))
            {
                continue;
            }

            var useContentLengthFraming = false;
            byte[] payloadBytes;

            if (firstLine.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
            {
                useContentLengthFraming = true;
                var lenText = firstLine["Content-Length:".Length..].Trim();
                if (!int.TryParse(lenText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var contentLen)
                    || contentLen < 0 || contentLen > MaxMcpFrameBytes)
                {
                    continue;
                }

                // Drain remaining HTTP-style headers until blank line.
                while (true)
                {
                    lineBuffer.Clear();
                    while (true)
                    {
                        var r = await input.ReadAsync(single.AsMemory(0, 1));
                        if (r == 0 || single[0] == (byte)'\n') break;
                        lineBuffer.Add(single[0]);
                    }
                    var hdr = Encoding.UTF8.GetString(lineBuffer.ToArray()).TrimEnd('\r');
                    if (hdr.Length == 0) break;
                }

                payloadBytes = new byte[contentLen];
                var offset = 0;
                while (offset < contentLen)
                {
                    var n = await input.ReadAsync(payloadBytes.AsMemory(offset, contentLen - offset));
                    if (n == 0) return 0;
                    offset += n;
                }
            }
            else
            {
                payloadBytes = Encoding.UTF8.GetBytes(firstLine);
            }

            var responseBytes = await HandleJsonRpcMessageAsync(payloadBytes);
            if (responseBytes is null)
            {
                continue;
            }

            if (useContentLengthFraming)
            {
                var header = Encoding.ASCII.GetBytes($"Content-Length: {responseBytes.Length}\r\n\r\n");
                await output.WriteAsync(header);
                await output.WriteAsync(responseBytes);
            }
            else
            {
                await output.WriteAsync(responseBytes);
                await output.WriteAsync("\n"u8.ToArray());
            }
            await output.FlushAsync();
        }
    }

    internal static async Task<byte[]?> HandleJsonRpcMessageAsync(byte[] payloadBytes)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(payloadBytes);
        }
        catch (JsonException)
        {
            return null;
        }

        using (doc)
        {
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var hasId = root.TryGetProperty("id", out var idElement)
                && idElement.ValueKind is not JsonValueKind.Undefined;
            var method = root.TryGetProperty("method", out var mEl) && mEl.ValueKind == JsonValueKind.String
                ? mEl.GetString() ?? ""
                : "";

            // Notifications carry no id and expect no reply.
            if (!hasId)
            {
                return null;
            }

            var idClone = idElement.Clone();
            var hasParams = root.TryGetProperty("params", out var paramsEl) && paramsEl.ValueKind == JsonValueKind.Object;

            try
            {
                return method switch
                {
                    "initialize" => BuildResultEnvelope(idClone, writer =>
                    {
                        var requestedProto = hasParams
                            && paramsEl.TryGetProperty("protocolVersion", out var pv)
                            && pv.ValueKind == JsonValueKind.String
                            ? pv.GetString()
                            : null;
                        var negotiated = requestedProto is "2025-03-26" or "2024-11-05"
                            ? requestedProto
                            : "2024-11-05";

                        writer.WriteStartObject();
                        writer.WriteString("protocolVersion", negotiated);
                        writer.WritePropertyName("capabilities");
                        writer.WriteStartObject();
                        writer.WritePropertyName("tools");
                        writer.WriteStartObject();
                        writer.WriteBoolean("listChanged", false);
                        writer.WriteEndObject();
                        writer.WriteEndObject();
                        writer.WritePropertyName("serverInfo");
                        writer.WriteStartObject();
                        writer.WriteString("name", "cnx-openxml");
                        writer.WriteString("version", Program.VersionString);
                        writer.WriteEndObject();
                        writer.WriteEndObject();
                    }),

                    "ping" => BuildResultEnvelope(idClone, writer =>
                    {
                        writer.WriteStartObject();
                        writer.WriteEndObject();
                    }),

                    "resources/list" => BuildResultEnvelope(idClone, writer =>
                    {
                        writer.WriteStartObject();
                        writer.WritePropertyName("resources");
                        writer.WriteStartArray();
                        writer.WriteEndArray();
                        writer.WriteEndObject();
                    }),

                    "prompts/list" => BuildResultEnvelope(idClone, writer =>
                    {
                        writer.WriteStartObject();
                        writer.WritePropertyName("prompts");
                        writer.WriteStartArray();
                        writer.WriteEndArray();
                        writer.WriteEndObject();
                    }),

                    "tools/list" => BuildResultEnvelope(idClone, WriteToolsListResult),

                    "tools/call" => await HandleToolsCallAsync(idClone, hasParams ? paramsEl : default),

                    _ => BuildErrorEnvelope(idClone, -32601, $"Method not found: {method}"),
                };
            }
            catch (Exception ex)
            {
                return BuildErrorEnvelope(idClone, -32603, ex.Message);
            }
        }
    }

    private static async Task<byte[]> HandleToolsCallAsync(JsonElement id, JsonElement paramsEl)
    {
        if (paramsEl.ValueKind != JsonValueKind.Object
            || !paramsEl.TryGetProperty("name", out var nameEl)
            || nameEl.ValueKind != JsonValueKind.String)
        {
            return BuildErrorEnvelope(id, -32602, "Missing tool 'name' in tools/call");
        }

        var toolName = nameEl.GetString() ?? "";
        var argsEl = paramsEl.TryGetProperty("arguments", out var a) && a.ValueKind == JsonValueKind.Object
            ? a
            : default;

        try
        {
            var resultJson = toolName switch
            {
                "docx_create" => InvokeDocxCreate(argsEl),
                "docx_fill_template" => InvokeFillTemplate(argsEl),
                "docx_inspect" => InvokeInspect(argsEl),
                "docx_validate" => InvokeValidate(argsEl),
                "docx_sanitize" => InvokeSanitize(argsEl),
                "xlsx_create" => await InvokeXlsxCreateAsync(argsEl),
                _ => throw new InvalidOperationException($"Unknown tool: {toolName}"),
            };

            return BuildToolCallEnvelope(id, resultJson, isError: false);
        }
        catch (Exception ex)
        {
            return BuildToolCallEnvelope(id, $"[{toolName} error] {ex.Message}", isError: true);
        }
    }

    private static string RequireStringArg(JsonElement args, string snakeName, string camelName)
    {
        if (args.ValueKind == JsonValueKind.Object)
        {
            if (args.TryGetProperty(snakeName, out var v1) && v1.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v1.GetString()))
            {
                return v1.GetString()!;
            }
            if (args.TryGetProperty(camelName, out var v2) && v2.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v2.GetString()))
            {
                return v2.GetString()!;
            }
        }
        throw new InvalidOperationException($"Missing required string parameter '{snakeName}'");
    }

    private static string InvokeDocxCreate(JsonElement args)
    {
        var outputPath = RequireStringArg(args, "output_path", "outputPath");
        var specRaw = args.TryGetProperty("spec", out var specObj) && specObj.ValueKind == JsonValueKind.Object
            ? specObj.GetRawText()
            : args.GetRawText();
        var spec = JsonSerializer.Deserialize(specRaw, SpecJsonContext.Default.ExportDocxSpec)
            ?? throw new InvalidOperationException("Invalid docx_create specification");
        var baseDir = Path.GetDirectoryName(Path.GetFullPath(outputPath)) ?? Directory.GetCurrentDirectory();
        var res = DocxExporter.ExecuteSpec(spec, outputPath, baseDir);
        return JsonSerializer.Serialize(res, SpecJsonContext.Default.ExportDocxOutput);
    }

    private static string InvokeFillTemplate(JsonElement args)
    {
        var inputPath = RequireStringArg(args, "input_path", "inputPath");
        var outputPath = RequireStringArg(args, "output_path", "outputPath");
        var specRaw = args.TryGetProperty("spec", out var specObj) && specObj.ValueKind == JsonValueKind.Object
            ? specObj.GetRawText()
            : args.GetRawText();
        var spec = JsonSerializer.Deserialize(specRaw, SpecJsonContext.Default.FillSpec)
            ?? throw new InvalidOperationException("Invalid docx_fill_template specification");
        var res = Program.ExecuteFillWithSpec(inputPath, spec, outputPath);
        return JsonSerializer.Serialize(res, SpecJsonContext.Default.FillOutput);
    }

    private static string InvokeInspect(JsonElement args)
    {
        var inputPath = RequireStringArg(args, "input_path", "inputPath");
        int? maxChars = null;
        if (args.TryGetProperty("max_chars", out var mc1) && mc1.ValueKind == JsonValueKind.Number && mc1.TryGetInt32(out var n1))
        {
            maxChars = n1;
        }
        else if (args.TryGetProperty("maxChars", out var mc2) && mc2.ValueKind == JsonValueKind.Number && mc2.TryGetInt32(out var n2))
        {
            maxChars = n2;
        }
        var res = Extractor.Execute(inputPath, maxChars);
        return JsonSerializer.Serialize(res, SpecJsonContext.Default.ExtractOutput);
    }

    private static string InvokeValidate(JsonElement args)
    {
        var inputPath = RequireStringArg(args, "input_path", "inputPath");
        var res = Program.RunValidateReport(inputPath, out _);
        return JsonSerializer.Serialize(res, SpecJsonContext.Default.ValidateOutput);
    }

    private static string InvokeSanitize(JsonElement args)
    {
        var inputPath = RequireStringArg(args, "input_path", "inputPath");
        var outputPath = RequireStringArg(args, "output_path", "outputPath");
        var specRaw = args.TryGetProperty("spec", out var specObj) && specObj.ValueKind == JsonValueKind.Object
            ? specObj.GetRawText()
            : args.GetRawText();
        var spec = JsonSerializer.Deserialize(specRaw, SpecJsonContext.Default.SanitizeSpec);
        var res = Sanitizer.ExecuteWithSpec(inputPath, outputPath, spec);
        return JsonSerializer.Serialize(res, SpecJsonContext.Default.SanitizeOutput);
    }

    private static async Task<string> InvokeXlsxCreateAsync(JsonElement args)
    {
        var outputPath = RequireStringArg(args, "output_path", "outputPath");
        var specRaw = args.TryGetProperty("spec", out var specObj) && specObj.ValueKind == JsonValueKind.Object
            ? specObj.GetRawText()
            : args.GetRawText();
        var spec = JsonSerializer.Deserialize(specRaw, SpecJsonContext.Default.ExportXlsxSpec)
            ?? throw new InvalidOperationException("Invalid xlsx_create specification");
        var res = await XlsxExporter.ExecuteSpecAsync(spec, outputPath);
        return JsonSerializer.Serialize(res, SpecJsonContext.Default.ExportXlsxOutput);
    }

    private static byte[] BuildToolCallEnvelope(JsonElement id, string text, bool isError)
    {
        return BuildResultEnvelope(id, writer =>
        {
            writer.WriteStartObject();
            writer.WriteBoolean("isError", isError);
            writer.WritePropertyName("content");
            writer.WriteStartArray();
            writer.WriteStartObject();
            writer.WriteString("type", "text");
            writer.WriteString("text", text);
            writer.WriteEndObject();
            writer.WriteEndArray();
            writer.WriteEndObject();
        });
    }

    private static byte[] BuildResultEnvelope(JsonElement id, Action<Utf8JsonWriter> writeResult)
    {
        var buffer = new ArrayBufferWriter<byte>(2048);
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("jsonrpc", "2.0");
            writer.WritePropertyName("id");
            id.WriteTo(writer);
            writer.WritePropertyName("result");
            writeResult(writer);
            writer.WriteEndObject();
        }
        return buffer.WrittenSpan.ToArray();
    }

    private static byte[] BuildErrorEnvelope(JsonElement id, int code, string message)
    {
        var buffer = new ArrayBufferWriter<byte>(512);
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("jsonrpc", "2.0");
            writer.WritePropertyName("id");
            id.WriteTo(writer);
            writer.WritePropertyName("error");
            writer.WriteStartObject();
            writer.WriteNumber("code", code);
            writer.WriteString("message", message);
            writer.WriteEndObject();
            writer.WriteEndObject();
        }
        return buffer.WrittenSpan.ToArray();
    }

    private static void WriteToolsListResult(Utf8JsonWriter writer)
    {
        using var schemaDoc = JsonDocument.Parse(ToolsCatalogJson);
        schemaDoc.RootElement.WriteTo(writer);
    }

    private const string ToolsCatalogJson = """
    {
      "tools": [
        {
          "name": "docx_create",
          "description": "Generate a publication-grade Microsoft Word (.docx) document using the native .NET OpenXML engine with professional CJK/Latin typography themes ('business-blue', 'gov-formal', 'tech-slate', 'academic-clean'), cover page, native Word Table of Contents (TOC), running headers & footers with live PAGE/NUMPAGES fields, multi-level lists, zebra/grid/three-line tables (with repeat headers & merged cells), callout boxes, KPI summary cards, code blocks, embedded PNG/JPEG images, and built-in ECMA-376 OpenXmlValidator verification.",
          "inputSchema": {
            "type": "object",
            "required": ["output_path"],
            "properties": {
              "output_path": { "type": "string", "description": "Destination .docx file path" },
              "theme": { "type": "string", "enum": ["business-blue", "gov-formal", "tech-slate", "academic-clean"], "description": "Typography and color palette preset" },
              "title": { "type": "string", "description": "Document title (rendered as banner when cover is omitted)" },
              "subtitle": { "type": "string", "description": "Optional subtitle" },
              "author": { "type": "string", "description": "Document author metadata" },
              "language": { "type": "string", "enum": ["zh", "en"], "description": "Localized labels for TOC and page numbering (default 'zh')" },
              "pageSize": { "type": "string", "enum": ["A4", "Letter", "Legal"] },
              "orientation": { "type": "string", "enum": ["portrait", "landscape"] },
              "firstLineIndentChars": { "type": "number", "description": "Paragraph first-line indentation in characters (e.g. 2 for Chinese formal documents)" },
              "toc": { "type": "boolean", "description": "Insert a native auto-updating Word Table of Contents (TOC)" },
              "headerText": { "type": "string", "description": "Running page header text" },
              "footerText": { "type": "string", "description": "Left running footer text alongside automatic page numbers" },
              "pageNumbers": { "type": "boolean", "description": "Include live Word PAGE/NUMPAGES footer fields (default true)" },
              "cover": {
                "type": "object",
                "properties": {
                  "badge": { "type": "string" },
                  "title": { "type": "string" },
                  "subtitle": { "type": "string" },
                  "pageBreakAfter": { "type": "boolean" },
                  "metadata": {
                    "type": "array",
                    "items": {
                      "type": "object",
                      "required": ["key", "value"],
                      "properties": { "key": { "type": "string" }, "value": { "type": "string" } }
                    }
                  }
                }
              },
              "markdown": { "type": "string", "description": "Optional Markdown content automatically compiled into native OpenXML headings, lists, tables, callouts, code blocks, and inline hyperlinks" },
              "blocks": {
                "type": "array",
                "description": "Structured document blocks ('heading', 'paragraph', 'bullet_list', 'ordered_list', 'table', 'callout', 'code_block', 'kpi_cards', 'key_value', 'image', 'signature', 'divider', 'page_break', 'markdown')",
                "items": {
                  "type": "object",
                  "required": ["type"],
                  "properties": {
                    "type": { "type": "string" },
                    "level": { "type": "integer", "minimum": 1, "maximum": 4 },
                    "text": { "type": "string" },
                    "title": { "type": "string" },
                    "tone": { "type": "string", "enum": ["info", "tip", "warning", "danger"] },
                    "language": { "type": "string" },
                    "code": { "type": "string" },
                    "align": { "type": "string", "enum": ["left", "center", "right", "justify"] },
                    "tableStyle": { "type": "string", "enum": ["zebra", "grid", "three-line"] },
                    "headers": { "type": "array", "items": { "type": "string" } },
                    "columns": {
                      "type": "array",
                      "items": {
                        "type": "object",
                        "properties": {
                          "header": { "type": "string" },
                          "widthPct": { "type": "number" },
                          "align": { "type": "string" }
                        }
                      }
                    },
                    "rows": { "type": "array", "items": { "type": "array", "items": { "type": "string" } } },
                    "richRows": {
                      "type": "array",
                      "items": {
                        "type": "array",
                        "items": {
                          "type": "object",
                          "properties": {
                            "text": { "type": "string" },
                            "bold": { "type": "boolean" },
                            "color": { "type": "string" },
                            "fill": { "type": "string" },
                            "align": { "type": "string" },
                            "colSpan": { "type": "integer" },
                            "vMerge": { "type": "string", "enum": ["restart", "continue"] }
                          }
                        }
                      }
                    },
                    "items": { "type": "array", "items": { "type": "string" } },
                    "cards": {
                      "type": "array",
                      "items": {
                        "type": "object",
                        "properties": {
                          "label": { "type": "string" },
                          "value": { "type": "string" },
                          "delta": { "type": "string" }
                        }
                      }
                    },
                    "keyValues": {
                      "type": "array",
                      "items": {
                        "type": "object",
                        "properties": { "key": { "type": "string" }, "value": { "type": "string" } }
                      }
                    },
                    "path": { "type": "string", "description": "Local PNG/JPEG image path for 'image' block" },
                    "dataBase64": { "type": "string", "description": "Base64 PNG/JPEG image data for 'image' block" },
                    "maxWidthMm": { "type": "number" },
                    "caption": { "type": "string" },
                    "leftParty": { "type": "string" },
                    "rightParty": { "type": "string" },
                    "dateText": { "type": "string" }
                  }
                }
              }
            }
          }
        },
        {
          "name": "docx_fill_template",
          "description": "Populate an existing Word (.docx), Excel (.xlsx), or PowerPoint (.pptx) template while preserving 100% of original styles, headers/footers, cross-run split placeholders, dynamic anchor table rows, cell updates, and embedded images.",
          "inputSchema": {
            "type": "object",
            "required": ["input_path", "output_path"],
            "properties": {
              "input_path": { "type": "string", "description": "Source template path (.docx, .xlsx, or .pptx)" },
              "output_path": { "type": "string", "description": "Destination filled file path" },
              "textReplacements": { "type": "object", "additionalProperties": { "type": "string" }, "description": "Map of placeholder strings (e.g. '{{client_name}}') to replacement text" },
              "tables": {
                "type": "array",
                "items": {
                  "type": "object",
                  "required": ["anchor", "rows"],
                  "properties": {
                    "anchor": { "type": "string" },
                    "rows": { "type": "array", "items": { "type": "object", "additionalProperties": { "type": "string" } } }
                  }
                }
              },
              "docxCells": {
                "type": "array",
                "items": {
                  "type": "object",
                  "required": ["rowIndex", "cellIndex", "value"],
                  "properties": {
                    "tableIndex": { "type": "integer" },
                    "rowIndex": { "type": "integer" },
                    "cellIndex": { "type": "integer" },
                    "value": { "type": "string" },
                    "mode": { "type": "string", "enum": ["replace", "append"] }
                  }
                }
              }
            }
          }
        },
        {
          "name": "docx_inspect",
          "description": "Extract structured paragraphs, tables, headers/footers, sheets, slides, macro indicators, and external relationship links from .docx/.docm/.xlsx/.xlsm/.pptx/.pptm files.",
          "inputSchema": {
            "type": "object",
            "required": ["input_path"],
            "properties": {
              "input_path": { "type": "string" },
              "max_chars": { "type": "integer", "minimum": 1, "maximum": 20000000 }
            }
          }
        },
        {
          "name": "docx_validate",
          "description": "Validate a .docx, .xlsx, or .pptx package against the official Microsoft ECMA-376 OpenXmlValidator (Office 2019+ schema) and report exact XML parts and XPath errors.",
          "inputSchema": {
            "type": "object",
            "required": ["input_path"],
            "properties": {
              "input_path": { "type": "string" }
            }
          }
        },
        {
          "name": "docx_sanitize",
          "description": "Sanitize a .docx/.docm/.xlsx/.xlsm/.pptx/.pptm file before external delivery: accept tracked revisions, strip comments, scrub author/company metadata, and remove VBA macros or external template links.",
          "inputSchema": {
            "type": "object",
            "required": ["input_path", "output_path"],
            "properties": {
              "input_path": { "type": "string" },
              "output_path": { "type": "string" },
              "removeComments": { "type": "boolean" },
              "acceptRevisions": { "type": "boolean" },
              "scrubMetadata": { "type": "boolean" },
              "removeMacros": { "type": "boolean" },
              "removeExternalLinks": { "type": "boolean" }
            }
          }
        },
        {
          "name": "xlsx_create",
          "description": "Stream-generate a multi-sheet .xlsx workbook with bold frozen header rows, custom column widths, and typed string/number/boolean cells.",
          "inputSchema": {
            "type": "object",
            "required": ["output_path", "sheets"],
            "properties": {
              "output_path": { "type": "string" },
              "sheets": {
                "type": "array",
                "items": {
                  "type": "object",
                  "required": ["name", "rows"],
                  "properties": {
                    "name": { "type": "string" },
                    "freezeHeader": { "type": "boolean" },
                    "columns": {
                      "type": "array",
                      "items": {
                        "type": "object",
                        "properties": { "header": { "type": "string" }, "width": { "type": "number" } }
                      }
                    },
                    "rows": {
                      "type": "array",
                      "items": {
                        "type": "array",
                        "items": {
                          "type": "object",
                          "properties": {
                            "value": { "type": "string" },
                            "type": { "type": "string", "enum": ["string", "number", "boolean", "null"] }
                          }
                        }
                      }
                    }
                  }
                }
              }
            }
          }
        }
      ]
    }
    """;
}

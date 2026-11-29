using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Text;
using System.Xml.Linq;
using Vispl_Kapson.BM.ITF;

namespace Vispl_Kapson.BM.Excel;

/// <summary>
/// Zero-dependency OpenXML (.xlsx) + UTF-8 BOM (.csv) export &amp; import engine.
/// Produces native Excel workbooks with company header block, styled navy table header,
/// frozen panes, column widths, numeric cells, and optional SUM totals row.
/// </summary>
public sealed class ExcelWorkbookService : IExcelWorkbookService
{
    public byte[] BuildXlsx(ExcelSheetRequest sheet)
    {
        var safeSheetName = SanitiseSheetName(sheet.SheetName);
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteEntry(zip, "[Content_Types].xml", ContentTypesXml);
            WriteEntry(zip, "_rels/.rels", RootRelsXml);
            WriteEntry(zip, "xl/workbook.xml", BuildWorkbookXml(safeSheetName));
            WriteEntry(zip, "xl/_rels/workbook.xml.rels", WorkbookRelsXml);
            WriteEntry(zip, "xl/styles.xml", StylesXml);
            WriteEntry(zip, "xl/worksheets/sheet1.xml", BuildWorksheetXml(sheet));
        }
        return ms.ToArray();
    }

    public byte[] BuildCsv(ExcelSheetRequest sheet)
    {
        var sb = new StringBuilder();
        sb.AppendLine(CsvEscape($"Kapsons Retail Pvt. Ltd. — {sheet.ReportTitle} — Generated {DateTime.UtcNow.AddHours(5.5):dd-MMM-yyyy HH:mm} IST by {sheet.GeneratedBy}"));
        sb.AppendLine(string.Join(",", sheet.Columns.Select(c => CsvEscape(c.Header))));

        foreach (var row in sheet.Rows)
        {
            sb.AppendLine(string.Join(",", row.Select(v => CsvEscape(FormatCsvCell(v)))));
        }

        var preamble = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(sb.ToString());
        var result = new byte[preamble.Length + body.Length];
        Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
        Buffer.BlockCopy(body, 0, result, preamble.Length, body.Length);
        return result;
    }

    public IReadOnlyList<Dictionary<string, string>> ParseTabularFile(Stream stream, string fileName)
    {
        if (fileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            return ParseXlsx(stream);
        }

        return ParseCsv(stream);
    }

    private static IReadOnlyList<Dictionary<string, string>> ParseCsv(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var lines = new List<string>();
        while (!reader.EndOfStream)
        {
            var line = reader.ReadLine();
            if (!string.IsNullOrWhiteSpace(line)) lines.Add(line);
        }

        if (lines.Count < 2) return [];

        // Skip report banner row if first row has only 1 cell
        var headerIdx = 0;
        var firstCells = SplitCsvLine(lines[0]);
        if (firstCells.Count == 1 && lines.Count >= 3) headerIdx = 1;

        var headers = SplitCsvLine(lines[headerIdx]).Select(h => h.Trim()).ToList();
        var rows = new List<Dictionary<string, string>>();
        for (var i = headerIdx + 1; i < lines.Count; i++)
        {
            var values = SplitCsvLine(lines[i]);
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var c = 0; c < headers.Count; c++)
            {
                if (string.IsNullOrWhiteSpace(headers[c])) continue;
                dict[headers[c]] = c < values.Count ? values[c].Trim() : string.Empty;
            }
            if (dict.Values.Any(v => !string.IsNullOrWhiteSpace(v)))
                rows.Add(dict);
        }
        return rows;
    }

    private static IReadOnlyList<Dictionary<string, string>> ParseXlsx(Stream stream)
    {
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
        var sharedStrings = new List<string>();
        var ssEntry = zip.GetEntry("xl/sharedStrings.xml");
        if (ssEntry is not null)
        {
            using var s = ssEntry.Open();
            var doc = XDocument.Load(s);
            XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            foreach (var si in doc.Descendants(ns + "si"))
            {
                sharedStrings.Add(string.Concat(si.Descendants(ns + "t").Select(t => t.Value)));
            }
        }

        var sheetEntry = zip.GetEntry("xl/worksheets/sheet1.xml")
            ?? zip.Entries.FirstOrDefault(e => e.FullName.StartsWith("xl/worksheets/sheet", StringComparison.OrdinalIgnoreCase) && e.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase));
        if (sheetEntry is null) return [];

        using var sheetStream = sheetEntry.Open();
        var sheetDoc = XDocument.Load(sheetStream);
        XNamespace sNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

        var rawRows = new List<List<string>>();
        foreach (var rowEl in sheetDoc.Descendants(sNs + "row"))
        {
            var cells = new List<string>();
            foreach (var cellEl in rowEl.Elements(sNs + "c"))
            {
                var cellRef = cellEl.Attribute("r")?.Value ?? string.Empty;
                var colIdx = ColumnIndexFromCellRef(cellRef);
                while (colIdx >= 0 && cells.Count < colIdx) cells.Add(string.Empty);

                var type = cellEl.Attribute("t")?.Value;
                string val;
                if (type == "s")
                {
                    var idxStr = cellEl.Element(sNs + "v")?.Value;
                    val = int.TryParse(idxStr, out var idx) && idx >= 0 && idx < sharedStrings.Count ? sharedStrings[idx] : string.Empty;
                }
                else if (type == "inlineStr")
                {
                    val = string.Concat(cellEl.Descendants(sNs + "t").Select(t => t.Value));
                }
                else
                {
                    val = cellEl.Element(sNs + "v")?.Value ?? string.Empty;
                }
                cells.Add(val.Trim());
            }
            if (cells.Any(c => !string.IsNullOrWhiteSpace(c)))
                rawRows.Add(cells);
        }

        if (rawRows.Count < 2) return [];
        var headerIdx = rawRows[0].Count(c => !string.IsNullOrWhiteSpace(c)) == 1 && rawRows.Count >= 3 ? 1 : 0;
        var headers = rawRows[headerIdx];
        var result = new List<Dictionary<string, string>>();
        for (var i = headerIdx + 1; i < rawRows.Count; i++)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var c = 0; c < headers.Count; c++)
            {
                if (string.IsNullOrWhiteSpace(headers[c])) continue;
                dict[headers[c]] = c < rawRows[i].Count ? rawRows[i][c] : string.Empty;
            }
            if (dict.Values.Any(v => !string.IsNullOrWhiteSpace(v)))
                result.Add(dict);
        }
        return result;
    }

    private static string BuildWorksheetXml(ExcelSheetRequest sheet)
    {
        var sb = new StringBuilder();
        sb.Append("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>""");
        sb.Append("""<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">""");
        sb.Append("""<sheetViews><sheetView workbookViewId="0"><pane ySplit="2" topLeftCell="A3" activePane="bottomLeft" state="frozen"/></sheetView></sheetViews>""");

        // Column widths
        sb.Append("<cols>");
        for (var i = 0; i < sheet.Columns.Count; i++)
        {
            var maxLen = sheet.Columns[i].Header.Length;
            foreach (var r in sheet.Rows.Take(50))
            {
                if (i < r.Count && r[i] is not null)
                    maxLen = Math.Max(maxLen, FormatCsvCell(r[i]).Length);
            }
            var width = Math.Clamp(maxLen + 4, 12, 42);
            sb.Append($"<col min=\"{i + 1}\" max=\"{i + 1}\" width=\"{width}\" customWidth=\"1\"/>");
        }
        sb.Append("</cols><sheetData>");

        // Row 1: Report Title Banner
        var banner = $"Kapsons Retail Pvt. Ltd. · {sheet.ReportTitle} · Generated {DateTime.UtcNow.AddHours(5.5):dd-MMM-yyyy HH:mm} IST by {sheet.GeneratedBy}";
        sb.Append($"<row r=\"1\" ht=\"22\" customHeight=\"1\"><c r=\"A1\" t=\"inlineStr\" s=\"1\"><is><t>{XmlEscape(banner)}</t></is></c></row>");

        // Row 2: Styled Navy Column Headers
        sb.Append("<row r=\"2\" ht=\"22\" customHeight=\"1\">");
        for (var c = 0; c < sheet.Columns.Count; c++)
        {
            var colRef = ColumnLetter(c) + "2";
            sb.Append($"<c r=\"{colRef}\" t=\"inlineStr\" s=\"2\"><is><t>{XmlEscape(sheet.Columns[c].Header)}</t></is></c>");
        }
        sb.Append("</row>");

        // Data Rows (starting at row 3)
        var rowNum = 3;
        foreach (var row in sheet.Rows)
        {
            sb.Append($"<row r=\"{rowNum}\">");
            for (var c = 0; c < sheet.Columns.Count; c++)
            {
                var colRef = ColumnLetter(c) + rowNum;
                var val = c < row.Count ? row[c] : null;
                var col = sheet.Columns[c];

                if (val is null)
                {
                    sb.Append($"<c r=\"{colRef}\" t=\"inlineStr\" s=\"0\"><is><t></t></is></c>");
                }
                else if (col.IsNumeric && TryToDecimal(val, out var num))
                {
                    var style = col.IsCurrency ? 4 : 3;
                    sb.Append($"<c r=\"{colRef}\" s=\"{style}\"><v>{num.ToString(CultureInfo.InvariantCulture)}</v></c>");
                }
                else
                {
                    sb.Append($"<c r=\"{colRef}\" t=\"inlineStr\" s=\"0\"><is><t>{XmlEscape(FormatCsvCell(val))}</t></is></c>");
                }
            }
            sb.Append("</row>");
            rowNum++;
        }

        // Optional Totals Row with real Excel SUM formulas
        if (sheet.IncludeTotalsRow && sheet.Rows.Count > 0)
        {
            var lastDataRow = rowNum - 1;
            sb.Append($"<row r=\"{rowNum}\" ht=\"22\" customHeight=\"1\">");
            for (var c = 0; c < sheet.Columns.Count; c++)
            {
                var colLetter = ColumnLetter(c);
                var colRef = colLetter + rowNum;
                if (c == 0)
                {
                    sb.Append($"<c r=\"{colRef}\" t=\"inlineStr\" s=\"5\"><is><t>TOTAL ({sheet.Rows.Count} rows)</t></is></c>");
                }
                else if (sheet.Columns[c].IsNumeric)
                {
                    var style = sheet.Columns[c].IsCurrency ? 6 : 5;
                    sb.Append($"<c r=\"{colRef}\" s=\"{style}\"><f>SUM({colLetter}3:{colLetter}{lastDataRow})</f></c>");
                }
                else
                {
                    sb.Append($"<c r=\"{colRef}\" t=\"inlineStr\" s=\"5\"><is><t></t></is></c>");
                }
            }
            sb.Append("</row>");
        }

        sb.Append("</sheetData></worksheet>");
        return sb.ToString();
    }

    private static bool TryToDecimal(object val, out decimal result)
    {
        switch (val)
        {
            case decimal d: result = d; return true;
            case int i: result = i; return true;
            case long l: result = l; return true;
            case double db: result = (decimal)db; return true;
            case float f: result = (decimal)f; return true;
            default:
                return decimal.TryParse(val.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out result);
        }
    }

    private static string FormatCsvCell(object? value) => value switch
    {
        null => string.Empty,
        DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateTime dt => dt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
        DateTimeOffset dto => dto.ToOffset(TimeSpan.FromHours(5.5)).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
        decimal m => m.ToString("0.##", CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty
    };

    private static string CsvEscape(string s)
    {
        if (s.Contains(',') || s.Contains('"') || s.Contains('\n') || s.Contains('\r'))
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        return s;
    }

    private static List<string> SplitCsvLine(string line)
    {
        var list = new List<string>();
        var sb = new StringBuilder();
        var inQuotes = false;
        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                else inQuotes = !inQuotes;
            }
            else if (ch == ',' && !inQuotes)
            {
                list.Add(sb.ToString());
                sb.Clear();
            }
            else sb.Append(ch);
        }
        list.Add(sb.ToString());
        return list;
    }

    private static int ColumnIndexFromCellRef(string cellRef)
    {
        if (string.IsNullOrWhiteSpace(cellRef)) return -1;
        var col = 0;
        foreach (var ch in cellRef)
        {
            if (char.IsLetter(ch)) col = col * 26 + (char.ToUpperInvariant(ch) - 'A' + 1);
            else break;
        }
        return col - 1;
    }

    private static string ColumnLetter(int index)
    {
        var sb = new StringBuilder();
        var n = index + 1;
        while (n > 0)
        {
            n--;
            sb.Insert(0, (char)('A' + (n % 26)));
            n /= 26;
        }
        return sb.ToString();
    }

    private static string SanitiseSheetName(string name)
    {
        var clean = new string((name ?? "Report").Where(c => !"[]:*?/\\".Contains(c)).ToArray()).Trim();
        if (string.IsNullOrWhiteSpace(clean)) clean = "Report";
        return clean.Length > 31 ? clean[..31] : clean;
    }

    private static string XmlEscape(string text) => SecurityElement.Escape(text) ?? string.Empty;

    private static void WriteEntry(ZipArchive zip, string path, string content)
    {
        var entry = zip.CreateEntry(path, CompressionLevel.Optimal);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content);
    }

    private static string BuildWorkbookXml(string sheetName) =>
        $"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?><workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="{XmlEscape(sheetName)}" sheetId="1" r:id="rId1"/></sheets></workbook>""";

    private const string ContentTypesXml =
        """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/><Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/></Types>""";

    private const string RootRelsXml =
        """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>""";

    private const string WorkbookRelsXml =
        """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/><Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/></Relationships>""";

    // Styles: 0=Normal, 1=Title Banner, 2=Navy Header, 3=Numeric, 4=INR Currency, 5=Totals Bold, 6=Totals INR Currency
    private const string StylesXml =
        """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><numFmts count="1"><numFmt numFmtId="164" formatCode="₹#,##0.00"/></numFmts><fonts count="4"><font><sz val="10"/><name val="Calibri"/></font><font><b/><sz val="11"/><color rgb="FF0F2048"/><name val="Calibri"/></font><font><b/><sz val="10"/><color rgb="FFFFFFFF"/><name val="Calibri"/></font><font><b/><sz val="10"/><color rgb="FF0F2048"/><name val="Calibri"/></font></fonts><fills count="4"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill><fill><patternFill patternType="solid"><fgColor rgb="FF0F2048"/></patternFill></fill><fill><patternFill patternType="solid"><fgColor rgb="FFEDF2F8"/></patternFill></fill></fills><borders count="2"><border><left/><right/><top/><bottom/><diagonal/></border><border><left style="thin"><color rgb="FFD6DFEC"/></left><right style="thin"><color rgb="FFD6DFEC"/></right><top style="thin"><color rgb="FFD6DFEC"/></top><bottom style="thin"><color rgb="FFD6DFEC"/></bottom><diagonal/></border></borders><cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs><cellXfs count="7"><xf numFmtId="0" fontId="0" fillId="0" borderId="1" xfId="0"/><xf numFmtId="0" fontId="1" fillId="3" borderId="0" xfId="0"/><xf numFmtId="0" fontId="2" fillId="2" borderId="1" xfId="0"/><xf numFmtId="3" fontId="0" fillId="0" borderId="1" xfId="0"/><xf numFmtId="164" fontId="0" fillId="0" borderId="1" xfId="0"/><xf numFmtId="0" fontId="3" fillId="3" borderId="1" xfId="0"/><xf numFmtId="164" fontId="3" fillId="3" borderId="1" xfId="0"/></cellXfs></styleSheet>""";
}

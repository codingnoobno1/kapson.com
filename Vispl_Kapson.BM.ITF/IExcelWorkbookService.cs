namespace Vispl_Kapson.BM.ITF;

public sealed record ExcelColumnDef(string Header, bool IsNumeric = false, bool IsCurrency = false);

public sealed record ExcelSheetRequest(
    string SheetName,
    string ReportTitle,
    string GeneratedBy,
    IReadOnlyList<ExcelColumnDef> Columns,
    IReadOnlyList<IReadOnlyList<object?>> Rows,
    bool IncludeTotalsRow = false);

public interface IExcelWorkbookService
{
    byte[] BuildXlsx(ExcelSheetRequest sheet);
    byte[] BuildCsv(ExcelSheetRequest sheet);
    IReadOnlyList<Dictionary<string, string>> ParseTabularFile(Stream stream, string fileName);
}

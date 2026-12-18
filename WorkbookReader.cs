using System.Globalization;
using ClosedXML.Excel;
using TechOffice.Sample.Common;

namespace TechOffice.Sample.Features.BoqImport;

/// <summary>One non-empty spreadsheet row as display text. <c>IsMerged</c> = part of a wide merged range (typical for section titles).</summary>
public sealed record GridRow(int Number, IReadOnlyList<string> Cells, bool IsMerged = false)
{
    /// <summary>Text of a 1-based column, "" when outside the row.</summary>
    public string this[int? column] => column is int c && c >= 1 && c <= Cells.Count ? Cells[c - 1] : "";
}

/// <summary>A sheet reduced to plain text, independent of ClosedXML so the parsing logic is easy to unit test.</summary>
public sealed record SheetGrid(string Name, int ColumnCount, int LastRow, IReadOnlyList<GridRow> Rows)
{
    public GridRow? Row(int number) => Rows.FirstOrDefault(r => r.Number == number);
}

/// <summary>Turns an uploaded .xlsx into <see cref="SheetGrid"/>s, with the limits that keep a request cheap.</summary>
public static class WorkbookReader
{
    public const int MaxSheets = 10;
    public const int MaxColumns = 26;
    public const int MaxRows = 2000;
    private const int WideMerge = 3;

    public static IReadOnlyList<SheetGrid> Read(Stream xlsx)
    {
        XLWorkbook wb;
        try { wb = new XLWorkbook(xlsx); }
        catch (Exception) { throw new AppException("تعذّر قراءة الملف. تأكد أنه ملف Excel سليم بصيغة ‎.xlsx"); }

        using (wb)
        {
            return wb.Worksheets
                .Where(ws => ws.Visibility == XLWorksheetVisibility.Visible)
                .Take(MaxSheets)
                .Select(ToGrid)
                .ToList();
        }
    }

    private static SheetGrid ToGrid(IXLWorksheet ws)
    {
        var used = ws.RangeUsed();
        if (used is null) return new SheetGrid(ws.Name, 0, 0, []);

        var lastRow = Math.Min(used.LastRow().RowNumber(), MaxRows);
        var cols = Math.Min(used.LastColumn().ColumnNumber(), MaxColumns);

        var mergedRows = new HashSet<int>();
        foreach (var m in ws.MergedRanges)
            if (m.ColumnCount() >= WideMerge) mergedRows.Add(m.FirstRow().RowNumber());

        var rows = new List<GridRow>();
        for (var r = 1; r <= lastRow; r++)
        {
            var cells = new string[cols];
            var any = false;
            for (var c = 1; c <= cols; c++)
            {
                cells[c - 1] = Text(ws.Cell(r, c));
                any |= cells[c - 1].Length > 0;
            }
            if (any) rows.Add(new GridRow(r, cells, mergedRows.Contains(r)));
        }
        return new SheetGrid(ws.Name, cols, lastRow, rows);
    }

    /// <summary>The value a person sees: cached result for formulas, invariant numbers, trimmed text.</summary>
    public static string Text(IXLCell cell)
    {
        try
        {
            var v = cell.HasFormula ? cell.CachedValue : cell.Value;
            if (v.IsBlank) return "";
            if (v.IsNumber) return ((decimal)v.GetNumber()).ToString("0.############", CultureInfo.InvariantCulture);
            if (v.IsDateTime) return v.GetDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return v.ToString(CultureInfo.InvariantCulture).Trim();
        }
        catch (Exception) { return ""; }
    }

    public static string ColumnLetter(int n)
    {
        var s = "";
        while (n > 0) { var m = (n - 1) % 26; s = (char)('A' + m) + s; n = (n - 1) / 26; }
        return s;
    }
}

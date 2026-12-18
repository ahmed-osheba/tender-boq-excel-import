using TechOffice.Sample.Features.BoqImport;

namespace TechOffice.Sample.Tests;

/// <summary>Builds small in-memory sheets for the pure parsing tests (no Excel file involved).</summary>
internal static class Grid
{
    public static SheetGrid Of(params string[][] rows) => Of(rows.Select((r, i) => new GridRow(i + 1, r)).ToArray());

    public static SheetGrid Of(params GridRow[] rows)
    {
        var cols = rows.Max(r => r.Cells.Count);
        var padded = rows.Select(r => r with { Cells = r.Cells.Concat(Enumerable.Repeat("", cols - r.Cells.Count)).ToArray() }).ToList();
        return new SheetGrid("Sheet1", cols, rows.Max(r => r.Number), padded);
    }

    public static GridRow Row(int number, params string[] cells) => new(number, cells);
    public static GridRow Merged(int number, string text) => new(number, [text], IsMerged: true);

    public static SheetGrid Sample(string key)
    {
        using var ms = new MemoryStream(SampleBoqFiles.Build(key)!);
        return WorkbookReader.Read(ms).Single(s => s.Name is "جدول الكميات" or "BOQ");
    }
}

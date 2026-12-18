using TechOffice.Sample.Common;

namespace TechOffice.Sample.Features.BoqImport;

public sealed record ParseResult(IReadOnlyList<PreviewRowDto> Rows, RowCounters Counters);

/// <summary>
/// Classifies every row under the header as an item, a section title («قسم») or a skipped row, and flags what
/// a quantity surveyor would want to review before the BOQ goes to pricing.
/// </summary>
public static class BoqRowParser
{
    public static class Flags
    {
        public const string MissingQty = "missing-qty";
        public const string NonNumericQty = "non-numeric-qty";
        public const string ZeroQty = "zero-qty";
        public const string MissingUnit = "missing-unit";
        public const string DuplicateNo = "duplicate-no";
        public const string TotalRow = "total-row";
        public const string NoDescription = "no-description";
    }

    // Totals, sub-totals and carried-forward lines are recalculated later, never imported as items.
    private static readonly string[] TotalWords =
        ["اجمالي", "الاجمالي", "المجموع", "مجموع", "الجملة", "جملة", "المنقول", "ما قبله", "total", "sub total", "subtotal", "grand total", "carried forward", "brought forward"];
    private static readonly string[] TotalKeys = TotalWords.Select(ArabicText.Key).Distinct().ToArray();

    public static bool IsTotalRow(string description)
    {
        var k = ArabicText.Key(description);
        return k.Length > 0 && TotalKeys.Any(w => k == w || k.StartsWith(w + " "));
    }

    public static ParseResult Parse(SheetGrid sheet, int headerRow, ColumnMapping m)
    {
        var rows = new List<PreviewRowDto>();
        var firstRowOfNo = new Dictionary<string, int>();
        int valid = 0, warnings = 0, sections = 0, skipped = 0;

        foreach (var r in sheet.Rows.Where(r => r.Number > headerRow))
        {
            var itemNo = Clean(r[m.ItemNo]);
            var desc = r[m.Description];
            var unit = Clean(r[m.Unit]);
            var qtyText = Clean(r[m.Quantity]);
            var hasPrice = r[m.UnitPrice].Length > 0 || r[m.Total].Length > 0;

            // A section title merged across the table, or typed in another column than the description.
            if (desc.Length == 0 && qtyText is null && unit is null)
            {
                desc = r.Cells.FirstOrDefault(t => t.Length > 2 && ArabicText.ParseQuantity(t) is null) ?? "";
                if (desc == itemNo) itemNo = null;
            }

            if (desc.Length == 0)
            {
                if (qtyText is null && unit is null) continue;                    // stray number, page footer…
                rows.Add(Skip(r, itemNo, "", unit, qtyText, Flags.NoDescription, "صف بدون وصف — لن يُستورد"));
                skipped++;
                continue;
            }

            if (IsTotalRow(desc) && unit is null)
            {
                rows.Add(Skip(r, itemNo, desc, unit, qtyText, Flags.TotalRow, "صف إجماليات — يُحسب لاحقًا ولا يُستورد"));
                skipped++;
                continue;
            }

            if (r.IsMerged || (qtyText is null && unit is null && !hasPrice))
            {
                rows.Add(new PreviewRowDto(r.Number, RowStatus.Section, itemNo, desc, null, null, null, []));
                sections++;
                continue;
            }

            var flags = new List<RowFlag>();
            var qty = ArabicText.ParseQuantity(qtyText);
            if (qtyText is null) flags.Add(new(Flags.MissingQty, "الكمية غير موجودة"));
            else if (qty is null) flags.Add(new(Flags.NonNumericQty, $"الكمية ليست رقمًا: «{qtyText}»"));
            else if (qty <= 0) flags.Add(new(Flags.ZeroQty, "الكمية صفر أو سالبة"));
            if (unit is null) flags.Add(new(Flags.MissingUnit, "الوحدة غير محددة"));

            if (itemNo is not null)
            {
                var key = ArabicText.Normalize(itemNo);
                if (firstRowOfNo.TryGetValue(key, out var first)) flags.Add(new(Flags.DuplicateNo, $"رقم البند مكرر (أول ظهور في الصف {first})"));
                else firstRowOfNo[key] = r.Number;
            }

            var status = flags.Count == 0 ? RowStatus.Valid : RowStatus.Warning;
            if (status == RowStatus.Valid) valid++; else warnings++;
            rows.Add(new PreviewRowDto(r.Number, status, itemNo, desc, unit, qtyText, qty, flags));
        }

        return new ParseResult(rows, new RowCounters(valid, warnings, sections, skipped));
    }

    private static PreviewRowDto Skip(GridRow r, string? itemNo, string desc, string? unit, string? qty, string code, string message) =>
        new(r.Number, RowStatus.Skipped, itemNo, desc, unit, qty, null, [new RowFlag(code, message)]);

    private static string? Clean(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}

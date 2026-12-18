using TechOffice.Sample.Common;

namespace TechOffice.Sample.Features.BoqImport;

public sealed record HeaderMatch(int Row, ColumnMapping Mapping, IReadOnlyDictionary<BoqField, double> FieldScores)
{
    /// <summary>0..1 — how sure we are about the columns that matter (description, quantity, unit, item no.).</summary>
    public double Confidence => HeaderDetector.Confidence(FieldScores);
}

/// <summary>
/// Finds the header row of a BOQ sheet and maps its columns by fuzzy Arabic/English matching.
/// Every contractor lays the table out differently: a title above, headers on row 1 or row 5, columns in any order.
/// </summary>
public static class HeaderDetector
{
    public const int RowsToScan = 30;

    // Written the way people type them; compared after ArabicText.Key (normalized, definite article dropped).
    private static readonly Dictionary<BoqField, string[]> Synonyms = new()
    {
        [BoqField.ItemNo] = ["م", "رقم البند", "رقم", "البند رقم", "مسلسل", "تسلسل", "كود البند", "رمز البند", "item no", "item", "no", "ref", "s n", "sr", "code", "#"],
        [BoqField.Description] = ["وصف البند", "الوصف", "البيان", "بيان الأعمال", "وصف الأعمال", "description", "item description", "description of work", "description of works", "particulars"],
        [BoqField.Unit] = ["الوحدة", "وحدة القياس", "unit", "uom", "u m"],
        [BoqField.Quantity] = ["الكمية", "الكميات", "qty", "quantity", "quantities", "q ty"],
        [BoqField.UnitPrice] = ["سعر الوحدة", "الفئة", "السعر", "unit price", "unit rate", "rate", "price"],
        [BoqField.Total] = ["الإجمالي", "إجمالي السعر", "القيمة", "المبلغ", "السعر الإجمالي", "total", "amount", "total price", "total amount"],
    };

    private static readonly Dictionary<BoqField, string[]> Keys =
        Synonyms.ToDictionary(kv => kv.Key, kv => kv.Value.Select(ArabicText.Key).Distinct().ToArray());

    private static readonly Dictionary<BoqField, double> Weight = new()
    {
        [BoqField.Description] = 3, [BoqField.Quantity] = 3, [BoqField.Unit] = 2,
        [BoqField.ItemNo] = 1, [BoqField.UnitPrice] = 1, [BoqField.Total] = 1,
    };

    /// <summary>1 = exact synonym, 0.8 = starts with one, 0.6 = contains one as whole words, 0 = no match.</summary>
    public static double Score(string? header, BoqField field)
    {
        var key = ArabicText.Key(header);
        if (key.Length == 0 || key.Length > 60) return 0;
        double best = 0;
        foreach (var w in Keys[field])
        {
            if (key == w) return 1;
            if (w.Length < 2) continue;                                  // «م» and «#» only count as the whole header
            if (key.StartsWith(w + " ")) best = Math.Max(best, 0.8);
            else if (w.Length >= 4 && $" {key} ".Contains($" {w} ")) best = Math.Max(best, 0.6);
        }
        return best;
    }

    /// <summary>Scans the first rows and returns the best header row, or null when nothing looks like a BOQ header.</summary>
    public static HeaderMatch? Detect(SheetGrid sheet)
    {
        HeaderMatch? best = null;
        double bestScore = 0;
        foreach (var row in sheet.Rows.TakeWhile(r => r.Number <= RowsToScan))
        {
            var m = MatchRow(row);
            if (m is null) continue;
            var score = m.FieldScores.Sum(kv => Weight[kv.Key] * kv.Value);
            if (score > bestScore) { best = m; bestScore = score; }   // ties keep the earlier row
        }
        return best;
    }

    /// <summary>
    /// Maps the cells of one row to fields. Best matches are taken first, one field per column and one column per field,
    /// so «سعر الوحدة» goes to unit price even though it also contains «الوحدة».
    /// </summary>
    public static HeaderMatch? MatchRow(GridRow row)
    {
        var candidates =
            from c in Enumerable.Range(1, row.Cells.Count)
            from f in Enum.GetValues<BoqField>()
            let s = Score(row[c], f)
            where s > 0
            orderby s descending, Weight[f] descending, c
            select (Column: c, Field: f, Score: s);

        var byField = new Dictionary<BoqField, (int Column, double Score)>();
        var usedCols = new HashSet<int>();
        foreach (var x in candidates)
        {
            if (byField.ContainsKey(x.Field) || usedCols.Contains(x.Column)) continue;
            byField[x.Field] = (x.Column, x.Score);
            usedCols.Add(x.Column);
        }

        if (!byField.ContainsKey(BoqField.Description) || !(byField.ContainsKey(BoqField.Quantity) || byField.ContainsKey(BoqField.Unit)))
            return null;

        int? Col(BoqField f) => byField.TryGetValue(f, out var v) ? v.Column : null;
        var mapping = new ColumnMapping(Col(BoqField.ItemNo), Col(BoqField.Description), Col(BoqField.Unit),
            Col(BoqField.Quantity), Col(BoqField.UnitPrice), Col(BoqField.Total));
        return new HeaderMatch(row.Number, mapping, byField.ToDictionary(kv => kv.Key, kv => kv.Value.Score));
    }

    /// <summary>Scores a mapping the user chose against the header texts of that row (so the UI can show how sure it looks).</summary>
    public static Dictionary<BoqField, double> ScoreMapping(GridRow? header, ColumnMapping m) =>
        m.Assigned().ToDictionary(a => a.Field, a => header is null ? 0 : Score(header[a.Column], a.Field));

    public static double Confidence(IReadOnlyDictionary<BoqField, double> scores)
    {
        double Get(BoqField f) => scores.TryGetValue(f, out var v) ? v : 0;
        var core = 3 * Get(BoqField.Description) + 3 * Get(BoqField.Quantity) + 2 * Get(BoqField.Unit) + Get(BoqField.ItemNo);
        return Math.Round(core / 9, 2);
    }

    /// <summary>No header found: assume the column with the longest texts is the description and let the user map the rest.</summary>
    public static ColumnMapping Fallback(SheetGrid sheet)
    {
        int? best = null; double bestLen = 0;
        for (var c = 1; c <= sheet.ColumnCount; c++)
        {
            var texts = sheet.Rows.Take(60).Select(r => r[c]).Where(t => t.Length > 0 && ArabicText.ParseQuantity(t) is null).ToList();
            if (texts.Count == 0) continue;
            var avg = texts.Average(t => t.Length);
            if (avg > bestLen) { bestLen = avg; best = c; }
        }
        return ColumnMapping.Empty with { Description = best };
    }
}

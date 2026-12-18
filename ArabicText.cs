using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace TechOffice.Sample.Common;

/// <summary>Arabic/English text helpers used to compare spreadsheet headers and read quantities typed by people.</summary>
public static partial class ArabicText
{
    [GeneratedRegex("[\u0610-\u061A\u064B-\u065F\u0670\u06D6-\u06ED]")] private static partial Regex Diacritics();
    [GeneratedRegex(@"[^\p{L}\p{N}\s#]")] private static partial Regex Punctuation();
    [GeneratedRegex(@"\s+")] private static partial Regex Spaces();
    [GeneratedRegex(@"^\d{1,3}(,\d{3})+(\.\d+)?$")] private static partial Regex ThousandsWithCommas();

    /// <summary>Arabic-Indic (٠-٩) and Persian (۰-۹) digits → 0-9; Arabic decimal/thousands marks → . and ,</summary>
    public static string ToWesternDigits(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var ch in s)
        {
            if (ch is >= '\u0660' and <= '\u0669') sb.Append((char)('0' + (ch - '\u0660')));
            else if (ch is >= '\u06F0' and <= '\u06F9') sb.Append((char)('0' + (ch - '\u06F0')));
            else if (ch == '\u066B') sb.Append('.');                 // Arabic decimal separator ٫
            else if (ch is '\u066C' or '\u060C') sb.Append(',');     // Arabic thousands separator ٬ and Arabic comma ،
            else sb.Append(ch);
        }
        return sb.ToString();
    }

    /// <summary>
    /// Canonical form for comparisons: أ/إ/آ→ا, ة→ه, ى→ي, no tatweel or diacritics, western digits,
    /// lower-case, punctuation turned into spaces and runs of spaces collapsed.
    /// </summary>
    public static string Normalize(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";
        s = ToWesternDigits(s).Replace("\u0640", "");                 // tatweel ـ
        s = Diacritics().Replace(s, "");
        s = s.Replace('أ', 'ا').Replace('إ', 'ا').Replace('آ', 'ا').Replace('ٱ', 'ا')
             .Replace('ة', 'ه').Replace('ى', 'ي');
        s = Punctuation().Replace(s.ToLowerInvariant(), " ");
        return Spaces().Replace(s, " ").Trim();
    }

    /// <summary>Normalized text with the definite article dropped from each word, so «الكمية» and «كمية» compare equal.</summary>
    public static string Key(string? s) => string.Join(' ',
        Normalize(s).Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => w.Length > 3 && w.StartsWith("ال") ? w[2..] : w));

    /// <summary>
    /// Reads a quantity typed as text: «١٬٢٥٠٫٥», «1,250.5», «12,5», « 980 ». Returns null when it is not a plain number
    /// (e.g. «حسب الطبيعة», «LS», «120 م2»).
    /// </summary>
    public static decimal? ParseQuantity(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var s = ToWesternDigits(text).Replace("\u00A0", "").Replace(" ", "").Trim();
        if (s.Length == 0) return null;

        if (ThousandsWithCommas().IsMatch(s)) s = s.Replace(",", "");           // 1,250 / 1,250.75
        else if (s.Count(c => c == ',') == 1 && !s.Contains('.')) s = s.Replace(',', '.'); // 12,5 (decimal comma)

        return decimal.TryParse(s, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v)
            ? v : null;
    }
}

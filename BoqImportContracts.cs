using System.ComponentModel.DataAnnotations;

namespace TechOffice.Sample.Features.BoqImport;

/// <summary>The BOQ fields the importer looks for. Description and Quantity are required to import.</summary>
public enum BoqField { ItemNo, Description, Unit, Quantity, UnitPrice, Total }

/// <summary>Which spreadsheet column (1-based, A = 1) holds each field. Null = not in this file.</summary>
public sealed record ColumnMapping(int? ItemNo, int? Description, int? Unit, int? Quantity, int? UnitPrice, int? Total)
{
    public static readonly ColumnMapping Empty = new(null, null, null, null, null, null);

    public int? this[BoqField f] => f switch
    {
        BoqField.ItemNo => ItemNo, BoqField.Description => Description, BoqField.Unit => Unit,
        BoqField.Quantity => Quantity, BoqField.UnitPrice => UnitPrice, _ => Total,
    };

    public IEnumerable<(BoqField Field, int Column)> Assigned()
    {
        foreach (var f in Enum.GetValues<BoqField>())
            if (this[f] is int c) yield return (f, c);
    }
}

public enum RowStatus { Valid, Warning, Section, Skipped }

public sealed record RowFlag(string Code, string Message);

public sealed record PreviewRowDto(int Row, RowStatus Status, string? ItemNo, string Description, string? Unit,
    string? QuantityText, decimal? Quantity, IReadOnlyList<RowFlag> Flags);

public sealed record RowCounters(int Valid, int Warnings, int Sections, int Skipped)
{
    public int Items => Valid + Warnings;
}

public sealed record ColumnDto(int Number, string Letter, string Header, string? Sample);

public sealed record SheetInfoDto(string Name, int RowCount, int ColumnCount, bool LooksLikeBoq, double Confidence);

public sealed record SheetAnalysisDto(
    string Sheet,
    int HeaderRow,
    bool AutoDetected,
    double Confidence,
    IReadOnlyDictionary<string, double> FieldConfidence,
    ColumnMapping Mapping,
    IReadOnlyList<ColumnDto> Columns,
    IReadOnlyList<PreviewRowDto> Rows,
    RowCounters Counters,
    IReadOnlyList<string> Notes);

public sealed record UploadDto(Guid UploadId, string FileName, long SizeBytes, IReadOnlyList<SheetInfoDto> Sheets, SheetAnalysisDto Analysis);

/// <summary>Re-parse a sheet. No mapping = detect it; a header row alone = detect the columns on that row.</summary>
public sealed record PreviewRequest(
    [Required(ErrorMessage = "اختر الشيت")] string Sheet,
    [Range(1, 2000, ErrorMessage = "رقم صف العناوين غير صحيح")] int? HeaderRow,
    ColumnMapping? Mapping);

public sealed record ConfirmRequest(
    Guid TenderId,
    [Required(ErrorMessage = "اختر الشيت")] string Sheet,
    [Range(1, 2000, ErrorMessage = "رقم صف العناوين غير صحيح")] int HeaderRow,
    [Required(ErrorMessage = "حدد أعمدة الجدول")] ColumnMapping Mapping);

public sealed record UnitCount(string Unit, int Lines);

public sealed record ImportSummaryDto(
    Guid ImportId, string TenderCode, string TenderName, string FileName, string Sheet,
    int ItemsImported, int SectionsImported, int Warnings, int Skipped,
    IReadOnlyList<UnitCount> Units, DateTime ImportedAt);

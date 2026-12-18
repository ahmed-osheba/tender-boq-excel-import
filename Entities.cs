namespace TechOffice.Sample.Domain;

/// <summary>A tender the contractor is preparing an offer for (only what this screen needs).</summary>
public sealed class Tender
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string OwnerEntity { get; set; } = "";
}

/// <summary>The uploaded workbook, kept until the user confirms the column mapping.</summary>
public sealed class BoqUpload
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FileName { get; set; } = "";
    public long SizeBytes { get; set; }
    public byte[] Content { get; set; } = [];
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}

public enum BoqLineKind { Section, Item }

/// <summary>A confirmed import: the BOQ lines of one sheet attached to a tender. Nothing is priced here.</summary>
public sealed class ImportedBoq
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenderId { get; set; }
    public Tender? Tender { get; set; }
    public Guid UploadId { get; set; }
    public string FileName { get; set; } = "";
    public string SheetName { get; set; } = "";
    public int HeaderRow { get; set; }
    public int ItemCount { get; set; }
    public int SectionCount { get; set; }
    public int WarningCount { get; set; }
    public int SkippedCount { get; set; }
    public DateTime ImportedAt { get; set; } = DateTime.UtcNow;
    public List<BoqLine> Lines { get; set; } = new();
}

public sealed class BoqLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ImportId { get; set; }
    public int Seq { get; set; }
    public int SourceRow { get; set; }
    public BoqLineKind Kind { get; set; }
    public string? ItemNo { get; set; }
    public string Description { get; set; } = "";
    public string? Unit { get; set; }
    /// <summary>Null when the sheet had no usable quantity; the line is kept and flagged for review.</summary>
    public decimal? Quantity { get; set; }
    public string? Review { get; set; }
}

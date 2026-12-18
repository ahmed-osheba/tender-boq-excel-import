using Microsoft.EntityFrameworkCore;
using TechOffice.Sample.Common;
using TechOffice.Sample.Data;
using TechOffice.Sample.Domain;

namespace TechOffice.Sample.Features.BoqImport;

/// <summary>Upload → detect → (user adjusts) → preview → confirm. Prices are never touched here.</summary>
public sealed class BoqImportService(AppDbContext db, TimeProvider clock)
{
    public const long MaxBytes = 5 * 1024 * 1024;
    private static readonly TimeSpan UploadLifetime = TimeSpan.FromHours(24);

    public async Task<UploadDto> UploadAsync(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0) throw new AppException("اختر ملف Excel لجدول الكميات", field: "file");
        if (!string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
            throw new AppException("الملف لازم يكون Excel بصيغة ‎.xlsx (افتح ملفات xls أو csv في Excel واحفظها بصيغة xlsx)", field: "file");
        if (file.Length > MaxBytes) throw new AppException("حجم الملف أكبر من 5 ميجابايت", field: "file");

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        return await StoreAsync(Path.GetFileName(file.FileName), ms.ToArray(), ct);
    }

    public Task<UploadDto> UploadSampleAsync(string key, CancellationToken ct)
    {
        var bytes = SampleBoqFiles.Build(key) ?? throw new AppException("الملف الجاهز غير موجود", StatusCodes.Status404NotFound);
        return StoreAsync(SampleBoqFiles.FileNames[key], bytes, ct);
    }

    private async Task<UploadDto> StoreAsync(string fileName, byte[] bytes, CancellationToken ct)
    {
        // .xlsx is a zip package: anything else renamed to .xlsx is rejected before ClosedXML sees it.
        if (bytes.Length < 4 || bytes[0] != (byte)'P' || bytes[1] != (byte)'K')
            throw new AppException("تعذّر قراءة الملف. تأكد أنه ملف Excel سليم بصيغة ‎.xlsx", field: "file");

        var sheets = WorkbookReader.Read(new MemoryStream(bytes));
        if (sheets.All(s => s.Rows.Count == 0)) throw new AppException("الملف لا يحتوي على بيانات", field: "file");

        var infos = sheets.Select(s => (Sheet: s, Match: HeaderDetector.Detect(s))).ToList();
        var best = infos.Where(x => x.Match is not null).OrderByDescending(x => x.Match!.Confidence).Select(x => x.Sheet).FirstOrDefault()
                   ?? sheets.First(s => s.Rows.Count > 0);

        var now = clock.GetUtcNow().UtcDateTime;
        var stale = await db.Uploads.Where(u => u.UploadedAt < now - UploadLifetime).ToListAsync(ct);
        db.Uploads.RemoveRange(stale);
        var upload = new BoqUpload { FileName = fileName, SizeBytes = bytes.Length, Content = bytes, UploadedAt = now };
        db.Uploads.Add(upload);
        await db.SaveChangesAsync(ct);

        return new UploadDto(upload.Id, upload.FileName, upload.SizeBytes,
            infos.Select(x => new SheetInfoDto(x.Sheet.Name, x.Sheet.Rows.Count, x.Sheet.ColumnCount, x.Match is not null, x.Match?.Confidence ?? 0)).ToList(),
            Analyze(best, null, null));
    }

    public async Task<SheetAnalysisDto> PreviewAsync(Guid uploadId, PreviewRequest r, CancellationToken ct)
    {
        var sheet = await LoadSheetAsync(uploadId, r.Sheet, ct);
        return Analyze(sheet, r.HeaderRow, r.Mapping);
    }

    public async Task<ImportSummaryDto> ConfirmAsync(Guid uploadId, ConfirmRequest r, CancellationToken ct)
    {
        var tender = await db.Tenders.FirstOrDefaultAsync(t => t.Id == r.TenderId, ct)
            ?? throw new AppException("اختر المنافسة التي سيُستورد إليها الجدول", field: "tenderId");
        if (r.Mapping.Description is null) throw new AppException("حدد عمود وصف البند", field: "mapping.description");
        if (r.Mapping.Quantity is null) throw new AppException("حدد عمود الكمية", field: "mapping.quantity");

        var upload = await db.Uploads.FirstOrDefaultAsync(u => u.Id == uploadId, ct) ?? throw Expired();
        var sheet = FindSheet(upload, r.Sheet);
        ValidateMapping(sheet, r.Mapping);
        var parsed = BoqRowParser.Parse(sheet, r.HeaderRow, r.Mapping);
        if (parsed.Counters.Items == 0) throw new AppException("لا توجد بنود صالحة للاستيراد بهذه الأعمدة. راجع تحديد الأعمدة وصف العناوين");

        var import = new ImportedBoq
        {
            TenderId = tender.Id, UploadId = upload.Id, FileName = upload.FileName, SheetName = sheet.Name, HeaderRow = r.HeaderRow,
            ItemCount = parsed.Counters.Items, SectionCount = parsed.Counters.Sections,
            WarningCount = parsed.Counters.Warnings, SkippedCount = parsed.Counters.Skipped,
            ImportedAt = clock.GetUtcNow().UtcDateTime,
        };
        var seq = 0;
        foreach (var row in parsed.Rows.Where(x => x.Status != RowStatus.Skipped))
        {
            import.Lines.Add(new BoqLine
            {
                Seq = ++seq, SourceRow = row.Row, Kind = row.Status == RowStatus.Section ? BoqLineKind.Section : BoqLineKind.Item,
                ItemNo = row.ItemNo, Description = Trim(row.Description, 2000), Unit = row.Unit, Quantity = row.Quantity,
                Review = row.Flags.Count == 0 ? null : Trim(string.Join(" • ", row.Flags.Select(f => f.Message)), 500),
            });
        }
        db.Imports.Add(import);
        db.Uploads.Remove(upload);                       // the workbook itself is not kept after import
        await db.SaveChangesAsync(ct);

        var units = parsed.Rows.Where(x => x.Unit is not null && x.Status is RowStatus.Valid or RowStatus.Warning)
            .GroupBy(x => x.Unit!).Select(g => new UnitCount(g.Key, g.Count())).OrderByDescending(u => u.Lines).ToList();
        return new ImportSummaryDto(import.Id, tender.Code, tender.Name, import.FileName, import.SheetName,
            import.ItemCount, import.SectionCount, import.WarningCount, import.SkippedCount, units, import.ImportedAt);
    }

    /// <summary>Detects (or applies the user's) header row and mapping, then parses the rows for the preview table.</summary>
    public static SheetAnalysisDto Analyze(SheetGrid sheet, int? headerRow, ColumnMapping? mapping)
    {
        var notes = new List<string>();
        var auto = mapping is null;
        int header;
        if (mapping is null)
        {
            var match = headerRow is int h
                ? (sheet.Row(h) is { } row ? HeaderDetector.MatchRow(row) : null)
                : HeaderDetector.Detect(sheet);
            if (match is not null) { header = match.Row; mapping = match.Mapping; }
            else
            {
                header = headerRow ?? sheet.Rows.FirstOrDefault()?.Number ?? 1;
                mapping = HeaderDetector.Fallback(sheet);
                notes.Add("لم نتعرف على صف العناوين في هذا الشيت. حدد صف العناوين والأعمدة يدويًا.");
            }
        }
        else
        {
            header = headerRow ?? 1;
            ValidateMapping(sheet, mapping);
        }

        var headerCells = sheet.Row(header);
        var scores = HeaderDetector.ScoreMapping(headerCells, mapping);
        if (mapping.Quantity is null) notes.Add("لم يُحدَّد عمود الكمية — البنود ستظهر بدون كميات.");
        if (sheet.LastRow >= WorkbookReader.MaxRows) notes.Add($"تُقرأ أول {WorkbookReader.MaxRows} صف فقط من الشيت.");

        var parsed = mapping.Description is null
            ? new ParseResult([], new RowCounters(0, 0, 0, 0))
            : BoqRowParser.Parse(sheet, header, mapping);

        var columns = Enumerable.Range(1, sheet.ColumnCount).Select(c => new ColumnDto(c, WorkbookReader.ColumnLetter(c),
            headerCells?[c] ?? "",
            sheet.Rows.Where(r => r.Number > header).Select(r => r[c]).FirstOrDefault(t => t.Length > 0) is { } s ? Trim(s, 40) : null)).ToList();

        return new SheetAnalysisDto(sheet.Name, header, auto && notes.Count == 0, HeaderDetector.Confidence(scores),
            scores.ToDictionary(kv => JsonName(kv.Key), kv => kv.Value), mapping, columns, parsed.Rows, parsed.Counters, notes);
    }

    private static void ValidateMapping(SheetGrid sheet, ColumnMapping m)
    {
        foreach (var (field, col) in m.Assigned())
            if (col < 1 || col > Math.Max(sheet.ColumnCount, 1))
                throw new AppException("العمود المختار خارج حدود الشيت", field: $"mapping.{JsonName(field)}");
        var dup = m.Assigned().GroupBy(a => a.Column).FirstOrDefault(g => g.Count() > 1);
        if (dup is not null)
            throw new AppException($"العمود {WorkbookReader.ColumnLetter(dup.Key)} مختار لأكثر من حقل", field: $"mapping.{JsonName(dup.Last().Field)}");
    }

    private async Task<SheetGrid> LoadSheetAsync(Guid uploadId, string sheetName, CancellationToken ct)
    {
        var upload = await db.Uploads.AsNoTracking().FirstOrDefaultAsync(u => u.Id == uploadId, ct) ?? throw Expired();
        return FindSheet(upload, sheetName);
    }

    private static SheetGrid FindSheet(BoqUpload upload, string sheetName) =>
        WorkbookReader.Read(new MemoryStream(upload.Content)).FirstOrDefault(s => s.Name == sheetName)
        ?? throw new AppException("الشيت غير موجود في الملف", field: "sheet");

    private static AppException Expired() => new("انتهت صلاحية الملف المرفوع، ارفعه مرة أخرى", StatusCodes.Status404NotFound);

    private static string JsonName(BoqField f) => char.ToLowerInvariant(f.ToString()[0]) + f.ToString()[1..];

    private static string Trim(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";
}

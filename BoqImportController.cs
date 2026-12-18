using Microsoft.AspNetCore.Mvc;

namespace TechOffice.Sample.Features.BoqImport;

[ApiController, Route("api/boq")]
public sealed class BoqImportController(BoqImportService imports) : ControllerBase
{
    /// <summary>Upload a .xlsx (max 5 MB): returns the sheets and the detected mapping + preview of the best sheet.</summary>
    [HttpPost("uploads"), RequestSizeLimit(20_000_000), RequestFormLimits(MultipartBodyLengthLimit = 20_000_000)]
    public Task<UploadDto> Upload(IFormFile? file, CancellationToken ct) => imports.UploadAsync(file, ct);

    /// <summary>Loads one of the built-in fictional BOQ files as if it had been uploaded.</summary>
    [HttpPost("uploads/samples/{key}")]
    public Task<UploadDto> UploadSample(string key, CancellationToken ct) => imports.UploadSampleAsync(key, ct);

    [HttpPost("uploads/{id:guid}/preview")]
    public Task<SheetAnalysisDto> Preview(Guid id, PreviewRequest req, CancellationToken ct) => imports.PreviewAsync(id, req, ct);

    [HttpPost("uploads/{id:guid}/confirm")]
    public Task<ImportSummaryDto> Confirm(Guid id, ConfirmRequest req, CancellationToken ct) => imports.ConfirmAsync(id, req, ct);

    /// <summary>Download a sample file to open it in Excel.</summary>
    [HttpGet("samples/{key}")]
    public IActionResult Sample(string key) => SampleBoqFiles.Build(key) is { } bytes
        ? File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", SampleBoqFiles.FileNames[key])
        : NotFound();
}

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using TechOffice.Sample.Features.BoqImport;
using TechOffice.Sample.Features.Lookups;

namespace TechOffice.Sample.Tests;

public class BoqImportApiTests(TestApp app) : IClassFixture<TestApp>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly HttpClient _http = app.CreateClient();

    private Task<HttpResponseMessage> Upload(byte[] bytes, string fileName)
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        form.Add(file, "file", fileName);
        return _http.PostAsync("/api/boq/uploads", form);
    }

    private static async Task<T> Read<T>(HttpResponseMessage res)
    {
        Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
        return (await res.Content.ReadFromJsonAsync<T>(Json))!;
    }

    private static async Task<string> ProblemTitle(HttpResponseMessage res)
    {
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("title").GetString()!;
    }

    private async Task<Guid> TenderId() =>
        (await _http.GetFromJsonAsync<List<TenderOption>>("/api/lookups/tenders", Json))![0].Id;

    [Fact]
    public async Task Upload_preview_and_confirm_the_arabic_sample()
    {
        // 1) upload: the BOQ sheet is picked over the cover sheet and its header found on row 3
        var up = await Read<UploadDto>(await Upload(SampleBoqFiles.Build(SampleBoqFiles.Arabic)!, "boq.xlsx"));
        Assert.Equal(["الغلاف", "جدول الكميات"], up.Sheets.Select(s => s.Name));
        Assert.False(up.Sheets[0].LooksLikeBoq);
        var a = up.Analysis;
        Assert.Equal("جدول الكميات", a.Sheet);
        Assert.Equal(3, a.HeaderRow);
        Assert.True(a.AutoDetected);
        Assert.Equal(4, a.Mapping.Quantity);
        Assert.Equal(new RowCounters(6, 4, 3, 1), a.Counters);
        Assert.Equal("D", a.Columns[3].Letter);

        // 2) the user unmaps the unit column: every item now warns about its unit
        var changed = a.Mapping with { Unit = null };
        var p = await Read<SheetAnalysisDto>(await _http.PostAsJsonAsync($"/api/boq/uploads/{up.UploadId}/preview",
            new PreviewRequest(a.Sheet, a.HeaderRow, changed), Json));
        Assert.False(p.AutoDetected);
        Assert.Equal(0, p.Counters.Valid);
        Assert.All(p.Rows.Where(r => r.Status == RowStatus.Warning), r => Assert.Contains(r.Flags, f => f.Code == BoqRowParser.Flags.MissingUnit));

        // 3) confirm with the detected mapping: summary only, nothing priced
        var sum = await Read<ImportSummaryDto>(await _http.PostAsJsonAsync($"/api/boq/uploads/{up.UploadId}/confirm",
            new ConfirmRequest(await TenderId(), a.Sheet, a.HeaderRow, a.Mapping), Json));
        Assert.Equal(10, sum.ItemsImported);
        Assert.Equal(3, sum.SectionsImported);
        Assert.Equal(4, sum.Warnings);
        Assert.Equal(1, sum.Skipped);
        Assert.Equal("م3", sum.Units[0].Unit);

        // 4) the workbook is discarded after import
        var again = await _http.PostAsJsonAsync($"/api/boq/uploads/{up.UploadId}/confirm",
            new ConfirmRequest(await TenderId(), a.Sheet, a.HeaderRow, a.Mapping), Json);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
    }

    [Fact]
    public async Task Sample_button_loads_the_english_layout()
    {
        var up = await Read<UploadDto>(await _http.PostAsync("/api/boq/uploads/samples/english", null));
        Assert.Equal("boq-english-header-row1.xlsx", up.FileName);
        Assert.Equal("BOQ", up.Analysis.Sheet);
        Assert.Equal(1, up.Analysis.HeaderRow);
        Assert.Equal(1.0, up.Analysis.Confidence);

        // switching to the summary sheet: nothing recognizable, the user is told to map it by hand
        var s = await Read<SheetAnalysisDto>(await _http.PostAsJsonAsync($"/api/boq/uploads/{up.UploadId}/preview",
            new PreviewRequest("Summary", null, null), Json));
        Assert.False(s.AutoDetected);
        Assert.NotEmpty(s.Notes);
    }

    [Theory]
    [InlineData("boq.csv")]
    [InlineData("boq.xls")]
    [InlineData("boq.pdf")]
    public async Task Rejects_files_that_are_not_xlsx(string name)
    {
        var title = await ProblemTitle(await Upload(Encoding.UTF8.GetBytes("م,البيان,الكمية"), name));
        Assert.Contains("xlsx", title);
    }

    [Fact]
    public async Task Rejects_a_renamed_text_file()
        => Assert.Contains("تعذّر قراءة الملف", await ProblemTitle(await Upload(Encoding.UTF8.GetBytes("not a workbook"), "boq.xlsx")));

    [Fact]
    public async Task Rejects_files_over_5_mb()
        => Assert.Contains("5 ميجابايت", await ProblemTitle(await Upload(new byte[BoqImportService.MaxBytes + 1], "big.xlsx")));

    [Fact]
    public async Task Confirm_requires_a_quantity_column_and_distinct_columns()
    {
        var up = await Read<UploadDto>(await _http.PostAsync("/api/boq/uploads/samples/arabic", null));
        var a = up.Analysis;
        var url = $"/api/boq/uploads/{up.UploadId}/confirm";

        Assert.Equal("حدد عمود الكمية", await ProblemTitle(await _http.PostAsJsonAsync(url,
            new ConfirmRequest(await TenderId(), a.Sheet, a.HeaderRow, a.Mapping with { Quantity = null }), Json)));

        Assert.Contains("مختار لأكثر من حقل", await ProblemTitle(await _http.PostAsJsonAsync(url,
            new ConfirmRequest(await TenderId(), a.Sheet, a.HeaderRow, a.Mapping with { Unit = a.Mapping.Description }), Json)));

        Assert.Contains("اختر المنافسة", await ProblemTitle(await _http.PostAsJsonAsync(url,
            new ConfirmRequest(Guid.NewGuid(), a.Sheet, a.HeaderRow, a.Mapping), Json)));
    }
}

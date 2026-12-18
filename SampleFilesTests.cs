using TechOffice.Sample.Features.BoqImport;

namespace TechOffice.Sample.Tests;

/// <summary>Keeps /samples in the repository in sync with <see cref="SampleBoqFiles"/> (run the tests to regenerate them).</summary>
public class SampleFilesTests
{
    [Fact]
    public void Writes_the_sample_workbooks_to_the_repo_and_they_are_detected()
    {
        var dir = SamplesFolder();
        foreach (var (key, fileName) in SampleBoqFiles.FileNames)
        {
            var bytes = SampleBoqFiles.Build(key)!;
            if (dir is not null) File.WriteAllBytes(Path.Combine(dir, fileName), bytes);

            using var ms = new MemoryStream(bytes);
            Assert.Contains(WorkbookReader.Read(ms), s => HeaderDetector.Detect(s) is not null);
        }
    }

    [Fact]
    public void Unknown_sample_key_returns_null() => Assert.Null(SampleBoqFiles.Build("missing"));

    /// <summary>The repo's samples/ folder (next to backend/), or null when tests run elsewhere.</summary>
    private static string? SamplesFolder()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
            if (Directory.Exists(Path.Combine(d.FullName, "backend")) && Directory.Exists(Path.Combine(d.FullName, "samples")))
                return Path.Combine(d.FullName, "samples");
        return null;
    }
}

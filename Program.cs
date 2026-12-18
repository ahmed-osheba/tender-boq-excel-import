using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using TechOffice.Sample.Common;
using TechOffice.Sample.Data;
using TechOffice.Sample.Features.BoqImport;

var builder = WebApplication.CreateBuilder(args);

// SQL Server when a connection string is set, otherwise an in-memory store so the sample runs with zero setup.
var cs = builder.Configuration.GetConnectionString("Default");
builder.Services.AddDbContext<AppDbContext>(o =>
{
    if (string.IsNullOrWhiteSpace(cs)) o.UseInMemoryDatabase("techoffice-sample");
    else o.UseSqlServer(cs);
});

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<BoqImportService>();
builder.Services.AddProblemDetails();
builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? ["http://localhost:5173"])
    .AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
    await DbSeeder.SeedAsync(db);
}

app.UseExceptionHandler();
app.UseAppErrors();
app.UseCors();
app.MapControllers();
app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));

app.Run();

/// <summary>Exposed for the integration tests (WebApplicationFactory).</summary>
public partial class Program;

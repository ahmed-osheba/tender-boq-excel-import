using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechOffice.Sample.Data;

namespace TechOffice.Sample.Features.Lookups;

public sealed record TenderOption(Guid Id, string Code, string Name, string OwnerEntity);

[ApiController, Route("api/lookups")]
public sealed class LookupsController(AppDbContext db) : ControllerBase
{
    /// <summary>Tenders a BOQ can be imported into.</summary>
    [HttpGet("tenders")]
    public async Task<IReadOnlyList<TenderOption>> Tenders(CancellationToken ct) =>
        await db.Tenders.AsNoTracking().OrderBy(t => t.Code)
            .Select(t => new TenderOption(t.Id, t.Code, t.Name, t.OwnerEntity)).ToListAsync(ct);
}

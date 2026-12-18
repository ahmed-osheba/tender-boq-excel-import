using Microsoft.EntityFrameworkCore;
using TechOffice.Sample.Domain;

namespace TechOffice.Sample.Data;

/// <summary>Fictional demo data so the sample runs with zero setup.</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Tenders.AnyAsync()) return;

        db.Tenders.AddRange(
            new Tender { Code = "TND-2026-014", Name = "إنشاء مبنى خدمات إداري — المرحلة الأولى", OwnerEntity = "أمانة مدينة الواحة" },
            new Tender { Code = "TND-2026-021", Name = "تمديدات صحية وكهربائية لمجمع مدارس النخيل", OwnerEntity = "إدارة المرافق التعليمية بالواحة" },
            new Tender { Code = "TND-2026-033", Name = "صيانة وتأهيل مركز خدمات حي الربوة", OwnerEntity = "بلدية الربوة الفرعية" });

        await db.SaveChangesAsync();
    }
}

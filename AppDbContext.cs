using Microsoft.EntityFrameworkCore;
using TechOffice.Sample.Domain;

namespace TechOffice.Sample.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Tender> Tenders => Set<Tender>();
    public DbSet<BoqUpload> Uploads => Set<BoqUpload>();
    public DbSet<ImportedBoq> Imports => Set<ImportedBoq>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Tender>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(30);
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Name).HasMaxLength(250);
            e.Property(x => x.OwnerEntity).HasMaxLength(200);
        });
        b.Entity<BoqUpload>(e =>
        {
            e.Property(x => x.FileName).HasMaxLength(260);
        });
        b.Entity<ImportedBoq>(e =>
        {
            e.Property(x => x.FileName).HasMaxLength(260);
            e.Property(x => x.SheetName).HasMaxLength(100);
            e.HasOne(x => x.Tender).WithMany().HasForeignKey(x => x.TenderId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Lines).WithOne().HasForeignKey(l => l.ImportId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<BoqLine>(e =>
        {
            e.Property(x => x.ItemNo).HasMaxLength(40);
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.Unit).HasMaxLength(40);
            e.Property(x => x.Quantity).HasPrecision(18, 3);
            e.Property(x => x.Review).HasMaxLength(500);
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(10);
        });
    }
}

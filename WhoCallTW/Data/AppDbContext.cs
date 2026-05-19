using Microsoft.EntityFrameworkCore;
using WhoCallTW.Models;

namespace WhoCallTW.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<PhoneNumber> PhoneNumbers => Set<PhoneNumber>();
    public DbSet<Report>      Reports      => Set<Report>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<PhoneNumber>(e =>
        {
            e.ToTable("phone_numbers");
            e.HasKey(x => x.Id);
            e.Property(x => x.Phone).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.Phone).IsUnique();
            e.Property(x => x.RiskLevel).HasDefaultValue(0);
            e.Property(x => x.ReportCount).HasDefaultValue(0);
            e.Property(x => x.ScamCount).HasDefaultValue(0);
            e.Property(x => x.MarketingCount).HasDefaultValue(0);
            e.Property(x => x.HarassCount).HasDefaultValue(0);
            e.Property(x => x.SafeCount).HasDefaultValue(0);
            e.Property(x => x.Source).HasMaxLength(200);

            e.HasMany(x => x.Reports)
             .WithOne(r => r.PhoneNumber)
             .HasForeignKey(r => r.PhoneId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<Report>(e =>
        {
            e.ToTable("reports");
            e.HasKey(x => x.Id);
            e.Property(x => x.ReportType).HasMaxLength(20).IsRequired();
            e.Property(x => x.Description).HasMaxLength(500);
            e.Property(x => x.IpHash).HasMaxLength(64);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP(6)");
        });
    }
}

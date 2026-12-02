using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using QcFeed.Api.Entities;

namespace QcFeed.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<MasterUser> Users => Set<MasterUser>();
    public DbSet<FeedPerformance> FeedPerformances => Set<FeedPerformance>();

    // Kolom yang dihitung database: hanya dibaca, tidak pernah ditulis EF.
    static readonly HashSet<string> Computed = new()
    {
        nameof(PdiTest.PdiPct),
        nameof(WholeBagTest.Pct335), nameof(WholeBagTest.Pct200), nameof(WholeBagTest.Pct100), nameof(WholeBagTest.PctFines),
        nameof(LengthTest.TotalPelletCount),
        nameof(LengthTest.PctGLt1), nameof(LengthTest.PctG1to4), nameof(LengthTest.PctG4to6), nameof(LengthTest.PctG6to8),
        nameof(LengthTest.PctNLt1), nameof(LengthTest.PctN1to4), nameof(LengthTest.PctN4to6), nameof(LengthTest.PctN6to8),
    };

    // Nama kolom yang mengandung angka tidak bisa ditebak otomatis.
    static readonly Dictionary<string, string> Overrides = new()
    {
        ["Kg335"] = "kg_335", ["Kg200"] = "kg_200", ["Kg100"] = "kg_100",
        ["Pct335"] = "pct_335", ["Pct200"] = "pct_200", ["Pct100"] = "pct_100",
        ["GLt1"] = "g_lt1", ["G1to4"] = "g_1to4", ["G4to6"] = "g_4to6", ["G6to8"] = "g_6to8",
        ["NLt1"] = "n_lt1", ["N1to4"] = "n_1to4", ["N4to6"] = "n_4to6", ["N6to8"] = "n_6to8",
        ["PctGLt1"] = "pct_g_lt1", ["PctG1to4"] = "pct_g_1to4", ["PctG4to6"] = "pct_g_4to6", ["PctG6to8"] = "pct_g_6to8",
        ["PctNLt1"] = "pct_n_lt1", ["PctN1to4"] = "pct_n_1to4", ["PctN4to6"] = "pct_n_4to6", ["PctN6to8"] = "pct_n_6to8",
    };

    static string Snake(string n)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < n.Length; i++)
        {
            if (char.IsUpper(n[i]) && i > 0) sb.Append('_');
            sb.Append(char.ToLowerInvariant(n[i]));
        }
        return sb.ToString();
    }

    // Semua DateTime disimpan sebagai UTC dan dibaca kembali bertanda UTC (JSON berakhiran "Z").
    protected override void ConfigureConventions(ModelConfigurationBuilder cb)
    {
        cb.Properties<DateTime>().HaveConversion<UtcConverter>();
        cb.Properties<DateTime?>().HaveConversion<NullableUtcConverter>();
    }

    class UtcConverter() : ValueConverter<DateTime, DateTime>(
        v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    class NullableUtcConverter() : ValueConverter<DateTime?, DateTime?>(
        v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<MasterUser>(e =>
        {
            e.ToTable("master_user");
            e.HasKey(x => x.PicId);
            e.Property(x => x.DateJoined).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        b.Entity<FeedPerformance>(e =>
        {
            e.ToTable("feed_performance");
            e.HasKey(x => x.FeedPerformanceId);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasOne(x => x.Pic).WithMany().HasForeignKey(x => x.PicId);
            e.HasOne(x => x.Pdi).WithOne().HasForeignKey<PdiTest>(x => x.FeedPerformanceId);
            e.HasOne(x => x.WholeBag).WithOne().HasForeignKey<WholeBagTest>(x => x.FeedPerformanceId);
            e.HasOne(x => x.Hardness).WithOne().HasForeignKey<HardnessTest>(x => x.FeedPerformanceId);
            e.HasOne(x => x.Length).WithOne().HasForeignKey<LengthTest>(x => x.FeedPerformanceId);
        });

        b.Entity<PdiTest>(e => { e.ToTable("pdi_test"); e.HasKey(x => x.FeedPerformanceId); });
        b.Entity<WholeBagTest>(e => { e.ToTable("whole_bag_test"); e.HasKey(x => x.FeedPerformanceId); });
        b.Entity<LengthTest>(e => { e.ToTable("length_test"); e.HasKey(x => x.FeedPerformanceId); });
        b.Entity<HardnessTest>(e =>
        {
            e.ToTable("hardness_test");
            e.HasKey(x => x.FeedPerformanceId);
            e.HasMany(x => x.Readings).WithOne().HasForeignKey(x => x.FeedPerformanceId);
        });
        b.Entity<HardnessReading>(e =>
        {
            e.ToTable("hardness_reading");
            e.HasKey(x => new { x.FeedPerformanceId, x.RepNo });
        });

        foreach (var et in b.Model.GetEntityTypes())
            foreach (var p in et.GetProperties())
            {
                p.SetColumnName(Overrides.TryGetValue(p.Name, out var col) ? col : Snake(p.Name));
                if (p.ClrType == typeof(decimal)) { p.SetPrecision(8); p.SetScale(2); }
                if (Computed.Contains(p.Name))
                {
                    p.ValueGenerated = ValueGenerated.OnAddOrUpdate;
                    p.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);
                    p.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
                }
            }
    }
}

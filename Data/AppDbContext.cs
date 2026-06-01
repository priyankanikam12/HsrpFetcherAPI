using HsrpFetcher.Models;
using Microsoft.EntityFrameworkCore;

namespace HsrpFetcher.Data;

public partial class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public virtual DbSet<HsrpOrder> HsrpOrders { get; set; }
    public virtual DbSet<HsrpFetchLog> HsrpFetchLogs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<HsrpOrder>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();

            entity.HasIndex(e => e.DealerCode, "IX_HsrpOrders_DealerCode");
            entity.HasIndex(e => e.OrderCreationDate, "IX_HsrpOrders_OrderCreationDate");
            entity.HasIndex(e => new { e.ChassisNo, e.VehicleRegNo, e.OrderCreationDate }, "IX_HsrpOrders_Unique").IsUnique();

            entity.Property(e => e.ChassisNo).HasMaxLength(100).HasDefaultValue("");
            entity.Property(e => e.DealerCode).HasMaxLength(50).HasDefaultValue("");
            entity.Property(e => e.DealerName).HasMaxLength(200).HasDefaultValue("");
            entity.Property(e => e.VehicleRegNo).HasMaxLength(50).HasDefaultValue("");
            entity.Property(e => e.FetchedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.OrderCreationDate).HasColumnType("date");
        });

        modelBuilder.Entity<HsrpFetchLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();

            entity.HasIndex(e => e.FetchedAt, "IX_HsrpFetchLogs_FetchedAt").IsDescending();
            entity.Property(e => e.ErrorMessage).HasMaxLength(2000);
            entity.Property(e => e.FetchedAt).HasDefaultValueSql("(getutcdate())");
        });
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
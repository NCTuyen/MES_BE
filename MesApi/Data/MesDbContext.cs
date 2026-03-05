using Microsoft.EntityFrameworkCore;
using MesApi.Models;

namespace MesApi.Data;

public class MesDbContext : DbContext
{
    public MesDbContext(DbContextOptions<MesDbContext> options) : base(options) { }

    public DbSet<Line> Lines { get; set; }
    public DbSet<Shift> Shifts { get; set; }
    public DbSet<Product> Products { get; set; }
    public DbSet<WorkOrder> WorkOrders { get; set; }
    public DbSet<MaterialInput> MaterialInputs { get; set; }
    public DbSet<ProductionLog> ProductionLogs { get; set; }
    public DbSet<TraceHistory> TraceHistories { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ── LINE ──────────────────────────────────────────────────────────────
        modelBuilder.Entity<Line>(e =>
        {
            e.ToTable("Line");
            e.HasKey(x => x.LineId);
            e.Property(x => x.LineCode).IsRequired().HasMaxLength(50);
            e.Property(x => x.LineName).IsRequired().HasMaxLength(200);
            e.Property(x => x.Location).HasMaxLength(200);
            e.Property(x => x.Status).IsRequired().HasMaxLength(20).HasDefaultValue("Active");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");
            e.Property(x => x.UpdatedAt).HasDefaultValueSql("GETDATE()");
            e.HasIndex(x => x.LineCode).IsUnique();
        });

        // ── SHIFT ─────────────────────────────────────────────────────────────
        modelBuilder.Entity<Shift>(e =>
        {
            e.ToTable("Shift");
            e.HasKey(x => x.ShiftId);
            e.Property(x => x.ShiftCode).IsRequired().HasMaxLength(50);
            e.Property(x => x.ShiftName).IsRequired().HasMaxLength(100);
            e.HasIndex(x => x.ShiftCode).IsUnique();
        });

        // ── PRODUCT ───────────────────────────────────────────────────────────
        modelBuilder.Entity<Product>(e =>
        {
            e.ToTable("Product");
            e.HasKey(x => x.ProductId);
            e.Property(x => x.ProductCode).IsRequired().HasMaxLength(100);
            e.Property(x => x.ProductName).IsRequired().HasMaxLength(300);
            e.Property(x => x.Category).HasMaxLength(100);
            e.Property(x => x.Unit).IsRequired().HasMaxLength(20).HasDefaultValue("PCS");
            e.Property(x => x.StandardCycleTime).HasPrecision(10, 3);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");
            e.Property(x => x.UpdatedAt).HasDefaultValueSql("GETDATE()");
            e.HasIndex(x => x.ProductCode).IsUnique();
        });

        // ── WORK ORDER ────────────────────────────────────────────────────────
        modelBuilder.Entity<WorkOrder>(e =>
        {
            e.ToTable("WorkOrder");
            e.HasKey(x => x.WorkOrderId);
            e.Property(x => x.WONumber).IsRequired().HasMaxLength(100);
            e.Property(x => x.Status).IsRequired().HasMaxLength(30).HasDefaultValue("New");
            e.Property(x => x.PlannedQty).HasPrecision(18, 3);
            e.Property(x => x.ActualQty).HasPrecision(18, 3).HasDefaultValue(0m);
            e.Property(x => x.ScrapQty).HasPrecision(18, 3).HasDefaultValue(0m);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");
            e.Property(x => x.UpdatedAt).HasDefaultValueSql("GETDATE()");
            e.HasIndex(x => x.WONumber).IsUnique();

            // FK → Product
            e.HasOne(x => x.Product)
             .WithMany(p => p.WorkOrders)
             .HasForeignKey(x => x.ProductId)
             .OnDelete(DeleteBehavior.Restrict);

            // FK → Line
            e.HasOne(x => x.Line)
             .WithMany(l => l.WorkOrders)
             .HasForeignKey(x => x.LineId)
             .OnDelete(DeleteBehavior.Restrict);

            // FK → Shift (optional)
            e.HasOne(x => x.Shift)
             .WithMany(s => s.WorkOrders)
             .HasForeignKey(x => x.ShiftId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.SetNull);
        });

        // ── MATERIAL INPUT ────────────────────────────────────────────────────
        modelBuilder.Entity<MaterialInput>(e =>
        {
            e.ToTable("MaterialInput");
            e.HasKey(x => x.MaterialInputId);
            e.Property(x => x.MaterialCode).IsRequired().HasMaxLength(100);
            e.Property(x => x.MaterialName).IsRequired().HasMaxLength(300);
            e.Property(x => x.LotNumber).HasMaxLength(100);
            e.Property(x => x.BatchNumber).HasMaxLength(100);
            e.Property(x => x.Supplier).HasMaxLength(200);
            e.Property(x => x.Unit).HasMaxLength(20).HasDefaultValue("PCS");
            e.Property(x => x.PlannedQty).HasPrecision(18, 3);
            e.Property(x => x.ActualQty).HasPrecision(18, 3);
            e.Property(x => x.InputAt).HasDefaultValueSql("GETDATE()");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");

            // FK → WorkOrder (cascade delete)
            e.HasOne(x => x.WorkOrder)
             .WithMany(wo => wo.MaterialInputs)
             .HasForeignKey(x => x.WorkOrderId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(x => x.WorkOrderId);
            e.HasIndex(x => x.LotNumber);
            e.HasIndex(x => x.MaterialCode);
        });

        // ── PRODUCTION LOG ────────────────────────────────────────────────────
        modelBuilder.Entity<ProductionLog>(e =>
        {
            e.ToTable("ProductionLog");
            e.HasKey(x => x.ProductionLogId);
            e.Property(x => x.EventType).IsRequired().HasMaxLength(50);
            e.Property(x => x.GoodQty).HasPrecision(18, 3).HasDefaultValue(0m);
            e.Property(x => x.ScrapQty).HasPrecision(18, 3).HasDefaultValue(0m);
            e.Property(x => x.SerialNumber).HasMaxLength(200);
            e.Property(x => x.LogTime).HasDefaultValueSql("GETDATE()");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");

            // FK → WorkOrder (cascade delete)
            e.HasOne(x => x.WorkOrder)
             .WithMany(wo => wo.ProductionLogs)
             .HasForeignKey(x => x.WorkOrderId)
             .OnDelete(DeleteBehavior.Cascade);

            // FK → Line
            e.HasOne(x => x.Line)
             .WithMany(l => l.ProductionLogs)
             .HasForeignKey(x => x.LineId)
             .OnDelete(DeleteBehavior.Restrict);

            // FK → Shift (optional)
            e.HasOne(x => x.Shift)
             .WithMany(s => s.ProductionLogs)
             .HasForeignKey(x => x.ShiftId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.SetNull);

            e.HasIndex(x => x.WorkOrderId);
            e.HasIndex(x => x.LogTime);
            e.HasIndex(x => x.SerialNumber);
        });

        // ── TRACE HISTORY ─────────────────────────────────────────────────────
        modelBuilder.Entity<TraceHistory>(e =>
        {
            e.ToTable("TraceHistory");
            e.HasKey(x => x.TraceId);
            e.Property(x => x.TraceType).IsRequired().HasMaxLength(50);
            e.Property(x => x.SerialNumber).HasMaxLength(200);
            e.Property(x => x.LotNumber).HasMaxLength(100);
            e.Property(x => x.MaterialCode).HasMaxLength(100);
            e.Property(x => x.MaterialLotNumber).HasMaxLength(100);
            e.Property(x => x.OccurredAt).HasDefaultValueSql("GETDATE()");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");

            e.HasOne(x => x.WorkOrder)
             .WithMany(wo => wo.TraceHistories)
             .HasForeignKey(x => x.WorkOrderId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.ProductionLog)
             .WithMany(pl => pl.TraceHistories)
             .HasForeignKey(x => x.ProductionLogId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.NoAction);

            e.HasOne(x => x.MaterialInput)
             .WithMany(mi => mi.TraceHistories)
             .HasForeignKey(x => x.MaterialInputId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.NoAction);

            e.HasIndex(x => x.WorkOrderId);
            e.HasIndex(x => x.SerialNumber);
            e.HasIndex(x => x.LotNumber);
            e.HasIndex(x => x.MaterialLotNumber);
        });
    }
}

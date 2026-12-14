using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RestoManager.Models;

namespace RestoManager.Data;

public class ApplicationDbContext : IdentityDbContext<User>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Category> Categories { get; set; } = null!;
    public DbSet<Dish> Dishes { get; set; } = null!;
    public DbSet<RestaurantTable> RestaurantTables { get; set; } = null!;
    public DbSet<Order> Orders { get; set; } = null!;
    public DbSet<OrderDetail> OrderDetails { get; set; } = null!;
    public DbSet<Invoice> Invoices { get; set; } = null!;
    public DbSet<Payment> Payments { get; set; } = null!;
    public DbSet<PromoCode> PromoCodes { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<User>(entity =>
        {
            entity.Property(u => u.FullName).HasMaxLength(120).IsRequired();
            entity.Property(u => u.Role).HasMaxLength(50).IsRequired();
            entity.Property(u => u.IsActive).HasDefaultValue(true);
        });

        builder.Entity<Category>(entity =>
        {
            entity.Property(c => c.Name).HasMaxLength(100).IsRequired();
            entity.Property(c => c.Description).HasMaxLength(500);
            entity.HasIndex(c => c.Name).IsUnique();
        });

        builder.Entity<Dish>(entity =>
        {
            entity.Property(d => d.Name).HasMaxLength(150).IsRequired();
            entity.Property(d => d.Description).HasMaxLength(1000);
            entity.Property(d => d.Price).HasColumnType("decimal(10,2)").IsRequired();
            entity.Property(d => d.ImageUrl).HasMaxLength(500);
            entity.Property(d => d.IsAvailable).HasDefaultValue(true);
            entity.Property(d => d.StockQuantity).HasDefaultValue(12);

            entity.HasOne(d => d.Category)
                .WithMany(c => c.Dishes)
                .HasForeignKey(d => d.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<RestaurantTable>(entity =>
        {
            entity.HasIndex(t => t.TableNumber).IsUnique();
            entity.Property(t => t.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();
        });

        builder.Entity<Order>(entity =>
        {
            entity.Property(o => o.Total).HasPrecision(18, 2);
            entity.Property(o => o.Discount).HasPrecision(18, 2);
            entity.Property(o => o.TaxRate).HasPrecision(18, 4);
            entity.Property(o => o.TaxAmount).HasPrecision(18, 2);
            entity.Property(o => o.UpdatedAt).HasDefaultValueSql("GETDATE()");

            entity.HasOne(o => o.User)
                .WithMany()
                .HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(o => o.Table)
                .WithMany()
                .HasForeignKey(o => o.RestaurantTableId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<OrderDetail>(entity =>
        {
            entity.Property(d => d.UnitPrice).HasPrecision(18, 2);
            entity.HasOne(d => d.Order)
                .WithMany(o => o.Details)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(d => d.Dish)
                .WithMany()
                .HasForeignKey(d => d.DishId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Invoice>(entity =>
        {
            entity.Property(i => i.TotalAmount).HasPrecision(18, 2);
            entity.Property(i => i.Discount).HasPrecision(18, 2);
            entity.Property(i => i.FinalAmount).HasPrecision(18, 2);
            entity.Property(i => i.TaxRate).HasPrecision(18, 4);
            entity.Property(i => i.TaxAmount).HasPrecision(18, 2);
            entity.HasIndex(i => i.OrderId).IsUnique();
            entity.HasIndex(i => i.InvoiceNumber).IsUnique();
            entity.HasOne(i => i.Order)
                .WithOne(o => o.Invoice)
                .HasForeignKey<Invoice>(i => i.OrderId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Payment>(entity =>
        {
            entity.Property(p => p.Amount).HasPrecision(18, 2);
            entity.Property(p => p.TenderedAmount).HasPrecision(18, 2);
            entity.HasOne(p => p.Invoice)
                .WithMany(i => i.Payments)
                .HasForeignKey(p => p.InvoiceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PromoCode>(entity =>
        {
            entity.Property(p => p.Percent).HasPrecision(5, 2);
            entity.HasIndex(p => p.Code).IsUnique();
        });
    }
}

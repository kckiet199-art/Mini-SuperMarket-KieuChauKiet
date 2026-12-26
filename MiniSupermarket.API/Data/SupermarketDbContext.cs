using Microsoft.EntityFrameworkCore;
using MiniSupermarket.API.Models;

namespace MiniSupermarket.API.Data;

public class SupermarketDbContext(
    DbContextOptions<SupermarketDbContext> options)
    : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<UserAccount> Users => Set<UserAccount>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // DANH MỤC
        modelBuilder.Entity<Category>()
            .ToTable("Categories", "dbo");

        // KHÁCH HÀNG
        var customers = modelBuilder.Entity<Customer>();

        customers.ToTable("Customers", "dbo");

        customers.HasIndex(c => c.PhoneNumber)
            .IsUnique();

        customers.Property(c => c.RewardPoints)
            .HasDefaultValue(0);

        customers.Property(c => c.MembershipRank)
            .HasDefaultValue("Chuẩn");

        // SẢN PHẨM
        var products = modelBuilder.Entity<Product>();

        products.ToTable("Products", "dbo");

        products.HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        products.Property(p => p.Price)
            .HasPrecision(18, 2);

        // TÀI KHOẢN
        var users = modelBuilder.Entity<UserAccount>();

        users.ToTable("Users", "dbo");

        users.HasKey(u => u.Id);

        users.HasIndex(u => u.Username)
            .IsUnique();

        users.Property(u => u.Username)
            .HasMaxLength(50)
            .IsRequired();

        users.Property(u => u.PasswordHash)
            .HasMaxLength(255)
            .IsRequired();

        users.Property(u => u.FullName)
            .HasMaxLength(100)
            .IsRequired();

        users.Property(u => u.Role)
            .HasMaxLength(20)
            .IsRequired();

        users.Property(u => u.IsActive)
            .HasDefaultValue(true);
    }
}
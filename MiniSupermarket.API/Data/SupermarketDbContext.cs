using Microsoft.EntityFrameworkCore;
using MiniSupermarket.API.Models;

namespace MiniSupermarket.API.Data;

public class SupermarketDbContext(DbContextOptions<SupermarketDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();
    public DbSet<SalesOrderItem> SalesOrderItems => Set<SalesOrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var users = modelBuilder.Entity<UserAccount>();
        users.HasIndex(user => user.Username).IsUnique();
        users.HasData(DemoAccounts.Create());

        modelBuilder.Entity<Product>().HasIndex(product => product.Barcode).IsUnique();
        modelBuilder.Entity<SalesOrder>().HasMany(order => order.Items).WithOne(item => item.SalesOrder)
            .HasForeignKey(item => item.SalesOrderId).OnDelete(DeleteBehavior.Cascade);

        var customers = modelBuilder.Entity<Customer>();
        customers.HasIndex(c => c.PhoneNumber).IsUnique();
        customers.Property(c => c.RewardPoints).HasDefaultValue(0);
        customers.Property(c => c.MembershipRank).HasDefaultValue("Chuẩn");
        customers.HasData(
            new Customer { CustomerId = 1, FullName = "Nguyễn Văn A", PhoneNumber = "0901122334", MembershipRank = "Vàng", RewardPoints = 150 },
            new Customer { CustomerId = 2, FullName = "Trần Thị B", PhoneNumber = "0918877665", MembershipRank = "Bạc", RewardPoints = 50 },
            new Customer { CustomerId = 3, FullName = "Lê Văn C", PhoneNumber = "0983344556", MembershipRank = "Chuẩn", RewardPoints = 10 });

        modelBuilder.Entity<Product>().HasOne(p => p.Category).WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Category>().HasData(
            new Category { CategoryId = 1, CategoryName = "Bánh kem", Description = "Bánh kem dâu, bánh kem sô-cô-la" },
            new Category { CategoryId = 2, CategoryName = "Bánh mì ngọt", Description = "Bánh mì bơ sữa, bánh mì nho" },
            new Category { CategoryId = 3, CategoryName = "Bánh quy", Description = "Bánh quy bơ, bánh quy hạnh nhân" },
            new Category { CategoryId = 4, CategoryName = "Nước ép nguyên chất", Description = "Nước ép cam, nước ép ổi" },
            new Category { CategoryId = 5, CategoryName = "Nước ép phối trộn", Description = "Nước ép thơm táo, nước ép cà rốt cam" });
    }
}

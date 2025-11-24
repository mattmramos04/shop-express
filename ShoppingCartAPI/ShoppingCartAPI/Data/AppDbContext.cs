using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ShoppingCartAPI.Models;

namespace ShoppingCartAPI.Data;
// ✅ Inherit from IdentityDbContext<ApplicationUser>
public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    // ✅ Application Tables
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<ShoppingCartItem> ShoppingCartItems => Set<ShoppingCartItem>();
    public DbSet<ProductReview> ProductReviews => Set<ProductReview>();
    public DbSet<Payment> Payments => Set<Payment>();


    // ✅ Optional: override OnModelCreating to customize schema
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Example: set decimal precision globally
        builder.Entity<Product>()
            .Property(p => p.Price)
            .HasPrecision(18, 2);

        // Example: optional custom table name
        // builder.Entity<ApplicationUser>().ToTable("Users");

        builder.Entity<Product>().HasData(
        new Product { Id = 1, Name = "Laptop", Description = "15-inch 16GB RAM", Price = 999.99m, Quantity = 5 },
        new Product { Id = 2, Name = "Hoodie", Description = "Soft fleece hoodie", Price = 39.99m, Quantity = 20 },
        new Product { Id = 3, Name = "Mug", Description = "Ceramic coffee mug", Price = 9.99m, Quantity = 100 },
        new Product { Id = 4, Name = "Cap", Description = "Adjustable unisex cap", Price = 12.49m, Quantity = 50 }
        );
    }
}

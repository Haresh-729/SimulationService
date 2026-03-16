using SimulationService.Models;

namespace SimulationService.Data;

/// <summary>
/// In-memory data store with seeded data — no DB required for simulation.
/// </summary>
public class DataStore
{
    public List<User> Users { get; } = new();
    public List<Category> Categories { get; } = new();
    public List<Product> Products { get; } = new();
    public List<Order> Orders { get; } = new();

    public DataStore()
    {
        Seed();
    }

    private void Seed()
    {
        // ── Users ──────────────────────────────────────────────────────────
        var adminId = Guid.NewGuid();
        var userId1 = Guid.NewGuid();
        var userId2 = Guid.NewGuid();

        Users.AddRange(new[]
        {
            new User { Id = adminId,  Username = "admin",  PasswordHash = BCryptHash("admin123"),  Email = "admin@sim.local",  Role = "admin"  },
            new User { Id = userId1, Username = "alice",  PasswordHash = BCryptHash("alice123"),  Email = "alice@sim.local",  Role = "user"   },
            new User { Id = userId2, Username = "bob",    PasswordHash = BCryptHash("bob123"),    Email = "bob@sim.local",    Role = "user"   },
        });

        // ── Categories ────────────────────────────────────────────────────
        var catElec   = new Category { Id = Guid.NewGuid(), Name = "Electronics",  Description = "Electronic devices and accessories" };
        var catCloth  = new Category { Id = Guid.NewGuid(), Name = "Clothing",     Description = "Apparel and fashion items" };
        var catBooks  = new Category { Id = Guid.NewGuid(), Name = "Books",        Description = "Physical and digital books" };
        var catHome   = new Category { Id = Guid.NewGuid(), Name = "Home & Garden",Description = "Home decor and garden tools" };

        Categories.AddRange(new[] { catElec, catCloth, catBooks, catHome });

        // ── Products ──────────────────────────────────────────────────────
        Products.AddRange(new[]
        {
            new Product { Name = "Laptop Pro 15",      Description = "High-performance laptop",   Price = 1299.99m, Stock = 15, CategoryId = catElec.Id,  Sku = "LAP-001" },
            new Product { Name = "Wireless Headphones",Description = "Noise-cancelling BT headphones", Price = 199.99m, Stock = 40, CategoryId = catElec.Id,  Sku = "AUD-001" },
            new Product { Name = "USB-C Hub 7-in-1",   Description = "Multiport adapter",         Price = 49.99m,  Stock = 100, CategoryId = catElec.Id,  Sku = "ACC-001" },
            new Product { Name = "Running Jacket",     Description = "Lightweight wind-resistant", Price = 89.99m,  Stock = 60,  CategoryId = catCloth.Id, Sku = "CLT-001" },
            new Product { Name = "Slim Chinos",        Description = "Casual slim-fit trousers",  Price = 59.99m,  Stock = 80,  CategoryId = catCloth.Id, Sku = "CLT-002" },
            new Product { Name = "Clean Code",         Description = "By Robert C. Martin",        Price = 34.99m,  Stock = 200, CategoryId = catBooks.Id, Sku = "BOK-001" },
            new Product { Name = "The Pragmatic Programmer", Description = "By Hunt & Thomas",     Price = 39.99m,  Stock = 150, CategoryId = catBooks.Id, Sku = "BOK-002" },
            new Product { Name = "Desk Plant Kit",     Description = "Mini succulent set",         Price = 24.99m,  Stock = 75,  CategoryId = catHome.Id,  Sku = "HOM-001" },
        });

        // ── Orders ────────────────────────────────────────────────────────
        Orders.AddRange(new[]
        {
            new Order
            {
                UserId = userId1, CustomerName = "Alice", ShippingAddress = "123 Main St, NYC",
                Status = OrderStatus.Delivered,
                Items = new List<OrderItem>
                {
                    new() { ProductId = Products[0].Id, ProductName = Products[0].Name, Quantity = 1, UnitPrice = Products[0].Price },
                    new() { ProductId = Products[2].Id, ProductName = Products[2].Name, Quantity = 2, UnitPrice = Products[2].Price },
                }
            },
            new Order
            {
                UserId = userId2, CustomerName = "Bob", ShippingAddress = "456 Oak Ave, LA",
                Status = OrderStatus.Shipped,
                Items = new List<OrderItem>
                {
                    new() { ProductId = Products[5].Id, ProductName = Products[5].Name, Quantity = 2, UnitPrice = Products[5].Price },
                }
            },
        });
    }

    private static string BCryptHash(string password)
    {
        // Simple deterministic hash for simulation (not production-safe)
        return Convert.ToBase64String(
            System.Text.Encoding.UTF8.GetBytes($"SIMHASH:{password}"));
    }

    public bool VerifyPassword(string password, string hash)
    {
        return hash == Convert.ToBase64String(
            System.Text.Encoding.UTF8.GetBytes($"SIMHASH:{password}"));
    }
}

namespace SimulationService.Models;

// ─── Auth ───────────────────────────────────────────────────────────────────

public record LoginRequest(string Username, string Password);
public record RegisterRequest(string Username, string Password, string Email, string Role = "user");
public record AuthResponse(string Token, string Username, string Role, DateTime ExpiresAt);

// ─── User ────────────────────────────────────────────────────────────────────

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = "user";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;
}

public record UserDto(Guid Id, string Username, string Email, string Role, DateTime CreatedAt, bool IsActive);
public record UpdateUserRequest(string Email, bool IsActive);

// ─── Category ────────────────────────────────────────────────────────────────

public class Category
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public record CreateCategoryRequest(string Name, string Description);
public record UpdateCategoryRequest(string Name, string Description);

// ─── Product ─────────────────────────────────────────────────────────────────

public class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public Guid CategoryId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public record CreateProductRequest(string Name, string Description, decimal Price, int Stock, Guid CategoryId, string Sku);
public record UpdateProductRequest(string Name, string Description, decimal Price, int Stock, bool IsActive);

// ─── Order ───────────────────────────────────────────────────────────────────

public enum OrderStatus { Pending, Confirmed, Shipped, Delivered, Cancelled }

public class OrderItem
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Total => Quantity * UnitPrice;
}

public class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public List<OrderItem> Items { get; set; } = new();
    public decimal TotalAmount => Items.Sum(i => i.Total);
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public string ShippingAddress { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public record OrderItemRequest(Guid ProductId, int Quantity);
public record CreateOrderRequest(string ShippingAddress, List<OrderItemRequest> Items);
public record UpdateOrderStatusRequest(OrderStatus Status);

// ─── Common ──────────────────────────────────────────────────────────────────

public record ApiResponse<T>(bool Success, string Message, T? Data, int StatusCode = 200);
public record PaginatedResponse<T>(bool Success, string Message, IEnumerable<T> Data, int Page, int PageSize, int Total);

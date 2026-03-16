using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimulationService.Data;
using SimulationService.Models;

namespace SimulationService.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly DataStore _store;

    public OrdersController(DataStore store) => _store = store;

    // GET /api/orders?page=1&pageSize=10
    [HttpGet]
    [Authorize(Roles = "admin")]
    [ProducesResponseType(typeof(PaginatedResponse<Order>), 200)]
    public IActionResult GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] OrderStatus? status = null)
    {
        var query = _store.Orders.AsQueryable();

        if (status.HasValue)
            query = query.Where(o => o.Status == status.Value);

        var total   = query.Count();
        var results = query
            .OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return Ok(new PaginatedResponse<Order>(true, "Orders retrieved", results, page, pageSize, total));
    }

    // GET /api/orders/my
    [HttpGet("my")]
    [ProducesResponseType(typeof(ApiResponse<List<Order>>), 200)]
    public IActionResult GetMyOrders()
    {
        var userId = GetCurrentUserId();
        var orders = _store.Orders
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .ToList();

        return Ok(new ApiResponse<List<Order>>(true, "Your orders", orders));
    }

    // GET /api/orders/{id}
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<Order>), 200)]
    [ProducesResponseType(404)]
    public IActionResult GetById(Guid id)
    {
        var userId  = GetCurrentUserId();
        var isAdmin = User.IsInRole("admin");

        var order = _store.Orders.FirstOrDefault(o =>
            o.Id == id && (isAdmin || o.UserId == userId));

        if (order is null)
            return NotFound(new ApiResponse<object>(false, "Order not found", null, 404));

        return Ok(new ApiResponse<Order>(true, "Order retrieved", order));
    }

    // POST /api/orders
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<Order>), 201)]
    [ProducesResponseType(400)]
    public IActionResult Create([FromBody] CreateOrderRequest req)
    {
        var userId = GetCurrentUserId();
        var user   = _store.Users.FirstOrDefault(u => u.Id == userId);

        var items = new List<OrderItem>();

        foreach (var item in req.Items)
        {
            var product = _store.Products.FirstOrDefault(p => p.Id == item.ProductId && p.IsActive);
            if (product is null)
                return BadRequest(new ApiResponse<object>(false, $"Product {item.ProductId} not found", null, 400));

            if (product.Stock < item.Quantity)
                return BadRequest(new ApiResponse<object>(false, $"Insufficient stock for '{product.Name}'", null, 400));

            items.Add(new OrderItem
            {
                ProductId   = product.Id,
                ProductName = product.Name,
                Quantity    = item.Quantity,
                UnitPrice   = product.Price,
            });

            product.Stock -= item.Quantity;
        }

        var order = new Order
        {
            UserId          = userId,
            CustomerName    = user?.Username ?? "Guest",
            ShippingAddress = req.ShippingAddress,
            Items           = items,
        };

        _store.Orders.Add(order);

        return CreatedAtAction(nameof(GetById), new { id = order.Id },
            new ApiResponse<Order>(true, "Order placed", order, 201));
    }

    // PATCH /api/orders/{id}/status
    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "admin")]
    [ProducesResponseType(typeof(ApiResponse<Order>), 200)]
    [ProducesResponseType(404)]
    public IActionResult UpdateStatus(Guid id, [FromBody] UpdateOrderStatusRequest req)
    {
        var order = _store.Orders.FirstOrDefault(o => o.Id == id);
        if (order is null)
            return NotFound(new ApiResponse<object>(false, "Order not found", null, 404));

        order.Status    = req.Status;
        order.UpdatedAt = DateTime.UtcNow;

        return Ok(new ApiResponse<Order>(true, "Order status updated", order));
    }

    // DELETE /api/orders/{id}  (cancel)
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public IActionResult Cancel(Guid id)
    {
        var userId  = GetCurrentUserId();
        var isAdmin = User.IsInRole("admin");

        var order = _store.Orders.FirstOrDefault(o =>
            o.Id == id && (isAdmin || o.UserId == userId));

        if (order is null)
            return NotFound(new ApiResponse<object>(false, "Order not found", null, 404));

        if (order.Status is OrderStatus.Shipped or OrderStatus.Delivered)
            return BadRequest(new ApiResponse<object>(false, "Cannot cancel an order that is shipped or delivered", null, 400));

        // Restore stock
        foreach (var item in order.Items)
        {
            var product = _store.Products.FirstOrDefault(p => p.Id == item.ProductId);
            if (product is not null) product.Stock += item.Quantity;
        }

        order.Status    = OrderStatus.Cancelled;
        order.UpdatedAt = DateTime.UtcNow;

        return Ok(new ApiResponse<Order>(true, "Order cancelled", order));
    }

    private Guid GetCurrentUserId()
    {
        var raw = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
               ?? User.FindFirst("sub")?.Value;
        return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
    }
}

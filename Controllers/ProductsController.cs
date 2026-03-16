using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimulationService.Data;
using SimulationService.Models;

namespace SimulationService.Controllers;

[ApiController]
[Route("api/products")]
[Authorize]
public class ProductsController : ControllerBase
{
    private readonly DataStore _store;

    public ProductsController(DataStore store) => _store = store;

    // GET /api/products?page=1&pageSize=10&search=
    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResponse<Product>), 200)]
    public IActionResult GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] Guid? categoryId = null,
        [FromQuery] bool activeOnly = true)
    {
        var query = _store.Products.AsQueryable();

        if (activeOnly)
            query = query.Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p =>
                p.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                p.Sku.Contains(search, StringComparison.OrdinalIgnoreCase));

        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId.Value);

        var total   = query.Count();
        var results = query.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return Ok(new PaginatedResponse<Product>(true, "Products retrieved", results, page, pageSize, total));
    }

    // GET /api/products/{id}
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<Product>), 200)]
    [ProducesResponseType(404)]
    public IActionResult GetById(Guid id)
    {
        var product = _store.Products.FirstOrDefault(p => p.Id == id);
        if (product is null)
            return NotFound(new ApiResponse<object>(false, "Product not found", null, 404));

        return Ok(new ApiResponse<Product>(true, "Product retrieved", product));
    }

    // POST /api/products
    [HttpPost]
    [Authorize(Roles = "admin")]
    [ProducesResponseType(typeof(ApiResponse<Product>), 201)]
    public IActionResult Create([FromBody] CreateProductRequest req)
    {
        if (!_store.Categories.Any(c => c.Id == req.CategoryId))
            return BadRequest(new ApiResponse<object>(false, "Category not found", null, 400));

        if (_store.Products.Any(p => p.Sku == req.Sku))
            return Conflict(new ApiResponse<object>(false, "SKU already exists", null, 409));

        var product = new Product
        {
            Name        = req.Name,
            Description = req.Description,
            Price       = req.Price,
            Stock       = req.Stock,
            CategoryId  = req.CategoryId,
            Sku         = req.Sku,
        };

        _store.Products.Add(product);
        return CreatedAtAction(nameof(GetById), new { id = product.Id },
            new ApiResponse<Product>(true, "Product created", product, 201));
    }

    // PUT /api/products/{id}
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "admin")]
    [ProducesResponseType(typeof(ApiResponse<Product>), 200)]
    [ProducesResponseType(404)]
    public IActionResult Update(Guid id, [FromBody] UpdateProductRequest req)
    {
        var product = _store.Products.FirstOrDefault(p => p.Id == id);
        if (product is null)
            return NotFound(new ApiResponse<object>(false, "Product not found", null, 404));

        product.Name        = req.Name;
        product.Description = req.Description;
        product.Price       = req.Price;
        product.Stock       = req.Stock;
        product.IsActive    = req.IsActive;
        product.UpdatedAt   = DateTime.UtcNow;

        return Ok(new ApiResponse<Product>(true, "Product updated", product));
    }

    // DELETE /api/products/{id}
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "admin")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    public IActionResult Delete(Guid id)
    {
        var product = _store.Products.FirstOrDefault(p => p.Id == id);
        if (product is null)
            return NotFound(new ApiResponse<object>(false, "Product not found", null, 404));

        // Soft delete
        product.IsActive  = false;
        product.UpdatedAt = DateTime.UtcNow;

        return NoContent();
    }

    // GET /api/products/{id}/stock
    [HttpGet("{id:guid}/stock")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public IActionResult GetStock(Guid id)
    {
        var product = _store.Products.FirstOrDefault(p => p.Id == id);
        if (product is null)
            return NotFound(new ApiResponse<object>(false, "Product not found", null, 404));

        return Ok(new ApiResponse<object>(true, "Stock level", new { product.Id, product.Name, product.Stock }));
    }
}

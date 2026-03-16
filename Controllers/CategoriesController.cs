using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimulationService.Data;
using SimulationService.Models;

namespace SimulationService.Controllers;

[ApiController]
[Route("api/categories")]
[Authorize]
public class CategoriesController : ControllerBase
{
    private readonly DataStore _store;

    public CategoriesController(DataStore store) => _store = store;

    // GET /api/categories
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<Category>>), 200)]
    public IActionResult GetAll()
    {
        return Ok(new ApiResponse<List<Category>>(true, "Categories retrieved", _store.Categories));
    }

    // GET /api/categories/{id}
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<Category>), 200)]
    [ProducesResponseType(404)]
    public IActionResult GetById(Guid id)
    {
        var category = _store.Categories.FirstOrDefault(c => c.Id == id);
        if (category is null)
            return NotFound(new ApiResponse<object>(false, "Category not found", null, 404));

        return Ok(new ApiResponse<Category>(true, "Category retrieved", category));
    }

    // GET /api/categories/{id}/products
    [HttpGet("{id:guid}/products")]
    [ProducesResponseType(typeof(ApiResponse<List<Product>>), 200)]
    [ProducesResponseType(404)]
    public IActionResult GetProducts(Guid id)
    {
        if (!_store.Categories.Any(c => c.Id == id))
            return NotFound(new ApiResponse<object>(false, "Category not found", null, 404));

        var products = _store.Products.Where(p => p.CategoryId == id && p.IsActive).ToList();
        return Ok(new ApiResponse<List<Product>>(true, "Products in category", products));
    }

    // POST /api/categories
    [HttpPost]
    [Authorize(Roles = "admin")]
    [ProducesResponseType(typeof(ApiResponse<Category>), 201)]
    public IActionResult Create([FromBody] CreateCategoryRequest req)
    {
        if (_store.Categories.Any(c => c.Name.Equals(req.Name, StringComparison.OrdinalIgnoreCase)))
            return Conflict(new ApiResponse<object>(false, "Category name already exists", null, 409));

        var category = new Category { Name = req.Name, Description = req.Description };
        _store.Categories.Add(category);

        return CreatedAtAction(nameof(GetById), new { id = category.Id },
            new ApiResponse<Category>(true, "Category created", category, 201));
    }

    // PUT /api/categories/{id}
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "admin")]
    [ProducesResponseType(typeof(ApiResponse<Category>), 200)]
    [ProducesResponseType(404)]
    public IActionResult Update(Guid id, [FromBody] UpdateCategoryRequest req)
    {
        var category = _store.Categories.FirstOrDefault(c => c.Id == id);
        if (category is null)
            return NotFound(new ApiResponse<object>(false, "Category not found", null, 404));

        category.Name        = req.Name;
        category.Description = req.Description;

        return Ok(new ApiResponse<Category>(true, "Category updated", category));
    }

    // DELETE /api/categories/{id}
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "admin")]
    [ProducesResponseType(204)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public IActionResult Delete(Guid id)
    {
        var category = _store.Categories.FirstOrDefault(c => c.Id == id);
        if (category is null)
            return NotFound(new ApiResponse<object>(false, "Category not found", null, 404));

        if (_store.Products.Any(p => p.CategoryId == id && p.IsActive))
            return BadRequest(new ApiResponse<object>(false, "Cannot delete category with active products", null, 400));

        _store.Categories.Remove(category);
        return NoContent();
    }
}

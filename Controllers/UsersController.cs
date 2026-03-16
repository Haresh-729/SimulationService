using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimulationService.Data;
using SimulationService.Models;

namespace SimulationService.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "admin")]
public class UsersController : ControllerBase
{
    private readonly DataStore _store;

    public UsersController(DataStore store) => _store = store;

    // GET /api/users
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<UserDto>>), 200)]
    public IActionResult GetAll([FromQuery] bool activeOnly = false)
    {
        var query = _store.Users.AsQueryable();
        if (activeOnly) query = query.Where(u => u.IsActive);

        var dtos = query.Select(u => new UserDto(u.Id, u.Username, u.Email, u.Role, u.CreatedAt, u.IsActive)).ToList();
        return Ok(new ApiResponse<List<UserDto>>(true, "Users retrieved", dtos));
    }

    // GET /api/users/{id}
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), 200)]
    [ProducesResponseType(404)]
    public IActionResult GetById(Guid id)
    {
        var user = _store.Users.FirstOrDefault(u => u.Id == id);
        if (user is null)
            return NotFound(new ApiResponse<object>(false, "User not found", null, 404));

        return Ok(new ApiResponse<UserDto>(true, "User retrieved",
            new UserDto(user.Id, user.Username, user.Email, user.Role, user.CreatedAt, user.IsActive)));
    }

    // PUT /api/users/{id}
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), 200)]
    [ProducesResponseType(404)]
    public IActionResult Update(Guid id, [FromBody] UpdateUserRequest req)
    {
        var user = _store.Users.FirstOrDefault(u => u.Id == id);
        if (user is null)
            return NotFound(new ApiResponse<object>(false, "User not found", null, 404));

        user.Email    = req.Email;
        user.IsActive = req.IsActive;

        return Ok(new ApiResponse<UserDto>(true, "User updated",
            new UserDto(user.Id, user.Username, user.Email, user.Role, user.CreatedAt, user.IsActive)));
    }

    // DELETE /api/users/{id}
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    public IActionResult Delete(Guid id)
    {
        var user = _store.Users.FirstOrDefault(u => u.Id == id);
        if (user is null)
            return NotFound(new ApiResponse<object>(false, "User not found", null, 404));

        user.IsActive = false;
        return NoContent();
    }
}

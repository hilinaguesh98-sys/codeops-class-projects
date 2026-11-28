using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

/// <summary>Provides access to the authenticated user's account.</summary>
[ApiController]
[Authorize]
[Route("api/v1/users")]
[Tags("Users")]
public sealed class UsersController : ControllerBase
{
    private readonly UserStore _users;

    public UsersController(UserStore users) => _users = users;

    /// <summary>Gets the current user's public account details.</summary>
    /// <response code="200">Returns the account details.</response>
    /// <response code="401">A valid access token is required.</response>
    /// <response code="403">The requested account is not owned by the caller.</response>
    /// <response code="404">The account does not exist.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<UserResponse> GetById(Guid id)
    {
        if (!_users.TryGetById(id, out var user) || user is null)
        {
            return NotFound(ApiProblem.Create(
                StatusCodes.Status404NotFound,
                "USER_NOT_FOUND",
                "User not found",
                "No account exists with this identifier.",
                HttpContext.Request.Path));
        }

        if (!string.Equals(
            User.FindFirst("sub")?.Value,
            user.Id.ToString(),
            StringComparison.Ordinal))
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                ApiProblem.Create(
                    StatusCodes.Status403Forbidden,
                    "FORBIDDEN",
                    "Access denied",
                    "The authenticated user cannot access this account.",
                    HttpContext.Request.Path));
        }

        return Ok(new UserResponse(
            user.Id,
            user.Name,
            user.EthiopianMobileNumber,
            user.Role));
    }
}

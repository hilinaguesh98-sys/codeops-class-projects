using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(AuthService service) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public ActionResult<AuthResponse> Register([FromBody] RegisterRequest request)
    {
        var response = service.Register(request);
        return response is null
            ? Conflict(new Error("MOBILE_EXISTS", "A user with this mobile number already exists."))
            : StatusCode(StatusCodes.Status201Created, response);
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<AuthResponse> Login([FromBody] LoginRequest request)
    {
        var response = service.Login(request);
        return response is null ? Unauthorized(new Error("INVALID_CREDENTIALS", "Mobile or password is invalid.")) : Ok(response);
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public ActionResult<AuthResponse> Refresh([FromBody] RefreshRequest request)
    {
        var response = service.Refresh(request);
        return response is null ? Unauthorized(new Error("INVALID_REFRESH_TOKEN", "Refresh token is invalid or expired.")) : Ok(response);
    }

    [Authorize]
    [HttpPost("refresh/revoke")]
    public IActionResult Revoke([FromBody] RefreshRequest request) =>
        service.Revoke(request.RefreshToken) ? NoContent() : NotFound();
}

using System.Security.Claims;
using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

/// <summary>Registers users and manages access and refresh tokens.</summary>
[ApiController]
[Authorize]
[Route("api/v1/auth")]
[Tags("Authentication")]
public sealed class AuthController : ControllerBase
{
    private readonly AuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(AuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    /// <summary>Creates a customer account.</summary>
    /// <response code="201">The account was created.</response>
    /// <response code="400">The registration details are invalid.</response>
    /// <response code="409">The mobile number is already registered.</response>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public ActionResult<UserResponse> Register(RegisterRequest request)
    {
        if (!_authService.TryRegister(request, out var user) || user is null)
        {
            return Conflict(ApiProblem.Create(
                StatusCodes.Status409Conflict,
                "ACCOUNT_ALREADY_EXISTS",
                "Account already exists",
                "An account with this mobile number already exists.",
                HttpContext.Request.Path));
        }

        return CreatedAtAction(
            nameof(UsersController.GetById),
            "Users",
            new { id = user.Id },
            user);
    }

    /// <summary>Authenticates a user and returns an access/refresh token pair.</summary>
    /// <response code="200">The token pair was created.</response>
    /// <response code="400">The login details are invalid.</response>
    /// <response code="401">The credentials are incorrect.</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TokenPairResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public ActionResult<TokenPairResponse> Login(LoginRequest request)
    {
        var tokens = _authService.Login(
            request.EthiopianMobileNumber,
            request.Password);
        return tokens is null
            ? Unauthorized(ApiProblem.Create(
                StatusCodes.Status401Unauthorized,
                "INVALID_CREDENTIALS",
                "Invalid credentials",
                "The mobile number or password is incorrect.",
                HttpContext.Request.Path))
            : Ok(tokens);
    }

    /// <summary>Rotates a refresh token and issues a new token pair.</summary>
    /// <response code="200">A new access and refresh token pair was created.</response>
    /// <response code="400">The refresh request is invalid.</response>
    /// <response code="401">The refresh token is expired, revoked, or invalid.</response>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TokenPairResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public ActionResult<TokenPairResponse> Refresh(RefreshTokenRequest request)
    {
        var result = _authService.Refresh(request.RefreshToken);
        if (result.Status == RefreshStatus.ReplayDetected)
        {
            _logger.LogWarning("Refresh token replay detected; active refresh tokens were revoked");
        }

        return result.Status == RefreshStatus.Success
            ? Ok(result.Tokens)
            : Unauthorized(ApiProblem.Create(
                StatusCodes.Status401Unauthorized,
                "INVALID_REFRESH_TOKEN",
                "Invalid refresh token",
                "The refresh token is expired, revoked, or invalid.",
                HttpContext.Request.Path));
    }

    /// <summary>Revokes the authenticated user's refresh token.</summary>
    /// <response code="204">The refresh token was revoked.</response>
    /// <response code="400">The request is invalid.</response>
    /// <response code="401">A valid access token or active owned refresh token is required.</response>
    /// <response code="403">The refresh token belongs to another user.</response>
    [HttpPost("logout")]
    [Authorize(Roles = "Customer,Restaurant,Courier,Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public IActionResult Logout(RefreshTokenRequest request)
    {
        var subject = User.FindFirstValue("sub");
        if (!Guid.TryParse(subject, out var userId))
        {
            return Forbid();
        }

        var result = _authService.Logout(request.RefreshToken, userId);
        if (result == LogoutStatus.Forbidden)
        {
            return Forbid();
        }

        if (result == LogoutStatus.Invalid)
        {
            return Unauthorized(ApiProblem.Create(
                StatusCodes.Status401Unauthorized,
                "INVALID_REFRESH_TOKEN",
                "Invalid refresh token",
                "The refresh token is expired, revoked, or does not belong to this user.",
                HttpContext.Request.Path));
        }

        return NoContent();
    }
}

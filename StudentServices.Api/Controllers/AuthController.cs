using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentServices.Api.Contracts.Requests;
using StudentServices.Api.Contracts.Responses;
using StudentServices.Api.Data;
using StudentServices.Api.Models;
using StudentServices.Api.Services;

namespace StudentServices.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(StudentDbContext db, IPasswordHasher<User> hasher, TokenService tokens) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";
        var username = request.Username.Trim();
        var user = await db.Users.SingleOrDefaultAsync(user => user.Username == username, cancellationToken);
        if (user is null)
            return Unauthorized(new ProblemDetails { Title = "Invalid username or password." });

        var result = hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
            return Unauthorized(new ProblemDetails { Title = "Invalid username or password." });

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = hasher.HashPassword(user, request.Password);
            await db.SaveChangesAsync(cancellationToken);
        }
        return Ok(tokens.Create(user));
    }
}

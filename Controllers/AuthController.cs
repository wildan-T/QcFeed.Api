using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QcFeed.Api.Data;
using QcFeed.Api.Dtos;
using QcFeed.Api.Services;

namespace QcFeed.Api.Controllers;

[ApiController, Route("auth")]
public class AuthController(AppDbContext db, TokenService tokens) : ControllerBase
{
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest r)
    {
        var u = await db.Users.FirstOrDefaultAsync(x => x.Email == r.Email);
        if (u is null || !u.IsActive || !PasswordHasher.Verify(r.Password, u.Password))
            return Unauthorized(new { message = "Email atau password salah." });

        u.LastLogin = DateTime.UtcNow;
        await db.SaveChangesAsync();

        var (token, exp) = tokens.Create(u);
        return new LoginResponse(token, exp, u.PicId, u.PicName, u.Roles);
    }
}

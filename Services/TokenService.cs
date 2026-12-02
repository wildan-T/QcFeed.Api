using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using QcFeed.Api.Entities;

namespace QcFeed.Api.Services;

public class JwtOptions
{
    public string Key { get; set; } = "";
    public string Issuer { get; set; } = "";
    public string Audience { get; set; } = "";
    public int ExpireMinutes { get; set; } = 480;
}

public class TokenService(IOptions<JwtOptions> options)
{
    readonly JwtOptions _o = options.Value;

    public (string Token, DateTime ExpiresAt) Create(MasterUser u)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, u.PicId.ToString()),
            new(ClaimTypes.Name, u.PicName),
            new(ClaimTypes.Email, u.Email),
            new("user_type", u.UserType ?? ""),
            new("is_staff", u.IsStaff.ToString().ToLowerInvariant()),
        };
        if (u.PlantId is { } plant) claims.Add(new Claim("plant_id", plant.ToString()));
        foreach (var r in (u.Roles ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            claims.Add(new Claim(ClaimTypes.Role, r));

        var expires = DateTime.UtcNow.AddMinutes(_o.ExpireMinutes);
        var creds = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_o.Key)), SecurityAlgorithms.HmacSha256);
        var jwt = new JwtSecurityToken(_o.Issuer, _o.Audience, claims, expires: expires, signingCredentials: creds);
        return (new JwtSecurityTokenHandler().WriteToken(jwt), expires);
    }
}

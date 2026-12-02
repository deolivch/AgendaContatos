using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Agenda.Api.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;

namespace Agenda.Api.Auth;

public sealed record LoginRequest(string Username, string Password);
public sealed record TokenResponse(string AccessToken, string TokenType, int ExpiresIn);

[ApiController]
[Route("api/auth")]
[EnableRateLimiting("login")]
public sealed class AuthController(IConfiguration configuration) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("token")]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<TokenResponse> CreateToken(LoginRequest request)
    {
        var configuredUser = configuration["Auth:Username"]!;
        var configuredPassword = configuration["Auth:Password"]!;
        if (!FixedTimeEquals(request.Username, configuredUser) || !FixedTimeEquals(request.Password, configuredPassword))
            return Unauthorized();

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Auth:SigningKey"]!));
        var expires = DateTime.UtcNow.AddMinutes(15);
        var token = new JwtSecurityToken(
            issuer: configuration["Auth:Issuer"],
            audience: configuration["Auth:Audience"],
            claims: [new Claim(JwtRegisteredClaimNames.Sub, configuredUser), new Claim(ClaimTypes.Role, "admin")],
            notBefore: DateTime.UtcNow,
            expires: expires,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return Ok(new TokenResponse(new JwtSecurityTokenHandler().WriteToken(token), "Bearer", 900));
    }

    private static bool FixedTimeEquals(string supplied, string expected)
    {
        var left = Encoding.UTF8.GetBytes(supplied ?? "");
        var right = Encoding.UTF8.GetBytes(expected ?? "");
        return left.Length == right.Length && System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(left, right);
    }
}

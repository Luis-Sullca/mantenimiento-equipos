using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace MantenimientoEquipos.Api.Infrastructure;

/// <summary>
/// Genera tokens JWT con los claims de identidad y rol para RBAC.
/// </summary>
public sealed class JwtTokenService(IConfiguration configuration)
{
    private readonly string _issuer = configuration["Jwt:Issuer"] ?? "MantenimientoEquipos.Api";
    private readonly string _audience = configuration["Jwt:Audience"] ?? "MantenimientoEquipos.Frontend";
    private readonly string _secretKey = configuration["Jwt:SecretKey"]
        ?? throw new InvalidOperationException("Falta configuracion Jwt:SecretKey.");

    public string GenerateToken(int usuarioId, string username, string nombreCompleto, string rol)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, usuarioId.ToString()),
            new Claim(JwtRegisteredClaimNames.UniqueName, username),
            new Claim("nombre", nombreCompleto),
            new Claim(ClaimTypes.Role, rol)
        };

        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public static string HashPassword(string password)
    {
        var bytes = Encoding.UTF8.GetBytes($"MantenimientoHuachipa2026:{password}");
        return Convert.ToHexString(SHA256.HashData(bytes));
    }

    public static string? GetUsuarioRegistro(ClaimsPrincipal user) =>
        user.FindFirst("nombre")?.Value
        ?? user.Identity?.Name
        ?? user.FindFirst(JwtRegisteredClaimNames.UniqueName)?.Value;
}

/// <summary>
/// Formato uniforme de respuesta de error para todos los Vertical Slices.
/// </summary>
public static class ApiError
{
    public static IResult BadRequest(string code, string message) =>
        Results.BadRequest(new { code, error = message });

    public static IResult NotFound(string code, string message) =>
        Results.NotFound(new { code, error = message });

    public static IResult Conflict(string code, string message) =>
        Results.Conflict(new { code, error = message });

    public static IResult Unauthorized(string message = "Credenciales invalidas.") =>
        Results.Json(new { code = "AUTH_INVALID", error = message }, statusCode: StatusCodes.Status401Unauthorized);
}

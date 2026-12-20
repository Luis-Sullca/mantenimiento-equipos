using Dapper;
using MantenimientoEquipos.Api.Infrastructure;

namespace MantenimientoEquipos.Api.Features.Auth;

/// <summary>
/// Vertical Slice: Autenticacion de usuario y emision de token JWT.
/// </summary>
public static class Login
{
    public sealed record Request(string Username, string Password);
    public sealed record Response(string Token, string Username, string NombreCompleto, string Rol);

    private sealed record UsuarioRow(int UsuarioId, string Username, string NombreCompleto, string Rol, string PasswordHash, bool Activo);

    public static IEndpointRouteBuilder MapLogin(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/login", HandleAsync)
            .AllowAnonymous()
            .WithName("Login")
            .WithTags("Auth");

        return app;
    }

    private static async Task<IResult> HandleAsync(
        Request request,
        SqlConnectionFactory db,
        JwtTokenService jwt,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
        {
            return ApiError.BadRequest("VALIDATION_ERROR", "Debe ingresar usuario y contrasena.");
        }

        const string sql = """
            SELECT UsuarioId, Username, NombreCompleto, Rol, PasswordHash, Activo
            FROM dbo.Usuarios
            WHERE Username = @Username;
            """;

        await using var conn = await db.CreateOpenConnectionAsync(ct);
        var user = await conn.QuerySingleOrDefaultAsync<UsuarioRow>(
            new CommandDefinition(sql, new { Username = request.Username.Trim() }, cancellationToken: ct));

        if (user is null || !user.Activo)
        {
            return ApiError.Unauthorized();
        }

        var hashIngresado = JwtTokenService.HashPassword(request.Password);
        if (!string.Equals(user.PasswordHash, hashIngresado, StringComparison.OrdinalIgnoreCase))
        {
            return ApiError.Unauthorized();
        }

        var token = jwt.GenerateToken(user.UsuarioId, user.Username, user.NombreCompleto, user.Rol);
        return Results.Ok(new Response(token, user.Username, user.NombreCompleto, user.Rol));
    }
}

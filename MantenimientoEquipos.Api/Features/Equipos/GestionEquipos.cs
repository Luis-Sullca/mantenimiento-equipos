using Dapper;
using Microsoft.Data.SqlClient;
using MantenimientoEquipos.Api.Infrastructure;

namespace MantenimientoEquipos.Api.Features.Equipos;

public static class GestionEquipos
{
    public sealed record Solicitud(string Codigo, string Nombre, int DiasParaPreventivo);
    public static void MapGestionEquipos(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/equipos", Crear).RequireAuthorization(p => p.RequireRole("Administrador"));
        app.MapPut("/api/equipos/{codigo}", Actualizar).RequireAuthorization(p => p.RequireRole("Administrador"));
    }

    private static bool Valido(Solicitud s) =>
        !string.IsNullOrWhiteSpace(s.Codigo) && s.Codigo.Trim().Length <= 20 &&
        !string.IsNullOrWhiteSpace(s.Nombre) && s.Nombre.Trim().Length <= 120 &&
        s.DiasParaPreventivo is >= 0 and <= 3650;

    private static async Task<IResult> Crear(Solicitud s, SqlConnectionFactory db, CancellationToken ct)
    {
        if (!Valido(s)) return Results.BadRequest(new { error = "Indique código, nombre y días válidos (0 a 3650)." });
        await using var conn = await db.CreateOpenConnectionAsync(ct);
        try
        {
            await conn.ExecuteAsync(new CommandDefinition("""
                INSERT INTO dbo.Equipos (Codigo, Nombre, DiasParaPreventivo, FechaPreventivo)
                VALUES (@Codigo, @Nombre, @Dias, DATEADD(day, @Dias, CONVERT(date, SYSDATETIME())));
                """, new { Codigo = s.Codigo.Trim(), Nombre = s.Nombre.Trim(), Dias = s.DiasParaPreventivo }, cancellationToken: ct));
            return Results.Created("/api/equipos/" + Uri.EscapeDataString(s.Codigo.Trim()), new { mensaje = "Equipo registrado." });
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        { return Results.Conflict(new { error = "El código del equipo ya existe." }); }
    }

    public sealed record Edicion(string Nombre);

    private static async Task<IResult> Actualizar(string codigo, Edicion s, SqlConnectionFactory db, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(s.Nombre) || s.Nombre.Trim().Length > 120)
            return Results.BadRequest(new { error = "Datos inválidos. El código del equipo no se puede cambiar." });
        await using var conn = await db.CreateOpenConnectionAsync(ct);
        var n = await conn.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.Equipos SET Nombre = @Nombre WHERE Codigo = @Codigo;
            """, new { Nombre = s.Nombre.Trim(), Codigo = codigo.Trim() }, cancellationToken: ct));
        return n == 0 ? Results.NotFound(new { error = "Equipo no encontrado." }) : Results.Ok(new { mensaje = "Equipo actualizado." });
    }
}



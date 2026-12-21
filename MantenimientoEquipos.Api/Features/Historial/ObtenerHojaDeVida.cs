using Dapper;
using MantenimientoEquipos.Api.Infrastructure;

namespace MantenimientoEquipos.Api.Features.Historial;

public static class ObtenerHojaDeVida
{
    public sealed record EventoDto(
        string TipoEvento,
        string Detalle,
        string? Observaciones,
        decimal? Costo,
        DateTime FechaRegistro,
        string? UsuarioRegistro);

    public static IEndpointRouteBuilder MapObtenerHojaDeVida(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/equipos/{codigo}/historial", HandleAsync)
            .RequireAuthorization()
            .WithName("ObtenerHojaDeVida")
            .WithTags("Historial");

        return app;
    }

    private static async Task<IResult> HandleAsync(
        string codigo,
        HttpContext context, SqlConnectionFactory db,
        CancellationToken ct)
    {
        const string sql = """
            SELECT
                h.TipoEvento,
                h.Detalle,
                h.Observaciones,
                CASE WHEN @Finanzas = 1 THEN h.Costo ELSE NULL END AS Costo,
                h.FechaRegistro,
                h.UsuarioRegistro
            FROM dbo.HistorialMantenimiento h
            INNER JOIN dbo.Equipos e ON e.EquipoId = h.EquipoId
            WHERE e.Codigo = @Codigo
            ORDER BY h.FechaRegistro DESC, h.HistorialId DESC;
            """;

        await using var conn = await db.CreateOpenConnectionAsync(ct);
        var eventos = await conn.QueryAsync<EventoDto>(
            new CommandDefinition(sql, new { Codigo = codigo.Trim(), Finanzas = context.User.IsInRole("Administrador") }, cancellationToken: ct));
        return Results.Ok(eventos);
    }
}

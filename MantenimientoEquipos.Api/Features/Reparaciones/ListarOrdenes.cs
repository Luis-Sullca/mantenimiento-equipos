using Dapper;
using MantenimientoEquipos.Api.Infrastructure;

namespace MantenimientoEquipos.Api.Features.Reparaciones;

public static class ListarOrdenes
{
    public sealed record OrdenDto(
        string CodigoOrden,
        string CodigoEquipo,
        string NombreEquipo,
        string FallaDescripcion,
        bool CierreOperativo,
        string? ObservacionesTecnicas,
        string? RepuestosServicios,
        decimal? CostoTotal,
        string EstadoOrden,
        DateTime FechaCreacion, string TipoMantenimiento, DateTime? FechaProgramada, string? UsuarioRegistro);

    public static IEndpointRouteBuilder MapListarOrdenes(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/ordenes", HandleAsync)
            .RequireAuthorization(p => p.RequireRole("JefeTaller", "Administrador"))
            .WithName("ListarOrdenes")
            .WithTags("Reparaciones");

        return app;
    }

    private static async Task<IResult> HandleAsync(
        HttpContext context, SqlConnectionFactory db,
        CancellationToken ct)
    {
        const string sql = """
            SELECT
                o.CodigoOrden,
                e.Codigo AS CodigoEquipo,
                e.Nombre AS NombreEquipo,
                o.FallaDescripcion,
                o.CierreOperativo,
                o.ObservacionesTecnicas,
                CASE WHEN @Finanzas = 1 THEN o.RepuestosServicios ELSE NULL END AS RepuestosServicios,
                CASE WHEN @Finanzas = 1 THEN o.CostoTotal ELSE NULL END AS CostoTotal,
                o.EstadoOrden,
                o.FechaCreacion, o.TipoMantenimiento, o.FechaProgramada, o.UsuarioRegistro
            FROM dbo.OrdenesTrabajo o
            INNER JOIN dbo.Equipos e ON e.EquipoId = o.EquipoId
            ORDER BY o.OrdenId DESC;
            """;

        await using var conn = await db.CreateOpenConnectionAsync(ct);
        var ordenes = await conn.QueryAsync<OrdenDto>(new CommandDefinition(sql, new { Finanzas = context.User.IsInRole("Administrador") }, cancellationToken: ct));
        return Results.Ok(ordenes);
    }
}

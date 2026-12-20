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
        DateTime FechaCreacion);

    public static IEndpointRouteBuilder MapListarOrdenes(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/ordenes", HandleAsync)
            .RequireAuthorization(p => p.RequireRole("JefeTaller", "Administrador"))
            .WithName("ListarOrdenes")
            .WithTags("Reparaciones");

        return app;
    }

    private static async Task<IResult> HandleAsync(
        SqlConnectionFactory db,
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
                o.RepuestosServicios,
                o.CostoTotal,
                o.EstadoOrden,
                o.FechaCreacion
            FROM dbo.OrdenesTrabajo o
            INNER JOIN dbo.Equipos e ON e.EquipoId = o.EquipoId
            ORDER BY o.OrdenId DESC;
            """;

        await using var conn = await db.CreateOpenConnectionAsync(ct);
        var ordenes = await conn.QueryAsync<OrdenDto>(new CommandDefinition(sql, cancellationToken: ct));
        return Results.Ok(ordenes);
    }
}

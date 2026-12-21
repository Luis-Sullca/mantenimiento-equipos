using Dapper;
using MantenimientoEquipos.Api.Infrastructure;

namespace MantenimientoEquipos.Api.Features.Reparaciones;

public static class CierreFinanciero
{
    public sealed record Solicitud(string RepuestosServicios, decimal CostoTotal);
    public static void MapCierreFinanciero(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/ordenes/{codigo}/cierre-financiero", Guardar)
            .RequireAuthorization(p => p.RequireRole("Administrador"));
    }

    private static async Task<IResult> Guardar(string codigo, Solicitud s, HttpContext context, SqlConnectionFactory db, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(s.RepuestosServicios) || s.RepuestosServicios.Trim().Length > 300 ||
            s.CostoTotal < 0 || s.CostoTotal > 99999999.99m || decimal.Round(s.CostoTotal, 2) != s.CostoTotal)
            return Results.BadRequest(new { error = "Indique repuestos o servicios y un costo válido con hasta dos decimales." });
        await using var conn = await db.CreateOpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        var orden = await conn.QuerySingleOrDefaultAsync<Orden>(new CommandDefinition("""
            SELECT OrdenId, EquipoId, EstadoOrden FROM dbo.OrdenesTrabajo WITH (UPDLOCK, HOLDLOCK)
            WHERE CodigoOrden = @Codigo;
            """, new { Codigo = codigo.Trim() }, tx, cancellationToken: ct));
        if (orden is null) return Results.NotFound(new { error = "Orden no encontrada." });
        if (orden.EstadoOrden != "CierreOperativo")
            return Results.Conflict(new { error = "La orden debe tener cierre operativo y no estar completada." });
        var usuario = JwtTokenService.GetUsuarioRegistro(context.User);
        await conn.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.OrdenesTrabajo SET RepuestosServicios = @Rep, CostoTotal = @Costo, EstadoOrden = 'Completado'
            WHERE OrdenId = @Id;
            INSERT INTO dbo.HistorialMantenimiento (EquipoId, OrdenId, TipoEvento, Detalle, Costo, UsuarioRegistro)
            VALUES (@EquipoId, @Id, 'CierreFinanciero', @Rep, @Costo, @Usuario);
            """, new { Rep = s.RepuestosServicios.Trim(), Costo = s.CostoTotal, Id = orden.OrdenId, orden.EquipoId, Usuario = usuario }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return Results.Ok(new { mensaje = "Cierre financiero registrado." });
    }
    private sealed record Orden(int OrdenId, int EquipoId, string EstadoOrden);
}


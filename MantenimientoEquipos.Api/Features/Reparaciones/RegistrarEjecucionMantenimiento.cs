using Dapper;
using MantenimientoEquipos.Api.Infrastructure;

namespace MantenimientoEquipos.Api.Features.Reparaciones;

public static class RegistrarEjecucionMantenimiento
{
    public sealed record Request(
        string EstadoFinal,
        string? Observaciones,
        string? DescripcionTrabajo = null);

    public sealed record Response(
        string CodigoOrden,
        string CodigoEquipo,
        string EstadoFinal,
        string Mensaje);

    public static IEndpointRouteBuilder MapRegistrarEjecucionMantenimiento(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/ordenes/{codigoOrden}/ejecucion", HandleAsync)
            .RequireAuthorization(p => p.RequireRole("JefeTaller"))
            .WithName("RegistrarEjecucionMantenimiento")
            .WithTags("Reparaciones");

        return app;
    }

    private static async Task<IResult> HandleAsync(
        string codigoOrden,
        Request request,
        HttpContext context,
        SqlConnectionFactory db,
        CancellationToken ct)
    {
        var estadoNormalizado = request.EstadoFinal?.Trim();
        if (estadoNormalizado is not ("Operativo" or "Detenido"))
        {
            return ApiError.BadRequest("ESTADO_INVALIDO", "El estado final debe ser 'Operativo' o 'Detenido'.");
        }

        // Regla de negocio del Informe (Caso alternativo):
        // Estado_Equipo == 'Detenido' AND Observaciones == Vacio => bloquear registro antes de tocar la BD.
        if (estadoNormalizado == "Detenido" && string.IsNullOrWhiteSpace(request.Observaciones))
        {
            return ApiError.BadRequest(
                "OBSERVACION_REQUERIDA",
                "Debe especificar el motivo tecnico o repuesto faltante por el cual el equipo queda detenido.");
        }

        await using var conn = await db.CreateOpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        try
        {
            // UPDLOCK + HOLDLOCK serializa intentos concurrentes sobre la misma orden
            var orden = await conn.QuerySingleOrDefaultAsync<(int OrdenId, int EquipoId, string CodigoEquipo, string FallaDescripcion, bool CierreOperativo)>(
                new CommandDefinition(
                    """
                    SELECT o.OrdenId, o.EquipoId, e.Codigo AS CodigoEquipo, o.FallaDescripcion, o.CierreOperativo
                    FROM dbo.OrdenesTrabajo o WITH (UPDLOCK, HOLDLOCK)
                    INNER JOIN dbo.Equipos e ON e.EquipoId = o.EquipoId
                    WHERE o.CodigoOrden = @CodigoOrden;
                    """,
                    new { CodigoOrden = codigoOrden.Trim() },
                    tx,
                    cancellationToken: ct));

            if (orden.OrdenId == 0)
            {
                await tx.RollbackAsync(ct);
                return ApiError.NotFound("ORDEN_NO_ENCONTRADA", $"No se encontro la orden '{codigoOrden}'.");
            }

            if (orden.CierreOperativo)
            {
                await tx.RollbackAsync(ct);
                return ApiError.Conflict("ORDEN_YA_CERRADA", $"La orden '{codigoOrden}' ya cuenta con cierre operativo.");
            }

            var quedaInoperativo = estadoNormalizado == "Detenido";
            var observaciones = string.IsNullOrWhiteSpace(request.Observaciones) ? null : request.Observaciones.Trim();
            var detalleTrabajo = string.IsNullOrWhiteSpace(request.DescripcionTrabajo)
                ? orden.FallaDescripcion
                : request.DescripcionTrabajo.Trim();

            // 1. Cerrar operativamente la orden de trabajo (RN02: queda en CierreOperativo hasta liquidar costos)
            await conn.ExecuteAsync(
                new CommandDefinition(
                    """
                    UPDATE dbo.OrdenesTrabajo
                    SET CierreOperativo = 1,
                        FechaCierreOperativo = SYSDATETIME(),
                        ObservacionesTecnicas = @Observaciones,
                        EstadoOrden = 'CierreOperativo'
                    WHERE OrdenId = @OrdenId;
                    """,
                    new { orden.OrdenId, Observaciones = observaciones },
                    tx,
                    cancellationToken: ct));

            // 2. Actualizar estado del equipo (Operativo => Inoperativo = 0 | Detenido => Inoperativo = 1)
            await conn.ExecuteAsync(
                new CommandDefinition(
                    "UPDATE dbo.Equipos SET Inoperativo = @Inoperativo WHERE EquipoId = @EquipoId;",
                    new { orden.EquipoId, Inoperativo = quedaInoperativo },
                    tx,
                    cancellationToken: ct));

            var usuario = JwtTokenService.GetUsuarioRegistro(context.User);

            // 3. Registrar en el historial técnico
            await conn.ExecuteAsync(
                new CommandDefinition(
                    """
                    INSERT INTO dbo.HistorialMantenimiento (EquipoId, OrdenId, TipoEvento, Detalle, Observaciones, UsuarioRegistro)
                    VALUES (@EquipoId, @OrdenId, 'Reparacion', @Detalle, @Observaciones, @Usuario);
                    """,
                    new { orden.EquipoId, orden.OrdenId, Detalle = detalleTrabajo, Observaciones = observaciones, Usuario = usuario },
                    tx,
                    cancellationToken: ct));

            await tx.CommitAsync(ct);

            var msg = quedaInoperativo
                ? $"Mantenimiento registrado. {orden.CodigoEquipo} permanece Detenido."
                : "Mantenimiento registrado con exito.";

            return Results.Ok(new Response(codigoOrden, orden.CodigoEquipo, estadoNormalizado, msg));
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }
}

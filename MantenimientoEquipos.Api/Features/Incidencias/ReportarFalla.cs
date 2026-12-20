using Dapper;
using MantenimientoEquipos.Api.Infrastructure;

namespace MantenimientoEquipos.Api.Features.Incidencias;

/// <summary>
/// Vertical Slice: Reportar una falla (RN01).
/// Marca el equipo como Inoperativo, crea una Orden de Trabajo Pendiente y registra la Incidencia en el historial
/// dentro de una única transacción ACID.
/// </summary>
public static class ReportarFalla
{
    public sealed record Request(string CodigoEquipo, string TipoFalla, string Descripcion);
    public sealed record Response(string CodigoOrden, string CodigoEquipo, string Mensaje);

    public static IEndpointRouteBuilder MapReportarFalla(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/incidencias", HandleAsync)
            .RequireAuthorization()
            .WithName("ReportarFalla")
            .WithTags("Incidencias");

        return app;
    }

    private static async Task<IResult> HandleAsync(
        Request request,
        SqlConnectionFactory db,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.CodigoEquipo) || string.IsNullOrWhiteSpace(request.TipoFalla))
        {
            return ApiError.BadRequest("VALIDATION_ERROR", "Debe indicar el equipo y el tipo de falla.");
        }

        var descripcion = string.IsNullOrWhiteSpace(request.Descripcion)
            ? "Sin descripcion"
            : request.Descripcion.Trim();
        var fallaCompleta = $"{request.TipoFalla.Trim()}: {descripcion}";

        await using var conn = await db.CreateOpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        try
        {
            var equipoId = await conn.ExecuteScalarAsync<int?>(
                new CommandDefinition(
                    "SELECT EquipoId FROM dbo.Equipos WHERE Codigo = @Codigo;",
                    new { Codigo = request.CodigoEquipo.Trim() },
                    tx,
                    cancellationToken: ct));

            if (equipoId is null)
            {
                await tx.RollbackAsync(ct);
                return ApiError.NotFound("EQUIPO_NO_ENCONTRADO", $"No existe el equipo '{request.CodigoEquipo}'.");
            }

            // Generar codigo correlativo atomico con SEQUENCE de SQL Server (sin colisiones bajo concurrencia)
            var siguienteNum = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition(
                    "SELECT NEXT VALUE FOR dbo.SeqCodigoOrden;",
                    transaction: tx,
                    cancellationToken: ct));
            var codigoOrden = $"OC-{siguienteNum:0000}";

            // 1. Marcar equipo como Inoperativo (RN01)
            await conn.ExecuteAsync(
                new CommandDefinition(
                    "UPDATE dbo.Equipos SET Inoperativo = 1 WHERE EquipoId = @EquipoId;",
                    new { EquipoId = equipoId.Value },
                    tx,
                    cancellationToken: ct));

            // 2. Crear orden de trabajo pendiente
            var ordenId = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition(
                    """
                    INSERT INTO dbo.OrdenesTrabajo (CodigoOrden, EquipoId, FallaDescripcion, TipoMantenimiento, CierreOperativo, EstadoOrden)
                    OUTPUT INSERTED.OrdenId
                    VALUES (@CodigoOrden, @EquipoId, @FallaDescripcion, 'Correctivo', 0, 'Pendiente');
                    """,
                    new { CodigoOrden = codigoOrden, EquipoId = equipoId.Value, FallaDescripcion = fallaCompleta },
                    tx,
                    cancellationToken: ct));

            // 3. Registrar incidencia en el historial
            await conn.ExecuteAsync(
                new CommandDefinition(
                    """
                    INSERT INTO dbo.HistorialMantenimiento (EquipoId, OrdenId, TipoEvento, Detalle)
                    VALUES (@EquipoId, @OrdenId, 'Incidencia', @Detalle);
                    """,
                    new { EquipoId = equipoId.Value, OrdenId = ordenId, Detalle = fallaCompleta },
                    tx,
                    cancellationToken: ct));

            await tx.CommitAsync(ct);
            return Results.Created($"/api/ordenes/{codigoOrden}",
                new Response(codigoOrden, request.CodigoEquipo, $"{request.CodigoEquipo} quedo Inoperativo ({codigoOrden})."));
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }
}

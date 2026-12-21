using Dapper;
using MantenimientoEquipos.Api.Infrastructure;

namespace MantenimientoEquipos.Api.Features.Equipos;

public static class ProgramarPreventivo
{
    public sealed record Solicitud(DateOnly Fecha);
    public static void MapProgramarPreventivo(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/equipos/{codigo}/preventivo", Programar)
            .RequireAuthorization(p => p.RequireRole("JefeTaller"));
    }

    private static async Task<IResult> Programar(string codigo, Solicitud s, HttpContext context, SqlConnectionFactory db, CancellationToken ct)
    {
        if (s.Fecha < DateOnly.FromDateTime(DateTime.Today) || s.Fecha > DateOnly.FromDateTime(DateTime.Today.AddDays(3650)))
            return Results.BadRequest(new { error = "Seleccione una fecha desde hoy hasta los próximos diez años." });
        await using var conn = await db.CreateOpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        var id = await conn.QuerySingleOrDefaultAsync<int>(new CommandDefinition("""
            SELECT EquipoId FROM dbo.Equipos WITH (UPDLOCK, HOLDLOCK) WHERE Codigo = @Codigo;
            """, new { Codigo = codigo.Trim() }, tx, cancellationToken: ct));
        if (id == 0) return Results.NotFound(new { error = "Equipo no encontrado." });
        var existe = await conn.ExecuteScalarAsync<int>(new CommandDefinition("""
            SELECT COUNT(*) FROM dbo.OrdenesTrabajo WHERE EquipoId = @Id
            AND TipoMantenimiento = 'Preventivo' AND EstadoOrden <> 'Completado';
            """, new { Id = id }, tx, cancellationToken: ct));
        if (existe > 0) return Results.Conflict(new { error = "El equipo ya tiene un preventivo abierto." });
        var num = await conn.ExecuteScalarAsync<int>(new CommandDefinition("SELECT NEXT VALUE FOR dbo.SeqCodigoOrden;", transaction: tx, cancellationToken: ct));
        var orden = $"OC-{num:0000}";
        var usuario = JwtTokenService.GetUsuarioRegistro(context.User);
        await conn.ExecuteAsync(new CommandDefinition("""
            INSERT INTO dbo.OrdenesTrabajo (CodigoOrden, EquipoId, FallaDescripcion, TipoMantenimiento, FechaProgramada, UsuarioRegistro)
            VALUES (@Orden, @Id, N'Mantenimiento preventivo', 'Preventivo', @Fecha, @Usuario);
            UPDATE dbo.Equipos SET FechaPreventivo = @Fecha,
              DiasParaPreventivo = DATEDIFF(day, CONVERT(date, SYSDATETIME()), @Fecha) WHERE EquipoId = @Id;
            """, new { Orden = orden, Id = id, Fecha = s.Fecha.ToDateTime(TimeOnly.MinValue), Usuario = usuario }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return Results.Ok(new { codigoOrden = orden, mensaje = "Preventivo programado." });
    }
}


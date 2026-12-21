using Dapper;
using MantenimientoEquipos.Api.Infrastructure;

namespace MantenimientoEquipos.Api.Features.Equipos;

public static class ListarEquipos
{
    public sealed record EquipoDto(
        int EquipoId,
        string Codigo,
        string Nombre,
        int DiasParaPreventivo,
        bool Inoperativo);

    public static IEndpointRouteBuilder MapListarEquipos(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/equipos", HandleAsync)
            .RequireAuthorization()
            .WithName("ListarEquipos")
            .WithTags("Equipos");

        return app;
    }

    private static async Task<IResult> HandleAsync(
        SqlConnectionFactory db,
        CancellationToken ct)
    {
        const string sql = """
            SELECT EquipoId, Codigo, Nombre, COALESCE(DATEDIFF(day, CONVERT(date, SYSDATETIME()), FechaPreventivo), DiasParaPreventivo) AS DiasParaPreventivo, Inoperativo
            FROM dbo.Equipos
            ORDER BY EquipoId;
            """;

        await using var conn = await db.CreateOpenConnectionAsync(ct);
        var equipos = await conn.QueryAsync<EquipoDto>(new CommandDefinition(sql, cancellationToken: ct));
        return Results.Ok(equipos);
    }
}

using System.Data;
using Microsoft.Data.SqlClient;

namespace MantenimientoEquipos.Api.Infrastructure;

/// <summary>
/// Fábrica de conexiones hacia SQL Server para los Vertical Slices.
/// </summary>
public sealed class SqlConnectionFactory(IConfiguration configuration)
{
    private readonly string _connectionString =
        configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Falta la cadena de conexión 'DefaultConnection'.");

    public async Task<SqlConnection> CreateOpenConnectionAsync(CancellationToken ct = default)
    {
        var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(ct);
        return connection;
    }
}

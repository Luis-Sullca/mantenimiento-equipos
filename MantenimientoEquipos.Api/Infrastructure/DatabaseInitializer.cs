using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace MantenimientoEquipos.Api.Infrastructure;

/// <summary>
/// Crea e inicializa automáticamente la base de datos al iniciar la aplicación si aún no existe.
/// </summary>
public static partial class DatabaseInitializer
{
    private static readonly SemaphoreSlim InitLock = new(1, 1);

    public static async Task EnsureInitializedAsync(IConfiguration configuration, ILogger logger)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Falta la cadena de conexión 'DefaultConnection'.");

        var builder = new SqlConnectionStringBuilder(connStr);
        var databaseName = builder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            return;
        }

        var scriptPath = FindScriptPath();
        if (scriptPath is null)
        {
            logger.LogWarning("No se encontró Database/01_Schema_y_Datos.sql para inicializar la BD.");
            return;
        }

        await InitLock.WaitAsync();
        try
        {
            // Conectar primero a 'master' para poder crear la BD si no existe en esta PC
            builder.InitialCatalog = "master";
            await using var masterConn = new SqlConnection(builder.ConnectionString);
            await masterConn.OpenAsync();

            var script = await File.ReadAllTextAsync(scriptPath);
            // Permite usar una base aislada para pruebas o una base configurada por el operador.
            var quotedName = "[" + databaseName.Replace("]", "]]") + "]";
            var literalName = databaseName.Replace("'", "''");
            script = script.Replace("DB_ID('MantenimientoEquiposDB')", "DB_ID('" + literalName + "')")
                .Replace("CREATE DATABASE MantenimientoEquiposDB;", "CREATE DATABASE " + quotedName + ";")
                .Replace("USE MantenimientoEquiposDB;", "USE " + quotedName + ";");
            var batches = GoRegex().Split(script);

            foreach (var batch in batches)
            {
                var sql = batch.Trim();
                if (string.IsNullOrWhiteSpace(sql))
                {
                    continue;
                }

                await using var cmd = new SqlCommand(sql, masterConn);
                await cmd.ExecuteNonQueryAsync();
            }

            logger.LogInformation("Base de datos '{Database}' verificada/inicializada correctamente.", databaseName);
        }
        finally
        {
            InitLock.Release();
        }
    }

    private static string? FindScriptPath()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 6 && dir is not null; i++)
        {
            var candidate = Path.Combine(dir.FullName, "Database", "01_Schema_y_Datos.sql");
            if (File.Exists(candidate))
            {
                return candidate;
            }
            dir = dir.Parent;
        }

        return null;
    }

    [GeneratedRegex(@"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex GoRegex();
}

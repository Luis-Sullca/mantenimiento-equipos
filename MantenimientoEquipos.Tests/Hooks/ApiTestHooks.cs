using Dapper;
using MantenimientoEquipos.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;

namespace MantenimientoEquipos.Tests.Hooks;

[Binding]
public sealed class ApiTestHooks(ScenarioContext scenarioContext)
{
    private static WebApplicationFactory<Program>? _factory;

    [BeforeTestRun]
    public static void BeforeTestRun()
    {
        _factory = new WebApplicationFactory<Program>();
    }

    [AfterTestRun]
    public static void AfterTestRun()
    {
        _factory?.Dispose();
    }

    [BeforeScenario]
    public void BeforeScenario()
    {
        var client = _factory!.CreateClient();
        scenarioContext.Set(client, "HttpClient");
        scenarioContext.Set(_factory.Services.GetRequiredService<SqlConnectionFactory>(), "DbFactory");
        scenarioContext.Set(new List<string>(), "CreatedOrders");
    }

    [AfterScenario]
    public async Task AfterScenario()
    {
        if (!scenarioContext.TryGetValue<List<string>>("CreatedOrders", out var orders) || orders.Count == 0)
            return;

        var db = _factory!.Services.GetRequiredService<SqlConnectionFactory>();
        await using var conn = await db.CreateOpenConnectionAsync();

        await conn.ExecuteAsync(
            """
            DELETE FROM dbo.HistorialMantenimiento
            WHERE OrdenId IN (SELECT OrdenId FROM dbo.OrdenesTrabajo WHERE CodigoOrden IN @Orders);

            DELETE FROM dbo.OrdenesTrabajo
            WHERE CodigoOrden IN @Orders;

            UPDATE dbo.Equipos SET Inoperativo = 0 WHERE Codigo = 'SOLD-01';
            """,
            new { Orders = orders });
    }
}

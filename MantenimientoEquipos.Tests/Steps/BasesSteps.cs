using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Dapper;
using MantenimientoEquipos.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;

namespace MantenimientoEquipos.Tests.Steps;

[Binding]
public sealed class BasesSteps(ScenarioContext scenarioContext)
{
    private HttpClient Client => scenarioContext.Get<HttpClient>("HttpClient");
    private List<string> CreatedOrders => scenarioContext.Get<List<string>>("CreatedOrders");

    private HttpResponseMessage? _lastResponse;
    private string? _lastBody;
    private string? _createdOrderCode;
    private int[]? _concurrentStatuses;

    private sealed record LoginResponse(string Token);
    private sealed record IncidenciaResponse(string CodigoOrden);

    [Given("que el usuario no ha iniciado sesion")]
    public void DadoNoIniciaSesion()
    {
        Client.DefaultRequestHeaders.Authorization = null;
    }

    [Given("que el usuario inicia sesion como {string}")]
    public async Task DadoIniciaSesion(string username)
    {
        var resp = await Client.PostAsJsonAsync("/api/auth/login", new { username, password = "123456" });
        resp.EnsureSuccessStatusCode();
        var data = await resp.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(data);
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", data.Token);
    }

    [Given("su credencial de sesion fue alterada")]
    public void DadoCredencialAlterada()
    {
        var current = Client.DefaultRequestHeaders.Authorization?.Parameter ?? "invalid";
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", current + "x");
    }

    [Given("que se reporto una falla {string} en el equipo {string} por {string}")]
    public async Task DadoSeReportoUnaFalla(string tipoFalla, string codigoEquipo, string descripcion)
    {
        var resp = await Client.PostAsJsonAsync("/api/incidencias", new
        {
            codigoEquipo,
            tipoFalla,
            descripcion
        });
        resp.EnsureSuccessStatusCode();
        var data = await resp.Content.ReadFromJsonAsync<IncidenciaResponse>();
        Assert.NotNull(data);
        _createdOrderCode = data.CodigoOrden;
        CreatedOrders.Add(data.CodigoOrden);
    }

    [When("intenta consultar el tablero de equipos")]
    public async Task CuandoConsultaTablero()
    {
        _lastResponse = await Client.GetAsync("/api/equipos");
        _lastBody = await _lastResponse.Content.ReadAsStringAsync();
    }

    [When("intenta cerrar una orden de mantenimiento con estado {string} y observacion {string}")]
    public async Task CuandoIntentaCerrarOrdenGenerica(string estadoFinal, string observacion)
    {
        await EjecutarMantenimientoAsync("OC-99999", estadoFinal, observacion);
    }

    [When("intenta cerrar la orden {string} dejando el equipo {string} con observacion {string}")]
    public async Task CuandoIntentaCerrarOrden(string codigoOrden, string estadoFinal, string observacion)
    {
        await EjecutarMantenimientoAsync(codigoOrden, estadoFinal, observacion);
    }

    [When("cierra la orden generada dejando el equipo {string} con observacion {string}")]
    public async Task CuandoCierraOrdenGenerada(string estadoFinal, string observacion)
    {
        Assert.False(string.IsNullOrEmpty(_createdOrderCode));
        await EjecutarMantenimientoAsync(_createdOrderCode!, estadoFinal, observacion);
    }

    [When("{int} peticiones intentan cerrar simultaneamente la orden generada")]
    public async Task CuandoCierresSimultaneos(int cantidad)
    {
        Assert.False(string.IsNullOrEmpty(_createdOrderCode));
        var url = $"/api/ordenes/{_createdOrderCode}/ejecucion";

        var tasks = Enumerable.Range(0, cantidad).Select(_ =>
            Client.PostAsJsonAsync(url, new
            {
                estadoFinal = "Operativo",
                observaciones = "Cierre concurrente BDD"
            }));

        var responses = await Task.WhenAll(tasks);
        _concurrentStatuses = responses.Select(r => (int)r.StatusCode).ToArray();
    }

    [Then("el sistema debe rechazar el acceso por falta de autenticacion")]
    public void EntoncesRechazaPorAutenticacion()
    {
        Assert.NotNull(_lastResponse);
        Assert.Equal(HttpStatusCode.Unauthorized, _lastResponse.StatusCode);
    }

    [Then("el sistema debe denegar la operacion por falta de permisos")]
    public void EntoncesDeniegaPorPermisos()
    {
        Assert.NotNull(_lastResponse);
        Assert.Equal(HttpStatusCode.Forbidden, _lastResponse.StatusCode);
    }

    [Then("la operacion debe ser rechazada por regla {string}")]
    public void EntoncesRechazadaPorRegla(string expectedCode)
    {
        Assert.NotNull(_lastResponse);
        Assert.True(
            _lastResponse.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.NotFound,
            $"Se esperaba 400 o 404 pero fue {(int)_lastResponse.StatusCode}");

        Assert.False(string.IsNullOrWhiteSpace(_lastBody));
        using var doc = JsonDocument.Parse(_lastBody!);
        Assert.Equal(expectedCode, doc.RootElement.GetProperty("code").GetString());
    }

    [Then("la operacion debe completarse con exito")]
    public void EntoncesOperacionExitosa()
    {
        Assert.NotNull(_lastResponse);
        Assert.Equal(HttpStatusCode.OK, _lastResponse.StatusCode);
    }

    [Then("solo {int} cierre debe aceptarse y los {int} restantes deben rechazarse por conflicto")]
    public void EntoncesSoloUnCierreAceptado(int okCount, int conflictCount)
    {
        Assert.NotNull(_concurrentStatuses);
        Assert.Equal(okCount, _concurrentStatuses.Count(s => s == 200));
        Assert.Equal(conflictCount, _concurrentStatuses.Count(s => s == 409));
    }

    [Then("en base de datos la orden debe quedar en estado {string}")]
    public async Task EntoncesOrdenEnEstado(string estadoEsperado)
    {
        var db = scenarioContext.Get<SqlConnectionFactory>("DbFactory");
        await using var conn = await db.CreateOpenConnectionAsync();
        var estadoActual = await conn.ExecuteScalarAsync<string>(
            "SELECT EstadoOrden FROM dbo.OrdenesTrabajo WHERE CodigoOrden = @Codigo;",
            new { Codigo = _createdOrderCode });
        Assert.Equal(estadoEsperado, estadoActual);
    }

    [Then("en base de datos el equipo {string} debe quedar operativo")]
    public async Task EntoncesEquipoOperativo(string codigoEquipo)
    {
        var db = scenarioContext.Get<SqlConnectionFactory>("DbFactory");
        await using var conn = await db.CreateOpenConnectionAsync();
        var inoperativo = await conn.ExecuteScalarAsync<bool>(
            "SELECT Inoperativo FROM dbo.Equipos WHERE Codigo = @Codigo;",
            new { Codigo = codigoEquipo });
        Assert.False(inoperativo);
    }

    [Then("el equipo {string} debe registrar {int} evento de {string} para esa orden")]
    public async Task EntoncesHistorialRegistrado(string codigoEquipo, int cantidadEsperada, string tipoEvento)
    {
        var db = scenarioContext.Get<SqlConnectionFactory>("DbFactory");
        await using var conn = await db.CreateOpenConnectionAsync();
        var count = await conn.ExecuteScalarAsync<int>(
            """
            SELECT COUNT(*)
            FROM dbo.HistorialMantenimiento h
            INNER JOIN dbo.Equipos e ON e.EquipoId = h.EquipoId
            INNER JOIN dbo.OrdenesTrabajo o ON o.OrdenId = h.OrdenId
            WHERE e.Codigo = @CodigoEquipo
              AND o.CodigoOrden = @CodigoOrden
              AND h.TipoEvento = @TipoEvento;
            """,
            new { CodigoEquipo = codigoEquipo, CodigoOrden = _createdOrderCode, TipoEvento = tipoEvento });
        Assert.Equal(cantidadEsperada, count);
    }

    private async Task EjecutarMantenimientoAsync(string codigoOrden, string estadoFinal, string observaciones)
    {
        _lastResponse = await Client.PostAsJsonAsync($"/api/ordenes/{codigoOrden}/ejecucion", new
        {
            estadoFinal,
            observaciones
        });
        _lastBody = await _lastResponse.Content.ReadAsStringAsync();
    }
}

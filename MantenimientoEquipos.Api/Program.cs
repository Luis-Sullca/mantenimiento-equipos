using System.Text;
using MantenimientoEquipos.Api.Features.Auth;
using MantenimientoEquipos.Api.Features.Equipos;
using MantenimientoEquipos.Api.Features.Historial;
using MantenimientoEquipos.Api.Features.Incidencias;
using MantenimientoEquipos.Api.Features.Reparaciones;
using MantenimientoEquipos.Api.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddSingleton<SqlConnectionFactory>();
builder.Services.AddSingleton<JwtTokenService>();

var jwtSection = builder.Configuration.GetSection("Jwt");
var secretKey = jwtSection["SecretKey"]
    ?? throw new InvalidOperationException("Falta configuracion Jwt:SecretKey.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSection["Issuer"],
            ValidAudience = jwtSection["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

await DatabaseInitializer.EnsureInitializedAsync(app.Configuration, app.Logger);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

// Vertical Slices
app.MapLogin();
app.MapListarEquipos();
app.MapGestionEquipos();
app.MapProgramarPreventivo();
app.MapReportarFalla();
app.MapListarOrdenes();
app.MapRegistrarEjecucionMantenimiento();
app.MapCierreFinanciero();
app.MapObtenerHojaDeVida();

app.Run();

public partial class Program { }

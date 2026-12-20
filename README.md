# Sistema de Gestión de Mantenimiento de Equipos

Proyecto Integrador III — Empresa de Coberturas Metálicas (Huachipa).

## Requisitos previos
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server LocalDB (incluido con Visual Studio / SQL Server Express) o SQL Server

## Cómo levantar el proyecto en otra PC (sin usar comandos)

1. **Clonar el repositorio** usando **GitHub Desktop** o **Visual Studio** (`Clonar un repositorio` → pegar la URL de GitHub).
2. **Abrir la solución** `MantenimientoEquipos.Api/MantenimientoEquipos.Api.slnx` en **Visual Studio**.
3. **Presionar el botón Play (▶)** o **F5**:
   - La aplicación **crea automáticamente la base de datos `MantenimientoEquiposDB`** en SQL Server LocalDB con sus tablas y datos iniciales (no hace falta ejecutar ningún script manual).
   - Se abrirá el navegador con la aplicación funcionando.

*(Opcional por consola: `dotnet run --project MantenimientoEquipos.Api` y `dotnet test MantenimientoEquipos.Tests`.)*

## Usuarios de prueba (clave `123456`)
- `operario` (Rol: `Operario`)
- `jefe` (Rol: `JefeTaller`)
- `admin` (Rol: `Administrador`)

## Qué falta por implementar
1. **Cierre financiero (Administrador):** Endpoint y vista para registrar `RepuestosServicios` y `CostoTotal` y pasar la orden de `CierreOperativo` a `Completado`.
2. **Exportación de reportes (CSV/Excel):** Descarga real desde la vista de Hoja de vida.
3. **Gestión de equipos y programación de preventivos:** Registro/edición de equipos (Administrador) y programación de fechas preventivas (Jefe de Taller).

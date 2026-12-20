# Sistema de Gestión de Mantenimiento de Equipos

Proyecto Integrador III — Empresa de Coberturas Metálicas (Huachipa).

## Requisitos previos
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server LocalDB (incluido con Visual Studio / SQL Server Express) o SQL Server

## Cómo levantar el proyecto en otra PC

1. **Crear la base de datos**
   Ejecutar el script `Database/01_Schema_y_Datos.sql` en `(localdb)\MSSQLLocalDB` (con SSMS, Azure Data Studio o `sqlcmd`):
   ```powershell
   sqlcmd -S "(localdb)\MSSQLLocalDB" -i "Database\01_Schema_y_Datos.sql"
   ```
   *(Si usas otra instancia de SQL Server, actualiza `ConnectionStrings:DefaultConnection` en `MantenimientoEquipos.Api/appsettings.json`.)*

2. **Ejecutar la aplicación (API + Frontend)**
   ```powershell
   dotnet run --project MantenimientoEquipos.Api
   ```
   Luego abre en el navegador la URL que muestre la consola (por ejemplo `http://localhost:5xxx`).

3. **Ejecutar las pruebas automatizadas**
   ```powershell
   dotnet test MantenimientoEquipos.Tests
   ```

## Usuarios de prueba (clave `123456`)
- `operario` (Rol: `Operario`)
- `jefe` (Rol: `JefeTaller`)
- `admin` (Rol: `Administrador`)

## Qué falta por implementar
1. **Cierre financiero (Administrador):** Endpoint y vista para registrar `RepuestosServicios` y `CostoTotal` y pasar la orden de `CierreOperativo` a `Completado`.
2. **Exportación de reportes (CSV/Excel):** Descarga real desde la vista de Hoja de vida.
3. **Gestión de equipos y programación de preventivos:** Registro/edición de equipos (Administrador) y programación de fechas preventivas (Jefe de Taller).

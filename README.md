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

## Funciones implementadas

- Operario: consulta equipos, reporta fallas y consulta la hoja de vida.
- Jefe de Taller: registra el cierre operativo y programa preventivos desde la sección Preventivos. Cada programación crea una orden de trabajo. Un equipo no puede tener dos preventivos abiertos.
- Administrador: registra equipos, edita sus nombres y liquida órdenes con cierre operativo indicando repuestos, servicios y costo total.
- Jefe y administrador: descargan la hoja de vida en formato Excel (.xlsx). El costo se incluye únicamente para el administrador.

La aplicación actualiza las tablas existentes al iniciar mediante el script SQL idempotente. La fecha de preventivo se guarda en la base y los días restantes se calculan al consultar.

## API adicional

| Método | Ruta | Rol |
|---|---|---|
| POST | /api/equipos | Administrador |
| PUT | /api/equipos/{codigo} | Administrador |
| POST | /api/equipos/{codigo}/preventivo | JefeTaller |
| POST | /api/ordenes/{codigo}/cierre-financiero | Administrador |

La selección de rol y las credenciales automáticas de la interfaz son para demostración académica. Para producción se requiere un inicio de sesión real y secretos administrados de forma segura.

## Pruebas

Ejecutar dotnet test MantenimientoEquipos.Tests requiere SQL Server o LocalDB accesible. Los escenarios modifican datos, por lo que se recomienda configurar ConnectionStrings__DefaultConnection con una base exclusiva de pruebas.

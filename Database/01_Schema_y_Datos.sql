-- ============================================================================
-- Base de Datos: Sistema de Gestión de Mantenimiento de Equipos
-- Proyecto Integrador III - Empresa de Coberturas Metálicas (Huachipa)
-- Motor: SQL Server / LocalDB
-- ============================================================================

IF DB_ID('MantenimientoEquiposDB') IS NULL
BEGIN
    CREATE DATABASE MantenimientoEquiposDB;
END
GO

USE MantenimientoEquiposDB;
GO

-- 1. Tabla de Equipos
IF OBJECT_ID('dbo.Equipos', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Equipos (
        EquipoId           INT IDENTITY(1,1) PRIMARY KEY,
        Codigo             VARCHAR(20)   NOT NULL UNIQUE,
        Nombre             NVARCHAR(120) NOT NULL,
        DiasParaPreventivo INT           NOT NULL DEFAULT 30,
        Inoperativo        BIT           NOT NULL DEFAULT 0,
        FechaRegistro      DATETIME2     NOT NULL DEFAULT SYSDATETIME()
    );
END
GO

-- 2. Tabla de Órdenes de Trabajo (Mantenimiento Correctivo / Preventivo)
IF OBJECT_ID('dbo.OrdenesTrabajo', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OrdenesTrabajo (
        OrdenId               INT IDENTITY(1,1) PRIMARY KEY,
        CodigoOrden           VARCHAR(20)    NOT NULL UNIQUE,
        EquipoId              INT            NOT NULL,
        FallaDescripcion      NVARCHAR(300)  NOT NULL,
        TipoMantenimiento     VARCHAR(20)    NOT NULL DEFAULT 'Correctivo', -- Correctivo | Preventivo
        CierreOperativo       BIT            NOT NULL DEFAULT 0,
        FechaCierreOperativo  DATETIME2      NULL,
        ObservacionesTecnicas NVARCHAR(500)  NULL,
        RepuestosServicios    NVARCHAR(300)  NULL,
        CostoTotal            DECIMAL(10, 2) NULL,
        EstadoOrden           VARCHAR(20)    NOT NULL DEFAULT 'Pendiente', -- Pendiente | CierreOperativo | Completado
        FechaCreacion         DATETIME2      NOT NULL DEFAULT SYSDATETIME(),
        CONSTRAINT FK_Ordenes_Equipos FOREIGN KEY (EquipoId) REFERENCES dbo.Equipos(EquipoId),
        CONSTRAINT CK_Ordenes_Estado  CHECK (EstadoOrden IN ('Pendiente', 'CierreOperativo', 'Completado')),
        CONSTRAINT CK_Ordenes_Tipo    CHECK (TipoMantenimiento IN ('Correctivo', 'Preventivo'))
    );
    CREATE INDEX IX_Ordenes_EquipoId ON dbo.OrdenesTrabajo(EquipoId);
END
GO

IF OBJECT_ID('dbo.SeqCodigoOrden', 'SO') IS NULL
BEGIN
    CREATE SEQUENCE dbo.SeqCodigoOrden AS INT START WITH 2000 INCREMENT BY 1;
END
GO

-- 3. Tabla de Historial de Mantenimiento (Hoja de vida del equipo)
IF OBJECT_ID('dbo.HistorialMantenimiento', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.HistorialMantenimiento (
        HistorialId   INT IDENTITY(1,1) PRIMARY KEY,
        EquipoId      INT            NOT NULL,
        OrdenId       INT            NULL,
        TipoEvento    VARCHAR(30)    NOT NULL, -- Incidencia | Reparación | Preventivo
        Detalle       NVARCHAR(500)  NOT NULL,
        Observaciones NVARCHAR(500)  NULL,
        Costo         DECIMAL(10, 2) NULL,
        FechaRegistro DATETIME2      NOT NULL DEFAULT SYSDATETIME(),
        CONSTRAINT FK_Historial_Equipos FOREIGN KEY (EquipoId) REFERENCES dbo.Equipos(EquipoId),
        CONSTRAINT FK_Historial_Ordenes FOREIGN KEY (OrdenId)  REFERENCES dbo.OrdenesTrabajo(OrdenId)
    );
    CREATE INDEX IX_Historial_Equipo_Fecha ON dbo.HistorialMantenimiento(EquipoId, FechaRegistro DESC);
END
GO

-- 4. Tabla de Usuarios (Autenticacion JWT + RBAC)
IF OBJECT_ID('dbo.Usuarios', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Usuarios (
        UsuarioId      INT IDENTITY(1,1) PRIMARY KEY,
        Username       VARCHAR(50)   NOT NULL UNIQUE,
        NombreCompleto NVARCHAR(120) NOT NULL,
        Rol            VARCHAR(30)   NOT NULL,
        PasswordHash   VARCHAR(128)  NOT NULL,
        Activo         BIT           NOT NULL DEFAULT 1,
        CONSTRAINT CK_Usuarios_Rol CHECK (Rol IN ('Operario', 'JefeTaller', 'Administrador'))
    );
END
GO

-- ============================================================================
-- Datos iniciales (alineados con el Prototipo HTML)
-- ============================================================================
IF NOT EXISTS (SELECT 1 FROM dbo.Usuarios)
BEGIN
    DECLARE @HashDefault VARCHAR(128) = CONVERT(VARCHAR(128), HASHBYTES('SHA2_256', 'MantenimientoHuachipa2026:123456'), 2);
    INSERT INTO dbo.Usuarios (Username, NombreCompleto, Rol, PasswordHash) VALUES
    ('operario', N'Operario de Planta',    'Operario',      @HashDefault),
    ('jefe',     N'Jefe de Taller',        'JefeTaller',    @HashDefault),
    ('admin',    N'Administrador General', 'Administrador', @HashDefault);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Equipos)
BEGIN
    INSERT INTO dbo.Equipos (Codigo, Nombre, DiasParaPreventivo, Inoperativo) VALUES
    ('SOLD-01', N'Soldadora MIG',       20, 0),
    ('SOLD-02', N'Soldadora MIG',        5, 0),
    ('SOLD-03', N'Soldadora TIG',       30, 0),
    ('TRON-01', N'Tronzadora pendular', -2, 0),
    ('TRON-02', N'Tronzadora pendular', 14, 0),
    ('ESM-01',  N'Esmeril angular',     18, 0),
    ('ESM-02',  N'Esmeril angular',      9, 1), -- Inoperativo
    ('ESM-03',  N'Esmeril angular',     25, 0),
    ('ESM-04',  N'Esmeril angular',      3, 0),
    ('ESM-05',  N'Esmeril angular',     40, 0),
    ('TAL-01',  N'Taladro magnetico',   22, 0),
    ('TAL-02',  N'Taladro magnetico',   11, 0),
    ('COMP-01', N'Compresor',           16, 0),
    ('COMP-02', N'Compresor',           27, 0),
    ('PREN-01', N'Prensa',              33, 0);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.OrdenesTrabajo)
BEGIN
    DECLARE @Esm02 INT = (SELECT EquipoId FROM dbo.Equipos WHERE Codigo = 'ESM-02');
    DECLARE @Tal02 INT = (SELECT EquipoId FROM dbo.Equipos WHERE Codigo = 'TAL-02');
    DECLARE @Sold01 INT = (SELECT EquipoId FROM dbo.Equipos WHERE Codigo = 'SOLD-01');

    INSERT INTO dbo.OrdenesTrabajo
        (CodigoOrden, EquipoId, FallaDescripcion, TipoMantenimiento, CierreOperativo, FechaCierreOperativo, ObservacionesTecnicas, RepuestosServicios, CostoTotal, EstadoOrden)
    VALUES
        ('OC-014', @Esm02,  N'Inducido quemado',     'Correctivo', 0, NULL, NULL, NULL, NULL, 'Pendiente'),
        ('OC-013', @Tal02,  N'Rodamiento ruidoso',   'Correctivo', 1, DATEADD(DAY, -2, SYSDATETIME()), N'Cambio de rodamiento completado', NULL, NULL, 'CierreOperativo'),
        ('OC-012', @Sold01, N'Cable de masa danado', 'Correctivo', 1, DATEADD(DAY, -21, SYSDATETIME()), N'Reemplazo de cable de masa', N'Cable de masa 3 m', 180.00, 'Completado');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.HistorialMantenimiento)
BEGIN
    DECLARE @Esm02H INT = (SELECT EquipoId FROM dbo.Equipos WHERE Codigo = 'ESM-02');
    DECLARE @Tal02H INT = (SELECT EquipoId FROM dbo.Equipos WHERE Codigo = 'TAL-02');
    DECLARE @Sold01H INT = (SELECT EquipoId FROM dbo.Equipos WHERE Codigo = 'SOLD-01');
    DECLARE @Oc014 INT = (SELECT OrdenId FROM dbo.OrdenesTrabajo WHERE CodigoOrden = 'OC-014');
    DECLARE @Oc013 INT = (SELECT OrdenId FROM dbo.OrdenesTrabajo WHERE CodigoOrden = 'OC-013');
    DECLARE @Oc012 INT = (SELECT OrdenId FROM dbo.OrdenesTrabajo WHERE CodigoOrden = 'OC-012');

    INSERT INTO dbo.HistorialMantenimiento (EquipoId, OrdenId, TipoEvento, Detalle, Observaciones, Costo, FechaRegistro) VALUES
    (@Esm02H,  @Oc014, 'Incidencia', N'Inducido quemado',       NULL, NULL, SYSDATETIME()),
    (@Tal02H,  @Oc013, 'Reparacion', N'Cambio de rodamiento',   N'Equipo operativo tras prueba en vacio', NULL, DATEADD(DAY, -2, SYSDATETIME())),
    (@Sold01H, @Oc012, 'Reparacion', N'Cable de masa',          N'Cable de masa 3 m', 180.00, DATEADD(DAY, -21, SYSDATETIME())),
    (@Sold01H, NULL,   'Preventivo', N'Limpieza y calibracion', N'Revision periodica sin novedades', NULL, DATEADD(MONTH, -2, SYSDATETIME()));
END
GO

-- Migracion compatible con bases existentes.
IF COL_LENGTH('dbo.Equipos', 'FechaPreventivo') IS NULL
BEGIN
    ALTER TABLE dbo.Equipos ADD FechaPreventivo DATE NULL;
    EXEC('UPDATE dbo.Equipos SET FechaPreventivo = DATEADD(day, DiasParaPreventivo, CONVERT(date, SYSDATETIME()))');
END
GO
IF COL_LENGTH('dbo.OrdenesTrabajo', 'FechaProgramada') IS NULL
BEGIN
    ALTER TABLE dbo.OrdenesTrabajo ADD FechaProgramada DATE NULL;
END
GO
IF COL_LENGTH('dbo.OrdenesTrabajo', 'UsuarioRegistro') IS NULL
BEGIN
    ALTER TABLE dbo.OrdenesTrabajo ADD UsuarioRegistro NVARCHAR(120) NULL;
END
GO
IF COL_LENGTH('dbo.HistorialMantenimiento', 'UsuarioRegistro') IS NULL
BEGIN
    ALTER TABLE dbo.HistorialMantenimiento ADD UsuarioRegistro NVARCHAR(120) NULL;
END
GO

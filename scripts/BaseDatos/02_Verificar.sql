-- En SSMS, seleccionar primero la base que se quiere comprobar en el desplegable.
-- Ejecutar completo tanto en la base de origen como en la restaurada.
-- Solo consulta información: no modifica registros ni muestra contraseñas.
SET NOCOUNT ON;
IF DB_ID() <= 4 OR OBJECT_ID(N'dbo.Productos', N'U') IS NULL
    THROW 50010, N'Seleccione la base del inventario antes de ejecutar este archivo.', 1;
IF OBJECT_ID(N'dbo.ImagenesProductos', N'U') IS NULL
    THROW 50011, N'Falta la tabla de imágenes. Revise las migraciones y la versión del proyecto.', 1;

SELECT DB_NAME() AS BaseRevisada,
    SERVERPROPERTY('ProductVersion') AS VersionSQLServer,
    SERVERPROPERTY('Edition') AS Edicion;

SELECT MigrationId FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;

SELECT N'Usuarios' AS Tabla, COUNT_BIG(*) AS Cantidad FROM dbo.AspNetUsers
UNION ALL SELECT N'Roles', COUNT_BIG(*) FROM dbo.AspNetRoles
UNION ALL SELECT N'Usuarios y roles', COUNT_BIG(*) FROM dbo.AspNetUserRoles
UNION ALL SELECT N'Permisos', COUNT_BIG(*) FROM dbo.Permisos
UNION ALL SELECT N'Roles y permisos', COUNT_BIG(*) FROM dbo.RolesPermisos
UNION ALL SELECT N'Categorías', COUNT_BIG(*) FROM dbo.Categorias
UNION ALL SELECT N'Marcas', COUNT_BIG(*) FROM dbo.Marcas
UNION ALL SELECT N'Proveedores', COUNT_BIG(*) FROM dbo.Proveedores
UNION ALL SELECT N'Productos', COUNT_BIG(*) FROM dbo.Productos
UNION ALL SELECT N'Imágenes', COUNT_BIG(*) FROM dbo.ImagenesProductos
UNION ALL SELECT N'Movimientos', COUNT_BIG(*) FROM dbo.Movimientos
UNION ALL SELECT N'Detalles de movimiento', COUNT_BIG(*) FROM dbo.DetallesMovimiento
UNION ALL SELECT N'Auditoría', COUNT_BIG(*) FROM dbo.RegistrosAuditoria;

-- Debe devolver cero filas si las existencias coinciden con los movimientos.
-- Se incluyen los originales anulados y sus reversiones para calcular el saldo.
SELECT p.ProductoId, p.Codigo, p.ExistenciaActual,
    COALESCE(s.Saldo, 0) AS ExistenciaSegunMovimientos
FROM dbo.Productos AS p
LEFT JOIN (
    SELECT ProductoId, SUM(CONVERT(bigint, Cantidad) * EfectoInventario) AS Saldo
    FROM dbo.DetallesMovimiento
    GROUP BY ProductoId
) AS s ON s.ProductoId = p.ProductoId
WHERE p.ExistenciaActual <> COALESCE(s.Saldo, 0);

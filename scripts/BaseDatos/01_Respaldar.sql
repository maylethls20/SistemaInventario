-- Ejecutar completo en SQL Server Management Studio, en el equipo de origen.
-- Cerrar la aplicación mientras se prepara la copia para la presentación.
USE [master];
SET NOCOUNT ON;

DECLARE @Base sysname = N'SistemaInventarioDB';
IF DB_ID(@Base) IS NULL OR DB_ID(@Base) <= 4
    THROW 50001, N'No se encontró la base del sistema. Revise el nombre en @Base.', 1;
IF DATABASEPROPERTYEX(@Base, 'Status') <> N'ONLINE'
    THROW 50002, N'La base debe estar disponible antes de respaldarla.', 1;

-- SQL Server guarda el archivo en su carpeta de respaldos, no en el proyecto.
DECLARE @Carpeta nvarchar(4000) = CONVERT(nvarchar(4000), SERVERPROPERTY('InstanceDefaultBackupPath'));
IF NULLIF(@Carpeta, N'') IS NULL
    THROW 50003, N'Configure la carpeta de respaldos en SQL Server o use el asistente de respaldo de SSMS.', 1;
IF RIGHT(@Carpeta, 1) NOT IN (N'\', N'/')
    SET @Carpeta += CASE WHEN LEFT(@Carpeta, 1) = N'/' THEN N'/' ELSE N'\' END;

DECLARE @Archivo nvarchar(4000) = @Carpeta + N'Inventario_'
    + CONVERT(char(8), GETDATE(), 112) + N'_'
    + REPLACE(CONVERT(char(8), GETDATE(), 108), ':', '') + N'_'
    + CONVERT(nvarchar(36), NEWID()) + N'.bak';

-- COPY_ONLY conserva la secuencia de respaldos existente.
-- El nombre único evita reemplazar archivos anteriores.
BACKUP DATABASE @Base TO DISK = @Archivo
    WITH COPY_ONLY, CHECKSUM, NO_COMPRESSION, STATS = 10;
RESTORE VERIFYONLY FROM DISK = @Archivo WITH CHECKSUM;

SELECT @Base AS BaseRespaldada, @Archivo AS ArchivoParaCompartir,
    SERVERPROPERTY('ProductVersion') AS VersionSQLServer;
-- VERIFYONLY comprueba el respaldo; aún se debe restaurar y probar la aplicación.

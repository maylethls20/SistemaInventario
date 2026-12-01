# Copiar la base actual para la presentación

Este procedimiento permite que ambas computadoras comiencen con los mismos usuarios, roles, productos, imágenes y movimientos. Se comparte un respaldo completo `.bak`; los archivos SQL del repositorio sirven para generarlo y comprobar la copia. No contienen los datos actuales de ninguna computadora.

Las copias funcionan de manera independiente. Los cambios que una persona haga desde la aplicación no aparecerán en el equipo de la otra. Git actualiza el código, no los registros de SQL Server.

## 1. Preparar ambos equipos

1. Actualizar el proyecto en `master` con `git pull --ff-only origin master`, guardando antes los cambios locales.
2. Abrir SQL Server Management Studio (SSMS) y conectarse a la instancia de cada equipo. Puede ser `.\SQLEXPRESS01` u otro nombre; usar el que realmente aparece en la conexión de la aplicación.
3. Consultar la versión del motor en ambos equipos:

```sql
SELECT SERVERPROPERTY('ProductVersion') AS VersionSQLServer,
       SERVERPROPERTY('Edition') AS Edicion;
```

El equipo de destino necesita una versión de SQL Server igual o posterior a la del origen. Por ejemplo, un respaldo de SQL Server 2025 (17.x) no se restaura en SQL Server 2022 (16.x). Tener SSMS 22 no significa tener el motor SQL Server actualizado. Si las versiones no son compatibles, instalar una instancia compatible antes de continuar.

## 2. Crear el respaldo en el equipo que tiene los datos

1. Detener la aplicación y evitar cambios en la base hasta terminar el respaldo y la comprobación.
2. En SSMS, abrir `scripts/BaseDatos/01_Respaldar.sql` con **Archivo > Abrir > Archivo**.
3. Revisar `@Base`: el nombre previsto es `SistemaInventarioDB`. Ejecutar el archivo completo con **F5** usando una cuenta con permiso de respaldo.
4. Esperar a que terminen `BACKUP` y `VERIFYONLY` sin errores. El resultado `ArchivoParaCompartir` indica dónde quedó el `.bak` en el equipo del servidor SQL. El script no reemplaza la base ni los respaldos anteriores.
5. En SSMS, seleccionar `SistemaInventarioDB` en el desplegable de bases y ejecutar completo `scripts/BaseDatos/02_Verificar.sql`. Guardar los resultados para compararlos después. La consulta final debe devolver cero filas; si hay diferencias de existencias, revisarlas antes de presentar.
6. Copiar el `.bak` desde la ruta indicada y compartirlo por un medio privado con la compañera. Contiene datos de cuentas, correos y contraseñas protegidas mediante hash. No subirlo a GitHub, aunque el repositorio sea privado.

Si el respaldo falla por permisos o espacio, corregir ese problema y volver a ejecutarlo. No usar un archivo de una ejecución fallida. `VERIFYONLY` revisa la integridad del respaldo, pero no sustituye la restauración ni las pruebas de funcionamiento.

## 3. Restaurar en el equipo de la compañera

Se usará una base nueva llamada **SistemaInventarioPresentacion** para conservar la que ya exista.

1. Copiar el `.bak` a una carpeta local que pueda leer el servicio de SQL Server, preferiblemente su carpeta de respaldos.
2. En SSMS, hacer clic derecho en **Bases de datos > Restaurar base de datos**.
3. En **Origen**, elegir **Dispositivo**, pulsar **… > Agregar** y seleccionar el `.bak`.
4. En **Destino > Base de datos**, escribir `SistemaInventarioPresentacion`. Si ese nombre ya existe, elegir otro nombre nuevo y usarlo también en la conexión de la aplicación.
5. En **Archivos**, revisar las rutas de restauración de los archivos de datos y registro. Deben apuntar a carpetas válidas del servidor de destino y a archivos nuevos, por ejemplo `SistemaInventarioPresentacion.mdf` y `SistemaInventarioPresentacion_log.ldf`. Usar **Reubicar todos los archivos en la carpeta** si aparece esa opción.
6. No activar **Sobrescribir la base de datos existente (WITH REPLACE)**. Si hay un conflicto de nombres o rutas, cambiar los del destino; no eliminar la base anterior.
7. Pulsar **Aceptar** y esperar la confirmación de restauración correcta.

El respaldo conserva tablas, relaciones, índices, datos e historial de migraciones de Entity Framework. No copia la configuración de Visual Studio ni los inicios de sesión del servidor SQL. Cada equipo necesita acceso a su propia instancia de SQL Server.

## 4. Conectar la aplicación a la copia

En Visual Studio, hacer clic derecho en el proyecto `SistemaInventario` y elegir **Administrar secretos de usuario**. Incorporar esta configuración, conservando los demás ajustes que ya se necesiten:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.\\SQLEXPRESS01;Database=SistemaInventarioPresentacion;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;MultipleActiveResultSets=False"
  },
  "AdministradorInicial": {
    "Habilitado": false
  }
}
```

Cambiar `SQLEXPRESS01` por la instancia instalada en ese equipo. La autenticación integrada usa la cuenta de Windows que ejecuta la aplicación; debe tener acceso a la base restaurada. Este ejemplo es para ejecución local.

No crear otro administrador: las cuentas de la aplicación ya están en el respaldo y conservan sus contraseñas. No hace falta ejecutar `Update-Database` por copiar los datos cuando ambas usan el mismo código y todas sus migraciones están incluidas. Ejecutarlo solo si se han revisado migraciones pendientes de una versión posterior.

## 5. Comprobar y ensayar

1. Seleccionar la base restaurada en SSMS y ejecutar completo `02_Verificar.sql`.
2. Comparar las migraciones y cantidades de registros con el origen, antes de usar la aplicación. Los conteos ayudan a detectar omisiones, pero por sí solos no demuestran que todos los valores sean idénticos.
3. Compilar y ejecutar el proyecto. Iniciar sesión con una cuenta existente y comprobar productos, imágenes, existencias, historial, compras y reportes. Revisar también los accesos de los distintos perfiles.
4. Tener presente que los ensayos cambian movimientos y auditoría. Para volver al mismo punto de partida, restaurar el mismo respaldo con otro nombre y actualizar la conexión.

Conservar el `.bak` original para la presentación. Si se agregan datos nuevos y ambas necesitan verlos, generar y compartir otro respaldo. Las preferencias visuales del panel de accesibilidad se guardan en el navegador y no viajan en la base de datos.

# Sistema de Inventario Tecnológico

Proyecto académico en ASP.NET Core MVC, .NET 10, Entity Framework Core, ASP.NET Identity y SQL Server. Interfaz en español para productos, catálogos, usuarios, permisos, movimientos y consultas de inventario. No incluye facturación, cobros, reembolsos ni notas de crédito.

## Requisitos para ejecutarlo

- Visual Studio con la carga de trabajo ASP.NET y desarrollo web y un SDK compatible con .NET 10.
- SQL Server o SQL Server Express accesible desde el equipo.
- Git para obtener la rama que se está revisando.

No copiar carpetas de otra entrega dentro del proyecto. Cambiar de rama con el trabajo local guardado. Las ramas de propuestas pueden incluir PR anteriores todavía no integrados: revisar la dependencia indicada en el PR.

## Configuración local

1. Abrir la solución o `SistemaInventario.csproj`.
2. Revisar `ConnectionStrings:DefaultConnection`. El ejemplo del proyecto usa `SQLEXPRESS01` y `SistemaInventarioDB`; adaptar la instancia a la instalada en el equipo.
3. Para credenciales o ajustes particulares, usar **Administrar secretos de usuario** en Visual Studio. No subir contraseñas, cadenas con credenciales, archivos de secretos ni respaldos a GitHub.
4. En la Consola del Administrador de paquetes, seleccionar `SistemaInventario` y ejecutar:

```powershell
Update-Database
```

En una base existente, respaldar y revisar las migraciones antes de aplicarlas. Para `CorreoUnicoUsuarios`, comprobar duplicados como indica [Correo y recuperación](docs/CORREO-Y-RECUPERACION.md).

5. Compilar con Ctrl + Mayús + B y ejecutar con F5. Usar la dirección HTTPS que muestre Visual Studio.

### Primer administrador

En una instalación nueva sin administrador, configurar temporalmente mediante secretos:

- `AdministradorInicial:Habilitado`: true.
- `AdministradorInicial:Nombre`: nombre de la persona administradora.
- `AdministradorInicial:Usuario`: nombre de usuario elegido.
- `AdministradorInicial:Contrasena`: contraseña inicial de al menos ocho caracteres, con mayúscula, minúscula, número y símbolo.

El inicializador no reemplaza un administrador existente. Después de la creación, deshabilitar esta opción y retirar la contraseña inicial de la configuración. Para instalaciones con cuentas existentes, no es necesario habilitarla.

## Funcionalidades

- Usuarios: crear, consultar, editar, activar y desactivar; correo opcional único; protección del último administrador activo.
- Roles y permisos: administración y asignación, con validación en servidor y menú según permisos.
- Productos, categorías, marcas y proveedores: mantenimiento, estados y validaciones.
- Existencias: consulta, búsqueda combinada, mínimos y alertas. La búsqueda de productos funciona con Ajax y también sin JavaScript.
- Movimientos: compras, inventario inicial, salidas, devoluciones a proveedores, ajustes y anulaciones. Los cambios son transaccionales y tienen protección contra reenvíos.
- Historial: producto obligatorio, fechas opcionales, productos activos e inactivos, originales anulados y reversiones.
- Compras: proveedor, referencia y fechas opcionales; compras vigentes y anuladas; detalle de recibidas y devoluciones vigentes por producto.
- Reporte de movimientos: fechas obligatorias, producto y tipo opcionales; detalle paginado y totales de aumentos, disminuciones y diferencia por producto para todo el filtro.
- Auditoría: consulta restringida al administrador; sin contraseñas ni tokens.

Los reportes se muestran en pantalla. No se añade exportación a Excel/PDF ni WCF: no forman parte del documento de requisitos revisado.

## Roles iniciales

| Función | Administrador | Encargado de inventario | Consulta |
|---|---|---|---|
| Existencias, productos, historial, reportes y alertas | Sí | Sí | Sí |
| Modificar catálogos, registrar entradas, salidas y devoluciones; consultar compras | Sí | Sí | No |
| Usuarios, roles, auditoría, ajustes y anulaciones | Sí | No | No |

Los permisos consultables dependen de las asignaciones actuales. Un usuario con varios roles acumula sus permisos. Ajustes, anulaciones, usuarios, roles y auditoría siguen reservados al Administrador en el servidor.

## Fechas, cantidades y saldos

Las fechas se guardan en UTC y se presentan en hora de Costa Rica (UTC-6). Los filtros incluyen ambos días completos. Los extremos vacíos se aceptan en historial y compras; el reporte exige ambos.

La existencia actual se reconstruye sumando Cantidad × EfectoInventario de todos los detalles, incluidos el original anulado y su reversión. El reporte usa la fecha propia de cada registro: una anulación fuera del período no elimina el movimiento original del reporte. La diferencia del período no equivale necesariamente a la existencia actual.

Una compra conserva las cantidades recibidas; su total devuelto solo suma devoluciones vigentes. Las devoluciones anuladas se conservan en el historial, pero no reducen el límite disponible para otra devolución.

## Seguridad y recuperación

Identity protege las contraseñas mediante hash con sal. Los formularios que modifican datos exigen antifalsificación y las funciones protegidas verifican permisos en servidor. No se debe editar PasswordHash manualmente ni habilitar registros con cuerpos de solicitudes o enlaces de recuperación.

El envío de confirmación y recuperación permanece desactivado por defecto. [Correo y recuperación](docs/CORREO-Y-RECUPERACION.md) explica cómo configurarlo después, incluidos SMTP, HTTPS y conservación de claves de Data Protection. No se necesitan credenciales SMTP para usar el inventario.

## Pruebas automatizadas

El proyecto `Pruebas/SistemaInventario.Pruebas` ejecuta pruebas contra SQL Server real. **Elimina y recrea únicamente una base llamada exactamente `SistemaInventarioPruebas`.** Nunca usar esa base para datos que se quieran conservar.

Obtiene la conexión de `SISTEMAINVENTARIO_PRUEBAS_BD` o de la configuración local, sustituyendo el catálogo por el nombre de pruebas. Ejecutar desde el Explorador de pruebas de Visual Studio o desde la raíz:

```text
dotnet test Pruebas/SistemaInventario.Pruebas/SistemaInventario.Pruebas.csproj
```

El emisor de correo de pruebas es simulado y no envía mensajes. Las cuentas con credenciales conocidas se crean exclusivamente en la base desechable.

Cobertura: movimientos, stock, concurrencia, devoluciones, anulaciones, auditoría, hash y sal, correo y recuperación; historial, límites de fechas, totales y filtros de reportes, compras y permisos. Evidencias y pruebas manuales: [Consultas y cierre funcional](docs/CONSULTAS-Y-CIERRE.md).

## Estado y documentación

- [Revisión de requisitos](docs/REVISION-REQUISITOS.md).
- [Reglas de movimientos](docs/MOVIMIENTOS.md).
- [Correo y recuperación](docs/CORREO-Y-RECUPERACION.md).
- [Consultas y cierre funcional](docs/CONSULTAS-Y-CIERRE.md).

Las pruebas automatizadas y las comprobaciones de navegador no certifican por sí solas todos los requisitos no funcionales. Quedan las mediciones completas de accesibilidad, rendimiento, Chrome/Edge/Firefox y disponibilidad, además de configurar y probar el proveedor real de correo cuando se decida habilitarlo.

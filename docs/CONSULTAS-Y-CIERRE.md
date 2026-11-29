# Historial, compras y reporte de movimientos

Esta ampliación implementa RF-017, RF-020 y RF-021, incorpora productos.js, actualiza Privacidad y completa el README. No modifica las reglas de registro de movimientos ni añade migraciones.

## Acceso

- Historial y Reportes: políticas ConsultarHistorial y ConsultarReportes, inicialmente asignadas a Administrador, Encargado y Consulta.
- Compras y su detalle: política ConsultarCompras, inicialmente asignada a Administrador y Encargado.
- Se usan las asignaciones existentes en cada instalación. La autorización también se verifica al acceder directamente a la URL.

## Consultas

Historial exige un producto y permite fechas opcionales. Incluye productos inactivos, originales anulados y reversiones. Se ordena por fecha descendente y movimiento como desempate; cada fila muestra tipo, cantidad, efecto, motivo o referencia, estado y responsable.

Compras acepta proveedor, referencia parcial y fechas opcionales. Incluye compras anuladas y proveedores inactivos. El detalle mantiene la cantidad recibida y suma por producto únicamente las devoluciones vigentes de esa compra. Los registros de inventario inicial no son compras.

Reportes exige ambas fechas y permite filtrar por producto y tipo. Sus totales se calculan sobre todos los detalles filtrados, no solo la página visible. Se usan sumas de 64 bits. La diferencia del período no se presenta como existencia actual. Una salida de 3 y su reversión dentro del rango aportan disminución de 3 y aumento de 3; si la reversión es posterior al rango, no se incluye.

Las fechas se almacenan en UTC y se filtran como días de Costa Rica (UTC-6), desde las 00:00 del primer día hasta antes de las 00:00 del día posterior al último. Se rechazan rangos invertidos, fechas del año 9999 e identificadores o tipos inválidos.

El detalle se pagina en bloques de 25 registros. Las consultas de varias sentencias usan una transacción de lectura Serializable breve para que conteos, filas y totales correspondan al mismo conjunto. Puede esperar a escrituras concurrentes; si falla la consulta, se informa el error y no se presentan resultados parciales como completos. No requiere habilitar Snapshot en SQL Server.

## Búsqueda de productos

productos.js carga la acción Buscar mediante Ajax y mantiene filtros y paginación. Cancela solicitudes anteriores para evitar resultados fuera de orden. Ante un fallo muestra un error y permite reintentar; no conserva resultados viejos como si fueran actuales. Si vence la sesión, redirige al inicio de sesión. Sin JavaScript, el formulario GET y los enlaces siguen funcionando.

## Validación realizada

- Compilación sin errores ni advertencias de código.
- En la revisión inicial se aprobaron 111 pruebas contra SQL Server aislado; 20 correspondían a las consultas nuevas. Ese total incluía recuperación de contraseña, retirada del alcance posteriormente. La validación vigente del correo se documenta en CORREO-USUARIOS.md.
- Casos SQL: límites exactos de días, producto inactivo, original anulado y reversión, período parcial, filtro por tipo, totales independientes de la página, compras anuladas, proveedor inactivo, devoluciones anuladas, ausencia de resultados, filtros inválidos y políticas.
- 24 comprobaciones de navegador con Chromium 156.0.8078.79: páginas, filtros, paginación, consulta de detalle, permisos de Consulta por URL, Ajax, fallo y reintento, búsqueda sin JavaScript, Privacidad en español, pantalla móvil y ausencia de errores JavaScript.
- No se consultó ni modificó la base de datos de la usuaria durante estas pruebas.

Estas verificaciones no sustituyen las mediciones completas de RNF-002 a RNF-005 ni la aceptación en la instalación de la usuaria.

## Instalación y prueba local

1. Guardar el trabajo local y obtener feature/consultas-inventario desde GitHub.
2. Esta rama incluye las ampliaciones de movimientos y correo. Si ya se aplicó CorreoUnicoUsuarios, este cambio no requiere otra migración. En una instalación anterior, seguir primero las instrucciones de las migraciones pendientes del README.
3. Compilar y ejecutar la aplicación.
4. Como administrador, abrir Historial, seleccionar un producto con movimientos y consultar.
5. Abrir Compras, filtrar por proveedor y referencia, y revisar un detalle. Verificar una compra con devolución y otra anulada.
6. Abrir Reportes con fechas que incluyan una salida y su anulación; comprobar aumentos, disminuciones y diferencia. Repetir excluyendo la fecha de anulación.
7. Como usuario con solo el rol Consulta, comprobar acceso a Historial y Reportes y rechazo de /Compras y /Compras/Detalle/1.
8. En Productos, buscar, cambiar de página y limpiar filtros; comprobar también el formulario sin JavaScript.

## Coherencia del escrito

RF-017, RF-020 y RF-021 ya figuraban en el documento original: actualizar su estado y evidencias de implementación, sin renumerarlos ni inventar requisitos nuevos para estas consultas. RF-003 incluye correo opcional; RF-001 mantiene excluida la recuperación de contraseña. No incorporar RF-023 ni RF-024 de la propuesta anterior. Actualizar README, capturas y matriz de trazabilidad. La página de Privacidad explica los datos registrados, sus finalidades, el correo, las cookies y la conservación del historial, sin presentar el sistema como una demostración. Las consultas y correcciones se dirigen a la administración del sistema; la organización debe definir su contacto y sus plazos de conservación.

La búsqueda Ajax vuelve a estar incluida. El reporte es una consulta en pantalla: no afirmar exportación PDF/Excel o WCF, que no se implementan en esta ampliación.

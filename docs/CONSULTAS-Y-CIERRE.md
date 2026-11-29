# Historial, compras y reporte de movimientos

Guía de las consultas RF-017, RF-020 y RF-021 de la versión integrada en `master`. Para instalar o actualizar la aplicación y sus migraciones, seguir el [README](../README.md).

## Acceso

| Consulta | Permiso | Roles iniciales |
|---|---|---|
| Historial | ConsultarHistorial | Administrador, Encargado de inventario y Consulta |
| Reportes | ConsultarReportes | Administrador, Encargado de inventario y Consulta |
| Compras y detalle | ConsultarCompras | Administrador y Encargado de inventario |

La aplicación verifica las asignaciones actuales de permisos, incluso al entrar por la dirección de la página.

## Historial

Exige un producto y permite fechas opcionales. Incluye productos activos e inactivos y conserva los movimientos anulados junto con sus reversiones. Muestra tipo, cantidad, efecto, motivo o referencia, estado y responsable. Ordena primero los registros más recientes, con el identificador del movimiento como desempate.

## Compras

Permite filtrar por proveedor, referencia parcial y fechas. Incluye compras anuladas y proveedores inactivos. El detalle conserva las cantidades recibidas y suma únicamente las devoluciones vigentes de cada compra. Una devolución anulada permanece en el historial, pero no se cuenta como devolución vigente. Los registros de inventario inicial no se consideran compras.

## Reporte de movimientos

Exige ambas fechas y permite filtrar por producto y tipo. Los totales de aumentos, disminuciones y diferencia consideran todos los detalles que cumplen el filtro, no solo la página visible. La diferencia del período no equivale necesariamente a la existencia actual.

Una salida de 3 y su anulación dentro del período aportan una disminución de 3 y un aumento de 3. Si la anulación ocurrió después del período, no se incluye en ese resultado. El reporte se consulta en pantalla; no incluye exportación a Excel o PDF.

## Fechas y consistencia

Las fechas se guardan en UTC. Los filtros abarcan días completos de Costa Rica (UTC-6): desde las 00:00 del primer día hasta antes de las 00:00 del día posterior al último. Se rechazan rangos invertidos, fechas del año 9999 e identificadores o tipos inválidos.

Los resultados se paginan en bloques de 25 registros. Los totales usan enteros de 64 bits. Las consultas de varias sentencias utilizan una transacción de lectura `Serializable` breve para que conteos, filas y totales correspondan al mismo conjunto. Si la consulta falla, se informa el error sin presentar resultados parciales como completos.

## Búsqueda de productos

`wwwroot/js/productos.js` permite buscar y paginar mediante AJAX. Conserva los filtros, cancela solicitudes anteriores y muestra un mensaje con opción de reintento ante fallos. Si vence la sesión, dirige al inicio de sesión. Sin JavaScript, el formulario GET y los enlaces de paginación siguen funcionando.

## Comprobaciones manuales

Usar una base de pruebas para crear o anular movimientos de ejemplo.

1. En Historial, seleccionar un producto y comprobar sus movimientos, responsable y fechas. Repetir con un producto inactivo.
2. En Compras, combinar proveedor, referencia y fechas. Revisar una compra con devolución y otra anulada.
3. En Reportes, consultar una salida y su anulación dentro del período; verificar los totales. Repetir excluyendo la fecha de la anulación.
4. Comprobar fechas invertidas, filtros sin resultados y totales que abarquen varias páginas.
5. Con una cuenta que tenga solo el rol Consulta, comprobar el acceso a Historial y Reportes y el rechazo de Compras, también por URL.
6. En Productos, combinar filtros, paginar y limpiar la búsqueda. Comprobar también el funcionamiento sin JavaScript.

## Pruebas y evidencias

`PruebasConsultasMovimientos.cs` comprueba límites de fechas, productos inactivos, originales y reversiones, totales, filtros y compras con devoluciones. Las pruebas de navegador y su preparación están en [LEEME.txt](../Pruebas/NoFuncionales/LEEME.txt).

Registrar navegador, versión, caso y resultado de las comprobaciones manuales en las evidencias de entrega. El seguimiento se mantiene en la [matriz de requisitos](../Pruebas/NoFuncionales/Revision-requisitos.csv).

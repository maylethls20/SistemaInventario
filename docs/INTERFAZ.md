# Interfaz del inventario

Se organizó la navegación en un menú lateral con las secciones Inventario, Movimientos, Consultas y Administración. Cada cuenta ve los enlaces que permiten sus permisos actuales. En teléfonos, el menú se abre con el botón de texto «Menú».

El diseño usa fondos blancos y grises, azul para las acciones principales y tipografía del sistema. No agrega imágenes, iconos decorativos, fuentes externas ni estadísticas de ejemplo. Se unificaron botones, formularios, tablas, mensajes y estados de los registros. El inicio muestra accesos a las funciones disponibles para la cuenta.

## Cómo probarlo

1. Cambiar a la rama `feature/interfaz-inventario` y recuperar sus cambios.
2. Compilar la solución y ejecutar el proyecto con F5.
3. Iniciar sesión con una cuenta de cada rol y revisar los enlaces disponibles.
4. Abrir Usuarios, Productos, Registrar entrada, Historial, Compras y Reportes.
5. Reducir el ancho de la ventana y abrir el menú. Las tablas anchas se desplazan dentro de su contenedor.
6. Usar Tab para recorrer los controles y probar el enlace «Saltar al contenido».

Estos cambios de presentación no agregan migraciones ni requieren modificar la base de datos. La rama parte de `feature/consultas-inventario`, por lo que conserva los requisitos de instalación de esa rama.

## Validación realizada

- Compilación sin errores ni advertencias.
- 38 comprobaciones en Chromium: acceso, cierre de sesión, navegación, permisos, búsqueda de productos, páginas de consulta, menú móvil y navegación sin JavaScript.
- Revisión visual de inicio, acceso y usuarios en móvil.

Las comprobaciones usaron una base de datos de pruebas independiente. Queda pendiente la revisión completa en Edge y Firefox y una evaluación integral de accesibilidad; estas comprobaciones no equivalen a una certificación de accesibilidad.

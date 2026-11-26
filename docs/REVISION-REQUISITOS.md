# Revisión de coherencia y requisitos — 25 de noviembre de 2026

Fuente: «SISTEMA DE GESTION DE INVENTARIO DE TECNOLOGIA Y ACCESORIOS.docx» compartido por la usuaria. La revisión incluye el PR de movimientos y la ampliación de correo. Presencia de código no equivale a aceptación completa: no se declara cumplimiento total del proyecto.

| Requisito | Evidencia y estado |
|---|---|
| RF-001 y RF-002: ingreso y cierre | Servicios de Identity, cuenta activa y roles, cookie y cierre por POST. Recuperación es una ampliación autorizada, excluida del texto original. |
| RF-003: usuarios | Creación, consulta, edición, activación, desactivación, protección del último administrador y concurrencia. Correo opcional añadido como ampliación. |
| RF-004 y RF-005: roles y acceso | Servicios y políticas existentes; menú según permisos y autorización en servidor. La usuaria comprobó el bloqueo de Ajustes y Anulaciones por URL. |
| RF-006 a RF-009: catálogos | Controladores y servicios de productos, categorías, marcas y proveedores presentes. No se reemplazan ni se certifican todos sus casos nuevamente en esta revisión. |
| RF-010 y RF-011: entradas y salidas | Implementadas en el PR de movimientos, con transacciones, control de existencias y protección de duplicados. Pruebas SQL y comprobaciones de la usuaria. |
| RF-012: existencias | Consulta existente; la usuaria verificó los cambios de saldo. |
| RF-013: devoluciones | Control por compra, devoluciones vigentes y disponibilidad. Corregida validación en español y campo deshabilitado cuando no hay existencias. |
| RF-014 a RF-016: búsqueda, mínimos y alertas | Implementación existente en productos y alertas. No confundir costo/precio decimal con cantidades enteras. |
| RF-017: historial por producto | Implementado en la ampliación de consultas: producto obligatorio, fechas opcionales, paginación, productos inactivos y originales anulados con sus reversiones. Casos de filtro y fechas probados en SQL Server. |
| RF-018 y RF-019: ajustes y anulaciones | Implementados, exclusivos del administrador; controles de stock, reversión y concurrencia probados en SQL. |
| RF-020: reporte de movimientos | Implementado en la ampliación de consultas: período obligatorio, producto y tipo opcionales, detalle paginado y totales de todo el filtro. Cuenta original y reversión según su propia fecha; probado con anulaciones dentro y fuera del rango. |
| RF-021: consulta de compras | Implementado como consulta independiente: fechas, proveedor y referencia; compras vigentes y anuladas, responsable y detalle por producto con cantidades recibidas y devoluciones vigentes. Se conserva la selección separada para registrar devoluciones. |
| RF-022: auditoría | Servicio, consulta y registro transaccional existentes. Las nuevas acciones de confirmación y recuperación no registran contraseñas, hashes ni tokens. |

WCF no aparece en el documento revisado. Si forma parte de otra rúbrica del curso, debe incorporarse como requisito separado antes de evaluarlo.

## Requisitos no funcionales

- **RNF-001, contraseñas:** la creación usa UserManager.CreateAsync y el acceso SignInManager.PasswordSignInAsync. ApplicationUser hereda de IdentityUser. No hay un hasher propio registrado. Prueba de creación real: PBKDF2-HMAC-SHA512, formato Identity V3, al menos 100.000 iteraciones, sal aleatoria de al menos 128 bits y subclave de al menos 256 bits. Dos cuentas con la misma contraseña tienen sales y hashes diferentes; una contraseña incorrecta se rechaza. Sal, parámetros y hash están juntos en PasswordHash: no se necesita una columna Salt. SecurityStamp es un mecanismo distinto para invalidar sesiones y tokens. La auditoría probada no contiene contraseña ni hash. La revisión del código no encontró registro explícito de contraseñas; esto no certifica configuraciones externas de proxy o monitoreo.
- **RNF-002, accesibilidad:** etiquetas y mensajes textuales en los formularios añadidos. Sigue pendiente la evaluación completa de contraste, teclado y lector de pantalla del sistema.
- **RNF-003, rendimiento:** pendiente medir 100 consultas, 1.000 productos y cinco usuarios simultáneos, con el equipo y la red documentados.
- **RNF-004, navegadores:** comprobaciones puntuales en Chromium, incluso con idioma de navegador inglés. Falta ejecutar la matriz completa en Chrome, Edge y Firefox y registrar sus versiones.
- **RNF-005, disponibilidad:** no se puede certificar con pruebas puntuales; falta definir horario y medir cuatro semanas según el documento.
- **RNF-006, integridad:** pruebas contra SQL Server real para movimientos, stock reconstruido, simultaneidad y reversión. La nueva recuperación también revierte si falla la auditoría y evita consumir un enlace dos veces.

## Correcciones y validación de esta revisión

- Localización compartida de jQuery Validation, incluidas restricciones HTML min/max/step y filas dinámicas.
- Descripciones de errores de Identity en español, conservando los códigos que usa el programa.
- Mensaje de enlace de datos numéricos general: no exige enteros en costo o precio, que admiten decimales.
- Devolución sin existencias: el formulario no ofrece devolver una unidad inexistente.
- 111 pruebas automatizadas aprobadas sobre SQL Server aislado en esta revisión; ninguna conexión a la base de datos de la usuaria y ningún envío real de correo.
- Comprobaciones de navegador sobre validación en español, cantidades enteras, precios decimales y filas dinámicas; comprobación de creación/edición de correo y recuperación deshabilitada.

Los porcentajes previos de avance fueron aproximaciones, no una medición formal de los 22 RF y 6 RNF. La implementación de RF-017, RF-020 y RF-021 cierra los faltantes funcionales identificados en la revisión anterior; falta la aceptación final de la usuaria en su instalación. Las mediciones no funcionales y el envío real de correo siguen pendientes.

## Ampliación de consultas

Se incorporó el archivo productos.js que faltaba, se sustituyó la plantilla de Privacidad por contenido del sistema y se completó el README. Las consultas son de solo lectura, usan las políticas existentes y no requieren migraciones nuevas. Véase [Consultas y cierre funcional](CONSULTAS-Y-CIERRE.md).

# TecnoSystem RoxMay

Sistema de gestión de inventario de tecnología y accesorios. El proyecto y la solución conservan el nombre técnico `SistemaInventario`.

Sistema web en ASP.NET Core MVC, .NET 10, Entity Framework Core, ASP.NET Core Identity y SQL Server. Interfaz en español para productos, catálogos, usuarios, permisos, movimientos y consultas de inventario. No incluye facturación, cobros, reembolsos ni notas de crédito.

## Requisitos para ejecutarlo

- Visual Studio 2026 con la carga de trabajo **ASP.NET y desarrollo web** y el SDK de .NET 10.
- SQL Server o SQL Server Express accesible desde el equipo.
- Git y acceso al repositorio de GitHub.
- SQL Server Management Studio 22 para revisar la base de datos; no sustituye la instalación de SQL Server.

Node.js y npm se necesitan solo para las pruebas de navegador, no para ejecutar la aplicación.

## Obtener la versión actual

La versión integrada del sistema está en `master`. Para una instalación nueva:

```powershell
git clone --branch master https://github.com/maylethls20/SistemaInventario.git
cd SistemaInventario
```

Para actualizar una copia existente, detener la aplicación y guardar los cambios locales antes de cambiar de rama. Desde la terminal del repositorio:

```powershell
git switch master
git pull --ff-only origin master
```

Si Git informa cambios locales o ramas divergentes, resolverlos antes de continuar, sin descartar el trabajo. En Visual Studio también se puede seleccionar la rama local **master** y usar **Git > Pull**. Aceptar la recarga de archivos si se solicita.

## Copiar la base actual a otro equipo

Para preparar ambas computadoras con los mismos datos de la presentación, seguir [Copiar la base actual](docs/COPIA-BASE-DATOS.md). Incluye un script de respaldo completo y otro de comprobación. El archivo `.bak` se genera en el servidor SQL de origen y se comparte por privado; no se guarda en GitHub. Las copias locales no se sincronizan automáticamente.

## Configuración local

1. Abrir `SistemaInventario.slnx` y establecer `SistemaInventario` como proyecto de inicio.
2. Revisar `ConnectionStrings:DefaultConnection`. El ejemplo del proyecto usa `SQLEXPRESS01` y `SistemaInventarioDB`; adaptar la instancia a la instalada en el equipo.
3. Para la conexión y los ajustes particulares, hacer clic derecho en el proyecto > **Administrar secretos de usuario**. Usar la clave `ConnectionStrings:DefaultConnection` y mantener `MultipleActiveResultSets=False`. No subir contraseñas, cadenas con credenciales, archivos de secretos ni respaldos a GitHub.
4. Restaurar los paquetes NuGet y compilar. Abrir **Herramientas > Administrador de paquetes NuGet > Consola del Administrador de paquetes**, seleccionar `SistemaInventario` como proyecto predeterminado y ejecutar:

```powershell
Update-Database
```

En una base existente, respaldar y revisar las migraciones antes de aplicarlas. Antes de aplicar `CorreoUnicoUsuarios` en una instalación antigua, ejecutar esta consulta en la base del sistema:

```sql
SELECT NormalizedEmail, COUNT(*) AS Cantidad
FROM dbo.AspNetUsers
WHERE NormalizedEmail IS NOT NULL
GROUP BY NormalizedEmail
HAVING COUNT(*) > 1;
```

Si devuelve filas, corregir los correos duplicados antes de aplicar la migración.

La migración `20261129010503_ImagenesProductos` agrega el almacenamiento de imágenes y su control de cambios. Los productos existentes quedan sin imagen. `Update-Database` aplica las migraciones pendientes; iniciar la aplicación no las aplica automáticamente.

5. Si es una instalación nueva, configurar el primer administrador como se indica abajo.
6. Compilar con **Ctrl + Mayús + B**, elegir el perfil **https** y ejecutar con **F5**. El perfil incluido abre `https://localhost:7017`; usar la dirección que muestre Visual Studio si se cambió el puerto.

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
- Productos, categorías, marcas y proveedores: mantenimiento, estados y validaciones. Cada producto admite una imagen opcional.
- Existencias: consulta, búsqueda combinada, mínimos y alertas. La búsqueda de productos funciona con Ajax y también sin JavaScript.
- Movimientos: compras, inventario inicial, salidas, devoluciones a proveedores, ajustes y anulaciones. Los cambios son transaccionales y tienen protección contra reenvíos.
- Historial: producto obligatorio, fechas opcionales, productos activos e inactivos, originales anulados y reversiones.
- Compras: proveedor, referencia y fechas opcionales; compras vigentes y anuladas; detalle de recibidas y devoluciones vigentes por producto.
- Reporte de movimientos: fechas obligatorias, producto y tipo opcionales; detalle paginado y totales de aumentos, disminuciones y diferencia por producto para todo el filtro.
- Auditoría: consulta restringida al administrador; sin contraseñas ni tokens.

Los reportes se muestran en pantalla; no se incluye exportación a Excel/PDF. La aplicación usa ASP.NET Core MVC y no implementa servicios WCF.

## Interfaz y accesibilidad

- Inicio de sesión con título centrado, nombre TecnoSystem RoxMay e icono de Bootstrap Icons.
- Menú izquierdo con secciones desplegables según los permisos de cada usuario y cierre de sesión en la parte inferior.
- Botón **Accesibilidad** antes y después de iniciar sesión: tamaño de texto, modo oscuro, contraste alto, subrayado de enlaces y restablecimiento.
- Las preferencias se conservan en el navegador utilizado; no son ajustes de la cuenta ni se guardan en la base de datos.
- Interfaz adaptable, foco visible y navegación con teclado. Estas funciones requieren también revisión manual de accesibilidad.
- Aviso de derechos reservados en el pie de página. No se incluyen fotografías decorativas en el acceso ni en el inicio.

## Imágenes de productos

En **Productos > Crear o Editar**, seleccionar una imagen JPG o PNG de hasta **2 MB** y **4096 × 4096 píxeles**. Guardar sin elegir un archivo conserva la imagen actual; elegir otro la reemplaza. Para eliminarla, marcar **Quitar imagen actual** y guardar, sin cargar otra imagen al mismo tiempo.

El listado muestra una miniatura o **Sin imagen**. Los archivos se validan y se vuelven a codificar en el servidor con StbImageNext. Se guardan en SQL Server, en `ImagenesProductos`, por lo que forman parte del respaldo de la base de datos. Consultarlos requiere sesión y permiso para consultar productos; modificarlos requiere permiso para administrarlos. Cambiar la imagen no modifica las existencias.

Ver [instrucciones y pruebas de imágenes](Pruebas/NoFuncionales/Imagenes-productos.txt).

## Roles iniciales

| Función | Administrador | Encargado de inventario | Consulta |
|---|---|---|---|
| Existencias, productos, historial, reportes y alertas | Sí | Sí | Sí |
| Modificar catálogos, registrar entradas, salidas y devoluciones; consultar compras | Sí | Sí | No |
| Usuarios, roles, auditoría, ajustes y anulaciones | Sí | No | No |

Los permisos consultables dependen de las asignaciones actuales. Un usuario con varios roles acumula sus permisos. Ajustes, anulaciones, usuarios, roles y auditoría siguen reservados al Administrador en el servidor.

## Fechas, cantidades y saldos

Las fechas se guardan en UTC y se presentan en hora de Costa Rica (UTC-6). Los filtros incluyen ambos días completos. Los extremos vacíos se aceptan en historial y compras; el reporte exige ambos.

Cada movimiento actualiza la existencia mediante `Cantidad × EfectoInventario` dentro de la misma transacción. El saldo puede comprobarse sumando todos los detalles, incluidos el original anulado y su reversión. El reporte usa la fecha propia de cada registro: una anulación fuera del período no elimina el movimiento original del reporte. La diferencia del período no equivale necesariamente a la existencia actual.

Una compra conserva las cantidades recibidas; su total devuelto solo suma devoluciones vigentes. Las devoluciones anuladas se conservan en el historial, pero no reducen el límite disponible para otra devolución.

## Seguridad

ASP.NET Core Identity protege las contraseñas mediante hash con una sal aleatoria por contraseña. Los formularios que modifican datos exigen antifalsificación y las funciones protegidas verifican permisos en servidor. No se debe editar PasswordHash manualmente ni registrar contraseñas en registros de errores.

El correo es un dato de contacto opcional, con formato válido y hasta 256 caracteres. El administrador puede agregarlo, modificarlo o quitarlo. Se eliminan los espacios de los extremos y se rechazan duplicados aunque cambien las mayúsculas; varias cuentas pueden quedar sin correo. El acceso continúa con nombre de usuario y contraseña.

No se incluye recuperación de contraseña, confirmación del correo ni envío de mensajes. No se requiere configurar SMTP. Las columnas estándar de Identity, como `EmailConfirmed`, permanecen en la base, pero no condicionan el ingreso.

Para comprobarlo: crear cuentas con y sin correo; rechazar un correo inválido o repetido; editar o quitar el correo y verificar que la contraseña se conserva. El acceso no debe ofrecer recuperación ni mostrar correos pendientes de confirmar.

## Pruebas automatizadas

El proyecto `Pruebas/SistemaInventario.Pruebas` ejecuta pruebas contra SQL Server real. **Elimina y recrea únicamente una base llamada exactamente `SistemaInventarioPruebas`.** Nunca usar esa base para datos que se quieran conservar.

Si se define `SISTEMAINVENTARIO_PRUEBAS_BD`, su conexión debe apuntar a `SistemaInventarioPruebas`; cualquier otro nombre se rechaza. Si no se define, toma la conexión local de la aplicación y sustituye el catálogo por el de pruebas. Ejecutar desde el Explorador de pruebas de Visual Studio o desde la raíz:

```text
dotnet test Pruebas/SistemaInventario.Pruebas/SistemaInventario.Pruebas.csproj
```

Las cuentas con credenciales conocidas se crean exclusivamente en la base desechable.

Cobertura: movimientos, existencias, concurrencia, devoluciones, anulaciones, auditoría, hash y sal, registro y edición de correo; historial, límites de fechas, totales y filtros de reportes, compras, permisos e imágenes de productos. Evidencias y pruebas manuales: [Consultas y cierre funcional](docs/CONSULTAS-Y-CIERRE.md).

Las instrucciones para preparar datos ficticios y ejecutar las pruebas de navegador, accesibilidad, rendimiento y disponibilidad están en [Pruebas/NoFuncionales/LEEME.txt](Pruebas/NoFuncionales/LEEME.txt). Usar una ejecución de la aplicación conectada a la base de pruebas y no ejecutar varias suites que modifiquen esa base al mismo tiempo.

## Documentación y estado de las pruebas

- [Reglas de movimientos](docs/MOVIMIENTOS.md): datos, validaciones y transacciones.
- [Guía de consultas](docs/CONSULTAS-Y-CIERRE.md): historial, compras, reportes y comprobaciones manuales.
- [Matriz de requisitos](Pruebas/NoFuncionales/Revision-requisitos.csv): los 22 RF y 6 RNF, su implementación, evidencia y pendientes.
- [Instrucciones de pruebas](Pruebas/NoFuncionales/LEEME.txt): preparación de la base aislada y ejecución de los scripts.

La matriz es el único registro de seguimiento de requisitos en el repositorio. Se puede abrir en Excel como CSV UTF-8, con punto y coma como separador. Sus criterios deben coincidir con la versión final del escrito, que se mantiene por separado.

Se confirmó manualmente el funcionamiento de la instalación actualizada y de los navegadores utilizados. Para cerrar la evidencia de compatibilidad, registrar nombres, versiones, casos evaluados y resultados; esa confirmación general no identifica por sí sola todos los casos de aceptación.

Siguen pendientes la revisión con lector de pantalla y la medición de rendimiento en el equipo de entrega. La matriz y el monitor actuales usan una disponibilidad mínima del 98 % durante tres semanas (21 días), dentro del horario acordado. Verificar que este período coincida con el escrito final antes de iniciar la medición. Las pruebas cortas no acreditan esa disponibilidad.

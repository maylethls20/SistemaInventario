# Movimientos de inventario

Módulo de entradas (RF-010), salidas (RF-011), devoluciones a proveedores (RF-013), ajustes (RF-018) y anulaciones (RF-019).

## Datos utilizados por el historial y los reportes

La variación de existencias de cada detalle es `Cantidad × EfectoInventario`.

| Campo | Uso |
|---|---|
| `Movimiento.TipoMovimiento` | `Compra`, `InventarioInicial`, `Salida`, `DevolucionProveedor`, `Ajuste` o `Anulacion` (guardado como texto). |
| `Movimiento.UsuarioId` | Usuario autenticado que realizó la operación (claim `NameIdentifier`). |
| `Movimiento.FechaRegistro` | Fecha y hora del servidor, en UTC (`DateTime.UtcNow`). |
| `Movimiento.ProveedorId` | Proveedor de la compra o de la devolución (en la devolución se copia el de la compra). Nulo en los demás tipos. |
| `Movimiento.CompraOrigenId` | Compra a la que pertenece una devolución. Nulo en los demás tipos. |
| `Movimiento.MovimientoAnuladoId` | En una `Anulacion`, el movimiento original que revierte. Nulo en los demás tipos. |
| `Movimiento.Estado` | `Vigente` o `Anulado`. Solo cambia a `Anulado` el movimiento original; la anulación queda `Vigente`. |
| `DetalleMovimiento.Cantidad` | Siempre un entero mayor que cero. |
| `DetalleMovimiento.EfectoInventario` | `1` suma, `-1` descuenta. |

### Uso de los campos de texto

| Tipo | `ReferenciaDocumento` | `Motivo` |
|---|---|---|
| Compra / Inventario inicial | Referencia obligatoria (máx. 100) | Nulo |
| Salida | Nulo | Motivo obligatorio (máx. 200) |
| Devolución a proveedor | Nulo | Motivo obligatorio (máx. 300) |
| Ajuste | Nulo | Justificación obligatoria (máx. 300) |
| Anulación | Nulo | Motivo obligatorio (máx. 300) |

El sentido de un ajuste (aumento o disminución) se obtiene del `EfectoInventario` de su único detalle.

### Protección contra registros duplicados

Se agregó **`Movimiento.ClaveOperacion`** (`uniqueidentifier`, nulo) con índice único filtrado `IX_Movimientos_ClaveOperacion`. Guarda el identificador del formulario que originó el movimiento y evita que un doble clic o un reenvío aplique la misma operación dos veces. Los movimientos anteriores quedan con el valor nulo. El historial y los reportes pueden ignorar este campo.

La migración `AgregarClaveOperacionMovimiento` ya está incluida en el repositorio. Para instalar o actualizar, aplicar las migraciones pendientes con `Update-Database` en la Consola del Administrador de paquetes. No volver a generar esa migración. Consultar la configuración y el respaldo previo en el [README](../README.md).

### Reglas para reconstruir saldos

- El saldo de un producto es la suma de `Cantidad × EfectoInventario` de **todos** sus detalles, incluidos los movimientos anulados y sus anulaciones. No se debe excluir un movimiento por estar `Anulado`: su anulación ya contiene el efecto contrario.
- Para listar solo las operaciones "efectivas", filtre `Estado = Vigente` y `TipoMovimiento <> Anulacion`.
- Cantidad pendiente de devolver de una compra = cantidad comprada − cantidades de devoluciones **vigentes** con ese `CompraOrigenId`.

## Reglas implementadas

- **Entradas:** productos activos, cantidades enteras positivas, sin repetidos, referencia obligatoria; las compras requieren un proveedor activo. Un solo inventario inicial vigente por producto y solo antes de cualquier otro movimiento. Si se anuló y no hay más movimientos que su anulación, puede registrarse de nuevo.
- **Salidas:** productos activos, motivo obligatorio y disponibilidad verificada al confirmar. Si un producto no alcanza, se rechaza toda la salida y el mensaje indica cuál falló.
- **Devoluciones:** parten de una compra vigente y solo incluyen productos de esa compra, hasta la cantidad pendiente y las unidades disponibles. Se permiten productos y proveedores inactivos.
- **Ajustes:** solo Administrador; aumento o disminución; se permiten productos inactivos; se rechaza si deja existencias negativas.
- **Anulaciones:** solo Administrador; se rechazan movimientos ya anulados, anulaciones de anulaciones, operaciones que dejen existencias negativas y compras con devoluciones vigentes (primero deben anularse esas devoluciones).

## Seguridad

- Cada controlador usa `[Authorize(Policy = ...)]` con la política correspondiente de `PermisosSistema`. Cada servicio vuelve a verificar el permiso dentro de la transacción (`OperacionInventario`).
- `ManejadorPermiso` ya exige el rol Administrador para `RegistrarAjustes` y `AnularMovimientos`.
- El menú "Movimientos" solo muestra las opciones permitidas al usuario.
- Los formularios usan POST con `[ValidateAntiForgeryToken]`. La fecha y el responsable se toman del servidor. No hay acciones para editar existencias ni para borrar o editar movimientos.

## Integridad y concurrencia

- Cada operación guarda el movimiento, los detalles, las existencias y la auditoría en **una sola transacción**. Si algo falla (incluida la auditoría), no queda ningún cambio.
- Las operaciones de movimientos usan `READ COMMITTED` con bloqueos explícitos:
  - `sp_getapplock` sobre la clave del formulario: los reenvíos simultáneos se ejecutan uno tras otro y el segundo detecta el duplicado.
  - En compras, lectura del proveedor con `HOLDLOCK` antes de bloquear los productos. El bloqueo se conserva hasta el commit o rollback y evita que se desactive entre la validación y el guardado.
  - `UPDLOCK, HOLDLOCK, ROWLOCK` sobre los productos, en orden ascendente, antes de validar existencias.
  - Bloqueo de la compra (devoluciones y anulación de devoluciones) y del movimiento a anular. Orden: compra → movimiento → productos.
- Restricciones en la base de datos: `CK_Productos_ExistenciaActual` (≥ 0), índice único en `MovimientoAnuladoId` (no se puede anular dos veces) e índice único en `ClaveOperacion`.
- `OperacionInventario.EjecutarAsync` acepta un nivel de aislamiento opcional; su valor predeterminado es `Serializable`.

## Auditoría

`RegistrosAuditoria` con `EntidadAfectada = "Movimiento"` y `RegistroAfectadoId = MovimientoId`. Acciones: `RegistroCompra`, `RegistroInventarioInicial`, `RegistroSalida`, `RegistroDevolucionProveedor`, `RegistroAjuste`, `AnulacionMovimiento`.

## Pruebas automatizadas

Proyecto `Pruebas/SistemaInventario.Pruebas` (xUnit) contra **SQL Server real**. Crea la base `SistemaInventarioPruebas`, aplica las migraciones y la elimina y recrea en cada ejecución.

```
dotnet test Pruebas/SistemaInventario.Pruebas/SistemaInventario.Pruebas.csproj
```

Para usar otra instancia, defina la variable de entorno `SISTEMAINVENTARIO_PRUEBAS_BD` con una cadena de conexión cuyo nombre de base (`Initial Catalog` o `Database`) sea exactamente `SistemaInventarioPruebas`, sin distinguir mayúsculas. Cualquier otro catálogo se rechaza antes de abrir conexiones o eliminar datos; que otra parte de la cadena contenga "Pruebas" no basta.

Se incluyen pruebas de regresión para las cadenas con un catálogo no autorizado y para la desactivación concurrente del proveedor. Esta última pausa una compra después de validar el proveedor, comprueba que SQL Server rechace una desactivación con `LOCK_TIMEOUT 0` y verifica que sí pueda desactivarse después de confirmar la compra.

El seguimiento de los casos de aceptación está en la [matriz de requisitos](../Pruebas/NoFuncionales/Revision-requisitos.csv).

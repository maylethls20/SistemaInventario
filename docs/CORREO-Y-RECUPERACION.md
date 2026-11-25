# Correo electrónico y recuperación de cuenta

Ampliación solicitada el 25 de noviembre de 2026. El documento original excluye la recuperación en RF-001 y no exige correo en RF-003. Esta propuesta añade ambas capacidades sin cambiar el inicio de sesión por nombre de usuario. Debe incorporarse al documento académico como cambio de alcance.

## Comportamiento

- El administrador puede crear, consultar y editar un correo opcional de hasta 256 caracteres. Las cuentas sin correo siguen funcionando.
- Los correos se normalizan con Identity y son únicos, incluidos usuarios inactivos. Un índice SQL impide duplicados concurrentes. Varios usuarios pueden no tener correo.
- El correo no se considera confirmado por haberlo escrito un administrador. Cambiarlo elimina la confirmación e invalida sesiones y enlaces previos.
- Cuando se habilite el envío, la pantalla de ingreso ofrecerá «Confirmar mi correo electrónico» y «Olvidé mi contraseña».
- La confirmación requiere abrir un enlace recibido en ese buzón y confirmar con un POST; visitar el enlace no modifica la cuenta.
- La recuperación exige cuenta activa, al menos un rol y correo confirmado. No permite recuperar la contraseña original: establece una nueva.
- Enlaces de Identity protegidos con Data Protection, codificados para URL, válidos durante una hora. Cambiar SecurityStamp impide reutilizarlos después del primer éxito. Dos consumos simultáneos se serializan mediante SQL.
- Restablecer la contraseña invalida las sesiones en la siguiente solicitud y limpia el bloqueo por intentos fallidos. No reactiva cuentas desactivadas.
- El cambio y la auditoría se confirman en una transacción; si falla la auditoría, tampoco cambia la cuenta.
- Solicitar un enlace devuelve el mismo texto y estado HTTP para cuentas inexistentes, inactivas o sin condiciones. No devuelve tokens ni contraseñas al solicitante.
- Límite de 15 solicitudes por IP cada 15 minutos para las rutas de recuperación, sin cola. Los POST exigen antifalsificación. Las páginas no se almacenan en caché y usan Referrer-Policy: no-referrer.
- Las direcciones de los enlaces se construyen desde UrlPublica configurada, nunca desde el Host del cliente.

## Instalación en Visual Studio

La rama de esta ampliación parte del PR de movimientos corregido. Integrar primero ese PR; después integrar esta ampliación. No mezclar con el antiguo borrador de entradas.

1. Guardar los cambios locales y actualizar la rama correspondiente.
2. Respaldar la base antes de aplicar cambios de esquema.
3. En una consulta contra SistemaInventarioDB, verificar correos duplicados existentes:

```sql
SELECT NormalizedEmail, COUNT(*) AS Cantidad
FROM dbo.AspNetUsers
WHERE NormalizedEmail IS NOT NULL
GROUP BY NormalizedEmail
HAVING COUNT(*) > 1;
```

Si hay filas, corregir los correos con sus titulares antes de migrar. La migración no borra cuentas ni elige automáticamente a quién corresponde un correo.

4. En la Consola del Administrador de paquetes ejecutar `Update-Database`. La nueva migración `CorreoUnicoUsuarios` convierte EmailIndex en un índice único filtrado; Email, NormalizedEmail y EmailConfirmed ya existían en Identity. También se aplicará ClaveOperacion si todavía estaba pendiente.
5. Compilar y ejecutar. El correo está disponible en Usuarios; la recuperación permanece deshabilitada y sus rutas devuelven 404.

## Configurar el envío más adelante

No se incluyen credenciales ni se envían correos reales en las pruebas. La implementación SMTP requiere STARTTLS (normalmente puerto 587); no está pensada para proveedores que solo admiten OAuth o TLS implícito en 465. En esos casos debe adaptarse IEmisorCorreoCuenta al proveedor elegido.

Configurar estas claves mediante **Administrar secretos de usuario** en desarrollo y mediante el almacén de secretos del alojamiento en producción:

- `RecuperacionCuenta:UrlPublica`: URL HTTPS real del sistema, sin consulta ni fragmento.
- `RecuperacionCuenta:ServidorSmtp` y `RecuperacionCuenta:PuertoSmtp`.
- `RecuperacionCuenta:Remitente`: dirección autorizada por el proveedor.
- `RecuperacionCuenta:UsuarioSmtp` y `RecuperacionCuenta:ClaveSmtp`: credenciales de la aplicación de correo, nunca la contraseña de un usuario del inventario.
- `RecuperacionCuenta:Habilitada`: cambiar a true solo después de completar lo anterior.

La aplicación rechaza el inicio si se habilita con configuración incompleta. Esto no garantiza entregabilidad: hay que verificar SMTP, remitente, spam y recepción real al configurar el proveedor. Si falla un envío, la respuesta pública permanece genérica y se registra un aviso sin destinatario, enlace ni excepción del proveedor.

En el alojamiento se deben conservar y proteger las claves de ASP.NET Data Protection; si se pierden, dejan de funcionar los enlaces pendientes y las cookies. Varias instancias necesitan compartir las claves. El límite por IP es local a cada instancia; tras un proxy deben configurarse proxies confiables y límites en el alojamiento. No activar registro de cuerpos ni de consultas completas de las rutas con tokens.

## Verificaciones

La suite usa únicamente SistemaInventarioPruebas y un emisor en memoria: no contacta SMTP. Comprueba confirmación, restablecimiento, expiración, cuenta incorrecta, manipulación, repetición y concurrencia de enlaces, desactivación, falta de roles, cambio de correo, contraseñas débiles, bloqueo, unicidad SQL y reversión si falla la auditoría. La credencial pública de las cuentas de prueba solo existe en esa base desechable.

La configuración del envío real y su comprobación con un buzón pertenecen a una fase posterior, tal como se solicitó.

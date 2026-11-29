# Correo de usuarios

El administrador puede agregar, consultar, editar o quitar el correo de una cuenta. Es opcional, admite hasta 256 caracteres y debe tener un formato válido. Se eliminan los espacios al inicio y al final; no se permiten duplicados aunque cambien las mayúsculas. Varias cuentas pueden quedar sin correo.

El correo es un dato de contacto. No se incluye recuperación de contraseña, confirmación de correo ni envío de mensajes. El acceso continúa con nombre de usuario y contraseña. Se retiraron las pantallas, servicios y configuración de recuperación; no basta con activar una opción para habilitarla.

## Base de datos

Se conserva la migración `CorreoUnicoUsuarios` y el índice único filtrado de `NormalizedEmail`. Si ya se aplicó, no se requiere otra migración. Los correos y contraseñas existentes se conservan. Las columnas estándar de Identity, como `EmailConfirmed`, permanecen en la base, pero no se muestran como una tarea pendiente ni condicionan el ingreso.

Antes de aplicar la migración en una instalación antigua, revisar los duplicados:

```sql
SELECT NormalizedEmail, COUNT(*) AS Cantidad
FROM dbo.AspNetUsers
WHERE NormalizedEmail IS NOT NULL
GROUP BY NormalizedEmail
HAVING COUNT(*) > 1;
```

## Escrito

El archivo `REQUISITOS-ACTUALIZADOS.docx` conserva el formato del documento original. RF-001 mantiene excluida la recuperación y RF-003 incorpora el correo opcional, su formato, unicidad y criterios de aceptación. No se agregan RF-023 ni RF-024. Si se copiaron esos requisitos de la propuesta anterior a otra versión del escrito, deben retirarse.

## Prueba manual

1. Crear usuarios con correo válido y sin correo; ambos deben poder iniciar sesión.
2. Intentar un correo inválido o repetido, también en mayúsculas: debe rechazarse.
3. Editar o quitar el correo y comprobar el listado. No debe aparecer «Pendiente de confirmar».
4. Revisar que el acceso no ofrezca recuperación ni confirmación y que las antiguas rutas `/Recuperacion/...` respondan 404 al abrirlas y rechacen las solicitudes POST (405).

## Validación

Compilación sin errores ni advertencias, 102 pruebas automatizadas aprobadas (9 de correo) y 24 comprobaciones en Chromium. Se verificaron creación, edición, eliminación del correo, duplicados, acceso sin confirmación, conservación de contraseñas, invalidación de sesiones y rutas retiradas, incluso con la antigua opción de recuperación activada. Las pruebas usaron una base aislada.

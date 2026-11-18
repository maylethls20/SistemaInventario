# Paquete de inventario

[Descargar Inventario.zip](./Inventario.zip?raw=true)

Este archivo contiene los 47 archivos de aplicación preparados sobre el commit `8ddd64855b686627098def1ed53e3e6da107f246` de `feature/base-datos`, además del instalador con respaldo, documentación y pruebas.

1. Descargue el ZIP. Si GitHub abre la ficha del archivo, pulse **Download raw file**.
2. Extraiga el ZIP fuera de la carpeta de su proyecto.
3. Detenga la aplicación en Visual Studio.
4. Abra PowerShell dentro de `BloqueInventario` y ejecute:

```powershell
.\Aplicar.ps1 -Proyecto "C:\LenguajesAvanzados\SistemaInventario"
```

5. Compile con Ctrl + Mayús + B y ejecute con F5.

El instalador respalda los archivos existentes y se detiene si encuentra cambios locales incompatibles. No cambia appsettings.json ni agrega migraciones. Revise LEEME.md y PRUEBAS.md dentro del ZIP.

Esta rama sirve para entregar el paquete. Los cambios de aplicación están dentro del ZIP; no se han integrado en `feature/base-datos` ni en `main`. No es necesario cambiar de rama en Visual Studio para instalarlo.

Verificación: compilación sin errores ni advertencias, 34 comprobaciones de integración con SQL Server, 27 en Chromium y 6 del instalador/restauración en PowerShell 7 sobre Linux. Quedan pendientes movimientos, reportes e integración WCF.

SHA-256 del ZIP: `50b518cf77e6bec4c0a4457573b285c3731e97dbcc48e4fd54cb7f3af20312e5`.

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { abrir, ingresar, guardar, baseUrl, carpeta } = require('./comun.cjs');

(async () => {
    const browser = await abrir();
    const contexto = await browser.newContext({ viewport: { width: 1440, height: 1000 } });
    const p = await contexto.newPage();
    let comprobaciones = 0;
    const errores = []; p.on('pageerror', e => errores.push(e.message));
    function comprobar(condicion, nombre) { assert.ok(condicion, nombre); comprobaciones++; console.log('OK', nombre); }
    async function abrirPanel(pagina = p) { await pagina.getByRole('button', { name: 'Accesibilidad', exact: true }).click(); }
    try {
        await p.goto(baseUrl + '/Cuenta/Login');
        comprobar(await p.locator('html').getAttribute('data-tema') === 'claro', 'Apariencia inicial clara');
        await abrirPanel();
        await p.getByLabel('Modo oscuro', { exact: true }).focus();
        await p.keyboard.press('Space');
        comprobar(await p.locator('html').getAttribute('data-tema') === 'oscuro', 'Activar modo oscuro con teclado');
        comprobar(await p.locator('html').evaluate(e => getComputedStyle(e).colorScheme) === 'dark', 'Controles nativos con tema oscuro');
        await p.keyboard.press('Escape');
        await p.reload();
        comprobar(await p.locator('html').getAttribute('data-tema') === 'oscuro', 'Persiste al recargar');
        await ingresar(p);
        await p.goto(baseUrl + '/Roles');
        comprobar(await p.locator('html').getAttribute('data-tema') === 'oscuro', 'Persiste al iniciar sesión y navegar');
        const q = await contexto.newPage(); await q.goto(baseUrl + '/');
        await abrirPanel();
        await p.getByLabel('Contraste alto', { exact: true }).check();
        await q.waitForFunction(() => document.documentElement.dataset.contraste === 'alto');
        comprobar(await q.locator('html').getAttribute('data-tema') === 'oscuro', 'Sincroniza preferencias entre pestañas');
        comprobar(await p.locator('body').evaluate(e => getComputedStyle(e).backgroundColor) === 'rgb(0, 0, 0)', 'Contraste alto combinado con modo oscuro');
        await p.getByLabel('Tamaño del texto').selectOption('muy-grande');
        await p.getByLabel('Subrayar enlaces', { exact: true }).check();
        for (const ancho of [1440, 768, 390, 320]) {
            await p.setViewportSize({ width: ancho, height: 900 });
            comprobar(await p.evaluate(() => document.documentElement.scrollWidth <= innerWidth), 'Sin desbordamiento con texto 150 % a ' + ancho + ' px');
            const caja = await p.locator('#panel-accesibilidad').boundingBox();
            comprobar(caja.x >= 0 && caja.x + caja.width <= ancho && caja.y + caja.height <= 900, 'Panel visible a ' + ancho + ' px');
        }
        fs.mkdirSync(carpeta, { recursive: true });
        await p.screenshot({ path: path.join(carpeta, 'oscuro-movil.png'), animations: 'disabled' });
        await p.setViewportSize({ width: 1440, height: 1000 });
        await p.getByLabel('Tamaño del texto').selectOption('normal');
        await p.getByLabel('Contraste alto', { exact: true }).uncheck();
        await p.getByLabel('Subrayar enlaces', { exact: true }).uncheck();
        await p.screenshot({ path: path.join(carpeta, 'oscuro-escritorio.png'), animations: 'disabled' });
        await p.emulateMedia({ media: 'print' });
        comprobar(await p.locator('body').evaluate(e => getComputedStyle(e).backgroundColor) === 'rgb(255, 255, 255)', 'La impresión conserva fondo claro');
        comprobar(await p.locator('body').evaluate(e => getComputedStyle(e).color) === 'rgb(32, 43, 58)', 'La impresión conserva texto oscuro');
        await p.emulateMedia({ media: 'screen' });
        await p.getByRole('button', { name: 'Restablecer', exact: true }).click();
        comprobar(!await p.getByLabel('Modo oscuro', { exact: true }).isChecked(), 'Restablecer desmarca modo oscuro');
        await p.reload();
        comprobar(await p.locator('html').getAttribute('data-tema') === 'claro', 'Restablecer guarda el tema claro');
        await p.evaluate(() => localStorage.setItem('inventario.accesibilidad', JSON.stringify({ texto: 'grande', contraste: true })));
        await p.reload();
        comprobar(await p.locator('html').getAttribute('data-texto') === 'grande' && await p.locator('html').getAttribute('data-tema') === 'claro', 'Compatible con preferencias anteriores');
        await p.evaluate(() => localStorage.setItem('inventario.accesibilidad', '{incorrecto'));
        await p.reload();
        comprobar(await p.locator('html').getAttribute('data-tema') === 'claro', 'Recupera valores iniciales ante datos inválidos');
        const bloqueado = await browser.newContext();
        await bloqueado.addInitScript(() => { Storage.prototype.setItem = () => { throw new Error('Bloqueado'); }; });
        const b = await bloqueado.newPage(); await b.goto(baseUrl + '/Cuenta/Login');
        await abrirPanel(b); await b.getByLabel('Modo oscuro', { exact: true }).check();
        comprobar(await b.locator('html').getAttribute('data-tema') === 'oscuro' && (await b.locator('#estado-accesibilidad').innerText()).includes('no permite guardarlas'), 'Aplica modo oscuro aunque el navegador impida guardarlo');
        comprobar(errores.length === 0, 'Sin errores JavaScript');
        guardar('modo-oscuro-' + (process.env.INVENTARIO_NAVEGADOR || 'chromium'), { navegador: browser.version(), comprobaciones, correcto: true });
        console.log('TOTAL', comprobaciones);
    } finally { await browser.close(); }
})().catch(e => { console.error(e); process.exitCode = 1; });

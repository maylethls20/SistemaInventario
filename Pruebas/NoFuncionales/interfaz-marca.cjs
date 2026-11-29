const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { abrir, ingresar, guardar, baseUrl, carpeta } = require('./comun.cjs');

(async () => {
    const browser = await abrir();
    const p = await browser.newPage({ viewport: { width: 1440, height: 1000 } });
    const errores = []; p.on('pageerror', e => errores.push(e.message));
    let comprobaciones = 0;
    function comprobar(condicion, nombre) { assert.ok(condicion, nombre); comprobaciones++; console.log('OK', nombre); }
    async function analizar(nombre) {
        if (process.argv.includes('--sin-analisis')) return;
        await p.addScriptTag({ path: require.resolve('axe-core/axe.min.js') });
        const fallos = await p.evaluate(async () => (await axe.run(document, {
            runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21aa', 'wcag22aa'] }
        })).violations.map(v => ({ regla: v.id, elementos: v.nodes.map(n => n.target) })));
        comprobar(fallos.length === 0, nombre + ': ' + JSON.stringify(fallos));
    }
    async function tema(oscuro) {
        await p.evaluate(oscuro => localStorage.setItem('inventario.accesibilidad', JSON.stringify({ oscuro })), oscuro);
        await p.reload();
    }
    try {
        fs.mkdirSync(carpeta, { recursive: true });
        await p.goto(baseUrl + '/Cuenta/Login');
        comprobar((await p.title()).includes('TecnoSystem RoxMay'), 'Nombre en el título');
        comprobar(await p.locator('#titulo-login').evaluate(e => getComputedStyle(e).textAlign) === 'center', 'Encabezado de acceso centrado');
        comprobar((await p.locator('footer').innerText()).includes('Todos los derechos reservados'), 'Aviso de derechos');
        comprobar(await p.locator('.app-brand .bi-pc-display').count() === 1, 'Icono de Bootstrap en la marca');
        comprobar(await p.locator('main img').count() === 0, 'Sin fotografías decorativas');
        await analizar('Acceso claro');
        await p.screenshot({ path: path.join(carpeta, 'roxmay-login.png'), animations: 'disabled' });
        await tema(true); await analizar('Acceso oscuro');
        await p.screenshot({ path: path.join(carpeta, 'roxmay-login-oscuro.png'), animations: 'disabled' });
        await p.setViewportSize({ width: 320, height: 900 });
        comprobar(await p.evaluate(() => document.documentElement.scrollWidth <= innerWidth), 'Acceso a 320 px sin desbordamiento');
        await analizar('Acceso móvil oscuro');
        for (const [usuario, grupos] of [['admin.pruebas', 4], ['encargado.pruebas', 3], ['consulta.pruebas', 2]]) {
            await p.setViewportSize({ width: 1440, height: 1000 });
            await ingresar(p, usuario);
            await tema(false);
            comprobar(await p.locator('.sidebar-group').count() === grupos, 'Grupos permitidos: ' + usuario);
            comprobar(await p.locator('.sidebar-group[open]').count() === 1, 'Inicio abre solo Inventario: ' + usuario);
            comprobar(await p.locator('.app-header').getByRole('button', { name: 'Cerrar sesión', exact: true }).count() === 0, 'Salida fuera de la cabecera');
            const salida = p.locator('.sidebar-account').getByRole('button', { name: 'Cerrar sesión', exact: true });
            comprobar(await salida.isVisible(), 'Salida lateral visible: ' + usuario);
            const caja = await salida.boundingBox();
            comprobar(caja.x < 238 && caja.y > 850 && caja.y + caja.height <= 1000, 'Salida abajo a la izquierda: ' + usuario);
            const grupo = p.locator('.sidebar-group').last();
            const resumen = grupo.locator('summary');
            await resumen.focus(); await p.keyboard.press('Enter');
            comprobar(await grupo.evaluate(e => e.open), 'Abrir sección con teclado');
            await p.keyboard.press('Enter');
            comprobar(!await grupo.evaluate(e => e.open), 'Cerrar sección con teclado');
            await analizar('Inicio claro: ' + usuario);
            await tema(true);
            await analizar('Inicio oscuro: ' + usuario);
            if (usuario === 'admin.pruebas') {
                comprobar(await p.locator('main img').count() === 0, 'Sin fotografías decorativas');
                await p.screenshot({ path: path.join(carpeta, 'roxmay-inicio-oscuro.png'), animations: 'disabled' });
                await p.goto(baseUrl + '/Roles');
                comprobar(await p.getByRole('link', { name: 'Roles y permisos', exact: true }).getAttribute('aria-current') === 'page', 'Página activa marcada');
                comprobar(await p.locator('details').filter({ has: p.getByRole('link', { name: 'Roles y permisos', exact: true }) }).evaluate(e => e.open), 'Grupo de la página actual abierto');
            }
            for (const ancho of [390, 320]) {
                await p.setViewportSize({ width: ancho, height: 900 });
                await p.reload();
                const menu = p.getByRole('button', { name: 'Mostrar u ocultar el menú' });
                await menu.focus(); await p.keyboard.press('Enter');
                await salida.waitFor({ state: 'visible' });
                comprobar(await p.evaluate(() => document.documentElement.scrollWidth <= innerWidth), 'Menú sin desbordamiento a ' + ancho + ': ' + usuario);
                comprobar(await salida.isVisible(), 'Salida disponible dentro del menú móvil');
                await analizar('Menú móvil a ' + ancho + ': ' + usuario);
            }
            await salida.click();
            await p.waitForURL('**/Cuenta/Login');
            await p.goto(baseUrl + '/Existencias');
            comprobar(new URL(p.url()).pathname === '/Cuenta/Login', 'Salir bloquea páginas protegidas: ' + usuario);
        }
        comprobar(errores.length === 0, 'Sin errores JavaScript');
        guardar('interfaz-marca-' + (process.env.INVENTARIO_NAVEGADOR || 'chromium'), {
            navegador: browser.version(), comprobaciones, analisisAutomatico: !process.argv.includes('--sin-analisis'), correcto: true
        });
        console.log('TOTAL', comprobaciones);
    } finally { await browser.close(); }
})().catch(e => { console.error(e); process.exitCode = 1; });

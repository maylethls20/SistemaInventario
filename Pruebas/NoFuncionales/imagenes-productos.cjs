const assert = require('node:assert/strict');
const { abrir, ingresar, guardar, baseUrl } = require('./comun.cjs');

// Dos PNG de un píxel, usados solo como archivos de prueba, nunca como imágenes predeterminadas.
const azul = Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGMwitryHwAEQgJAt0HK3wAAAABJRU5ErkJggg==', 'base64');
const rojo = Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGPYYmT0HwAEzgIYP6luJAAAAABJRU5ErkJggg==', 'base64');

(async () => {
    const browser = await abrir();
    const contexto = await browser.newContext({ viewport: { width: 1440, height: 1000 } });
    const p = await contexto.newPage();
    const codigo = 'FOTO-' + Date.now();
    let comprobaciones = 0;
    function comprobar(condicion, nombre) { assert.ok(condicion, nombre); comprobaciones++; console.log('OK', nombre); }
    async function listado() { await p.goto(baseUrl + '/Productos?Buscar=' + codigo); }
    async function guardarProducto() {
        await p.getByRole('button', { name: 'Guardar', exact: true }).click();
        await p.waitForURL(u => u.pathname === '/Productos');
        await listado();
    }
    async function subir(buffer, name = 'foto.png') {
        await p.getByLabel('Imagen del producto', { exact: true }).setInputFiles({ name, mimeType: 'image/png', buffer });
    }
    async function imagenVisible() {
        const foto = p.locator('main .product-thumbnail');
        await foto.evaluate(e => e.decode());
        comprobar(await foto.evaluate(e => e.naturalWidth === 1), 'Miniatura válida visible');
        return foto.getAttribute('src');
    }
    try {
        await ingresar(p);
        await p.goto(baseUrl + '/Productos/Crear');
        await p.getByLabel('Código', { exact: true }).fill(codigo);
        await p.getByLabel('Nombre', { exact: true }).fill('Prueba imagen individual');
        await p.locator('#CategoriaId').selectOption(await p.locator('#CategoriaId option').nth(1).getAttribute('value'));
        await p.locator('#MarcaId').selectOption(await p.locator('#MarcaId option').nth(1).getAttribute('value'));
        await subir(azul); await guardarProducto();
        const original = await imagenVisible();
        const editar = await p.getByRole('link', { name: 'Editar Prueba imagen individual', exact: true }).getAttribute('href');
        const respuesta = await contexto.request.get(baseUrl + original);
        comprobar(respuesta.status() === 200 && respuesta.headers()['content-type'] === 'image/png', 'Imagen protegida con tipo correcto');
        comprobar(respuesta.headers()['x-content-type-options'] === 'nosniff' && respuesta.headers()['cache-control'].includes('no-store'), 'Sin interpretación HTML ni caché pública');
        const anonimo = await browser.newContext();
        const sinSesion = await anonimo.request.get(baseUrl + original, { maxRedirects: 0 });
        comprobar(sinSesion.status() === 302 && sinSesion.headers().location.includes('/Cuenta/Login'), 'Sin sesión no se entrega la imagen');
        await anonimo.close();
        await p.goto(baseUrl + editar);
        await p.getByLabel('Nombre', { exact: true }).fill('Prueba foto conservada');
        await guardarProducto();
        comprobar(await imagenVisible() === original, 'Editar otros datos conserva la foto');
        await p.goto(baseUrl + editar);
        await subir(Buffer.from('<html><script>alert(1)</script></html>'));
        await p.getByRole('button', { name: 'Guardar', exact: true }).click();
        await p.locator('.validation-summary-errors').waitFor();
        comprobar((await p.locator('.validation-summary-errors').innerText()).includes('JPG o PNG'), 'Archivo falso rechazado en español');
        await listado(); comprobar(await imagenVisible() === original, 'Rechazo conserva la imagen anterior');
        await p.goto(baseUrl + editar);
        await subir(Buffer.alloc(2 * 1024 * 1024 + 1));
        await p.getByRole('button', { name: 'Guardar', exact: true }).click();
        await p.locator('.validation-summary-errors').waitFor();
        comprobar((await p.locator('.validation-summary-errors').innerText()).includes('2 MB'), 'Archivo mayor de 2 MB rechazado');
        await subir(rojo); await guardarProducto();
        comprobar(await imagenVisible() !== original, 'Reemplazar renueva la imagen');
        await p.goto(baseUrl + editar);
        await p.evaluate(() => localStorage.setItem('inventario.accesibilidad', JSON.stringify({ oscuro: true })));
        await p.reload(); await p.setViewportSize({ width: 320, height: 900 });
        comprobar(await p.evaluate(() => document.documentElement.scrollWidth <= innerWidth), 'Edición con foto usable en móvil oscuro');
        if (!process.argv.includes('--sin-analisis')) {
            await p.addScriptTag({ path: require.resolve('axe-core/axe.min.js') });
            const fallos = await p.evaluate(async () => (await axe.run(document, {
                runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21aa', 'wcag22aa'] }
            })).violations.map(v => ({ regla: v.id, nodos: v.nodes.map(n => n.target) })));
            comprobar(fallos.length === 0, 'Formulario con imagen accesible: ' + JSON.stringify(fallos));
        }
        const consulta = await browser.newContext(); const q = await consulta.newPage();
        await ingresar(q, 'consulta.pruebas'); await q.goto(baseUrl + '/Productos?Buscar=' + codigo);
        comprobar(await q.locator('main .product-thumbnail').count() === 1, 'Consulta puede ver la foto');
        comprobar((await q.goto(baseUrl + editar)).status() === 403, 'Consulta no puede editar la foto');
        await consulta.close();
        await p.getByLabel('Quitar imagen actual', { exact: true }).check();
        await guardarProducto();
        comprobar(await p.locator('main .product-thumbnail').count() === 0 && await p.getByText('Sin imagen', { exact: true }).count() === 1, 'Quitar deja texto sin imagen predeterminada');
        comprobar((await contexto.request.get(baseUrl + original)).status() === 404, 'Imagen eliminada deja de estar disponible');
        guardar('imagenes-productos-' + (process.env.INVENTARIO_NAVEGADOR || 'chromium'), { navegador: browser.version(), comprobaciones, correcto: true });
        console.log('TOTAL', comprobaciones);
    } finally { await browser.close(); }
})().catch(e => { console.error(e); process.exitCode = 1; });

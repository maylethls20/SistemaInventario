const assert = require('node:assert/strict');
const { abrir, ingresar, guardar, equipo, baseUrl } = require('./comun.cjs');
const rutas = ['/', '/Existencias', '/Productos', '/Productos/Crear', '/Usuarios', '/Usuarios/Crear',
    '/Roles', '/Roles/Crear', '/Categorias', '/Categorias/Crear', '/Marcas', '/Marcas/Crear',
    '/Proveedores', '/Proveedores/Crear', '/Entradas/Registrar', '/Salidas/Registrar',
    '/Devoluciones', '/Ajustes/Registrar', '/Anulaciones', '/Historial', '/Compras', '/Reportes', '/Alertas', '/Auditoria', '/Home/Privacy'];

(async () => {
    const browser = await abrir();
    const resultados = [];
    try {
        const pagina = await browser.newPage({ viewport: { width: 1440, height: 1000 } });
        const oscuro = process.argv.includes('--oscuro');
        const contraste = process.argv.includes('--contraste-alto');
        // Preparar las preferencias antes de cargar cualquier vista.
        await pagina.addInitScript(({ oscuro, contraste }) => {
            localStorage.setItem('inventario.accesibilidad', JSON.stringify({ oscuro, contraste }));
        }, { oscuro, contraste });
        async function evaluar(ruta) {
            const respuesta = await pagina.goto(baseUrl + ruta);
            assert.equal(respuesta.status(), 200, ruta);
            await pagina.addScriptTag({ path: require.resolve('axe-core/axe.min.js') });
            const datos = await pagina.evaluate(async () => {
                const r = await axe.run(document, { runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21aa', 'wcag22aa'] } });
                return { fallos: r.violations.map(v => ({ regla: v.id, impacto: v.impact, descripcion: v.help,
                    elementos: v.nodes.map(n => ({ selector: n.target, detalle: n.failureSummary })) })),
                    revisarManualmente: r.incomplete.map(v => v.id) };
            });
            resultados.push({ ruta, ancho: pagina.viewportSize().width, ...datos });
            console.log(ruta, datos.fallos.length + ' fallos automáticos');
        }
        await evaluar('/Cuenta/Login');
        await pagina.keyboard.press('Tab');
        assert.ok(await pagina.getByRole('link', { name: 'Saltar al contenido' }).evaluate(e => e === document.activeElement));
        await pagina.keyboard.press('Enter');
        assert.ok(await pagina.locator('main').evaluate(e => e === document.activeElement));
        await ingresar(pagina);
        for (const ruta of rutas) await evaluar(ruta);
        await pagina.setViewportSize({ width: 390, height: 844 });
        for (const ruta of ['/Productos', '/Usuarios/Crear', '/Entradas/Registrar', '/Salidas/Registrar']) await evaluar(ruta);
        await pagina.getByRole('button', { name: 'Mostrar u ocultar el menú' }).focus();
        await pagina.keyboard.press('Enter');
        await pagina.getByRole('navigation', { name: 'Navegación principal' }).waitFor();
        const informe = { requisito: 'RNF-002', ...equipo(browser), oscuro, contraste, axe: require('axe-core/package.json').version,
            alcance: 'Pantallas indicadas, contraste automático, etiquetas y nombres; salto al contenido y menú móvil con teclado. Falta aceptación con lector de pantalla.', resultados };
        guardar('accesibilidad' + (oscuro ? '-oscuro' : '') + (contraste ? '-contraste' : ''), informe);
        assert.ok(resultados.every(r => r.fallos.length === 0), 'Hay fallos de accesibilidad; consulte el informe.');
    } finally { await browser.close(); }
})().catch(e => { console.error(e.message); process.exitCode = 1; });


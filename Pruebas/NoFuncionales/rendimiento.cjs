const assert = require('node:assert/strict');
const { abrir, ingresar, presentado, guardar, equipo, baseUrl } = require('./comun.cjs');

(async () => {
    const navegador = await abrir();
    const resultados = [];
    try {
        const paginas = await Promise.all(Array.from({ length: 5 }, async (_, i) => {
            const contexto = await navegador.newContext();
            const p = await contexto.newPage();
            await ingresar(p, `consulta.rnf${i + 1}`);
            await p.goto(baseUrl + '/Existencias');
            assert.equal(await p.locator('main tbody tr').count(), 1000, 'Prepare exactamente 1.000 productos antes de medir.');
            await p.goto(baseUrl + '/Productos');
            return p;
        }));
        // Veinte rondas de cinco usuarios: se inicia cada ronda conjuntamente.
        for (let ronda = 0; ronda < 20; ronda++) {
            await Promise.all(paginas.map(async (p, usuario) => {
                const tipo = ronda % 3;
                if (tipo === 2) {
                    await p.goto(baseUrl + '/Productos');
                    await p.getByLabel('Código o nombre').fill(`RNF-${ronda % 2 ? '00' : '01'}`);
                }
                const inicio = performance.now();
                let correcto = true;
                if (tipo === 2) {
                    const respuesta = p.waitForResponse(r => r.url().includes('/Productos/Buscar?'));
                    await p.getByRole('button', { name: 'Buscar', exact: true }).click();
                    correcto = (await respuesta).ok();
                    await p.getByText('Resultados actualizados.', { exact: true }).waitFor();
                } else {
                    const ruta = tipo === 0 ? '/Existencias' : `/Productos?Buscar=RNF-0&Activo=true&Pagina=${ronda % 5 + 1}`;
                    correcto = (await p.goto(baseUrl + ruta, { waitUntil: 'domcontentloaded' })).ok();
                    await p.locator('main tbody tr').first().waitFor();
                }
                await presentado(p);
                resultados.push({ consulta: ronda * 5 + usuario + 1, usuario: usuario + 1,
                    tipo: ['existencias', 'filtros', 'ajax'][tipo], milisegundos: +(performance.now() - inicio).toFixed(2), correcto });
            }));
        }
        const informe = { requisito: 'RNF-003', ...equipo(navegador), productos: 1000, usuarios: 5,
            condiciones: 'Sesiones iniciadas y consultas precalentadas; incluye solicitud, DOM y dos cuadros de presentación. Sin limitar CPU o red.',
            maximoMs: Math.max(...resultados.map(r => r.milisegundos)), resultados: resultados.sort((a,b) => a.consulta-b.consulta) };
        informe.cumple = resultados.length === 100 && resultados.every(r => r.correcto && r.milisegundos <= 2000);
        guardar('rendimiento', informe);
        console.log(`100 consultas; máximo ${informe.maximoMs} ms; cumple: ${informe.cumple}`);
        assert.ok(informe.cumple, 'Alguna consulta superó dos segundos o falló. Revise el informe.');
    } finally { await navegador.close(); }
})().catch(e => { console.error(e.message); process.exitCode = 1; });

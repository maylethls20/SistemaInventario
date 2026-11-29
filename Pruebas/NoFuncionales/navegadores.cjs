const assert = require('node:assert/strict');
const { abrir, ingresar, guardar, equipo, baseUrl } = require('./comun.cjs');

(async () => {
    const browser = await abrir();
    const casos = [];
    const p = await browser.newPage({ viewport: { width: 1440, height: 1000 } });
    const oscuro = process.argv.includes('--oscuro');
    if (oscuro) await p.addInitScript(() => localStorage.setItem('inventario.accesibilidad', JSON.stringify({ oscuro: true })));
    p.setDefaultTimeout(15000);
    const navegador = process.env.INVENTARIO_NAVEGADOR || 'chromium';
    const referencia = 'RNF-' + navegador + '-' + Date.now();
    async function caso(nombre, accion) {
        try { await accion(); casos.push({ nombre, correcto: true }); console.log('OK', nombre); }
        catch (e) { casos.push({ nombre, correcto: false, error: e.message }); throw e; }
    }
    async function ir(ruta) { assert.equal((await p.goto(baseUrl + ruta)).status(), 200, ruta); }
    async function saldo() {
        await ir('/Existencias');
        return Number(await p.locator('main tbody tr').filter({ has: p.getByRole('cell', { name: 'RNF-0001', exact: true }) }).locator('td').nth(4).innerText());
    }
    async function tabHasta(selector) {
        for(let i=0;i<300;i++) {
            if(await selector.evaluate(e=>e===document.activeElement)) return;
            await p.keyboard.press('Tab');
        }
        throw Error('No se alcanzó el control con Tab.');
    }
    try {
        await caso('Inicio de sesión', () => ingresar(p));
        const inicial = await saldo();
        for(const ruta of ['/Productos','/Usuarios','/Roles','/Categorias','/Marcas','/Proveedores','/Entradas/Registrar',
            '/Salidas/Registrar','/Devoluciones','/Ajustes/Registrar','/Anulaciones','/Historial','/Compras','/Reportes','/Alertas','/Auditoria']) {
            await caso('Pantalla '+ruta, async()=>{
                await ir(ruta);
                assert.ok(await p.evaluate(()=>document.documentElement.scrollWidth<=innerWidth));
                assert.ok(await p.locator('main h1').isVisible());
            });
        }
        await caso('Paginación Ajax conserva el foco de teclado', async()=>{
            await ir('/Productos');
            await tabHasta(p.getByRole('link',{name:'Siguiente',exact:true}));
            await p.keyboard.press('Enter');
            await p.getByText('Resultados actualizados.',{exact:true}).waitFor();
            assert.ok(await p.locator('#resultados-productos').evaluate(e=>e===document.activeElement));
            assert.match(await p.locator('#resultados-productos').innerText(),/Página 2/);
        });
        await caso('Compra registrada usando solo teclado', async()=>{
            await ir('/Entradas/Registrar');
            await tabHasta(p.locator('#ProveedorId'));
            await p.keyboard.press('Home'); await p.keyboard.press('ArrowDown');
            await p.keyboard.press('Tab'); await p.keyboard.type(referencia);
            await tabHasta(p.locator('#Lineas_0__ProductoId'));
            await p.keyboard.press('Home'); await p.keyboard.press('ArrowDown');
            await p.keyboard.press('Tab'); await p.keyboard.type('10');
            const boton=p.getByRole('button',{name:'Registrar entrada',exact:true});
            await tabHasta(boton);
            assert.ok(await boton.evaluate(e=>getComputedStyle(e).outlineStyle!=='none'), 'Debe verse el foco del botón.');
            await p.keyboard.press('Enter');
            await p.locator('main .alert-success').waitFor();
            assert.equal(await saldo(),inicial+10);
        });
        let producto;
        await caso('Salida y rechazo por cantidad insuficiente', async()=>{
            await ir('/Salidas/Registrar');
            producto=await p.locator('#Lineas_0__ProductoId option').nth(1).getAttribute('value');
            await p.locator('#Lineas_0__ProductoId').selectOption(producto);
            await p.getByLabel('Motivo',{exact:true}).fill(referencia);
            await p.locator('#Lineas_0__Cantidad').fill('1000000');
            await p.getByRole('button',{name:'Registrar salida',exact:true}).click();
            await p.locator('.validation-summary-errors').waitFor();
            assert.match(await p.locator('.validation-summary-errors').innerText(),/existenc|disponib/i);
            await p.locator('#Lineas_0__Cantidad').fill('3');
            await p.getByRole('button',{name:'Registrar salida',exact:true}).click();
            await p.locator('main .alert-success').waitFor();
            assert.equal(await saldo(),inicial+7);
        });
        await caso('Devolución vinculada a la compra', async()=>{
            await ir('/Devoluciones?Buscar='+encodeURIComponent(referencia));
            await p.locator('main a[href*="/Devoluciones/Registrar/"]').first().click();
            await p.locator('#Lineas_0__Cantidad').fill('2');
            await p.getByLabel('Motivo',{exact:true}).fill(referencia);
            await p.getByRole('button',{name:'Registrar devolución',exact:true}).click();
            await p.locator('main .alert-success').waitFor();
            assert.equal(await saldo(),inicial+5);
        });
        await caso('Ajuste y anulación conservan el saldo', async()=>{
            await ir('/Ajustes/Registrar');
            await p.locator('#ProductoId').selectOption(producto);
            await p.getByLabel('Aumento',{exact:true}).check();
            await p.getByLabel('Cantidad',{exact:true}).fill('2');
            await p.locator('#Justificacion').fill(referencia);
            await p.getByRole('button',{name:'Registrar ajuste',exact:true}).click();
            await p.locator('main .alert-success').waitFor();
            assert.equal(await saldo(),inicial+7);
            await ir('/Anulaciones?Tipo=Ajuste');
            await p.locator('main tbody tr').filter({hasText:referencia}).getByRole('link').click();
            await p.getByLabel('Motivo de la anulación',{exact:true}).fill('Comprobación de anulación');
            await p.getByRole('button',{name:'Confirmar anulación',exact:true}).click();
            await p.locator('main .alert-success').waitFor();
            assert.equal(await saldo(),inicial+5);
        });
        await caso('Menú móvil y formularios utilizables', async()=>{
            await p.setViewportSize({width:390,height:844}); await ir('/Productos');
            const boton=p.getByRole('button',{name:'Mostrar u ocultar el menú'});
            await tabHasta(boton); await p.keyboard.press('Enter');
            await p.getByRole('navigation',{name:'Navegación principal'}).waitFor();
            for(const ruta of ['/Productos','/Usuarios/Crear','/Entradas/Registrar']) {
                await ir(ruta); assert.ok(await p.evaluate(()=>document.documentElement.scrollWidth<=innerWidth));
            }
        });
        await caso('Cierre de sesión', async()=>{
            // En pantallas pequeñas la salida se encuentra dentro del menú lateral.
            if (!await p.getByRole('button',{name:'Cerrar sesión',exact:true}).isVisible())
                await p.getByRole('button',{name:'Mostrar u ocultar el menú'}).click();
            await p.getByRole('button',{name:'Cerrar sesión',exact:true}).click();
            await p.waitForURL('**/Cuenta/Login');
        });
        await caso('Consulta no puede registrar ni administrar', async()=>{
            await ingresar(p,'consulta.rnf1');
            for(const ruta of ['/Usuarios','/Entradas/Registrar','/Ajustes/Registrar','/Anulaciones'])
                assert.equal((await p.goto(baseUrl+ruta)).status(),403,ruta);
        });
    } finally {
        guardar('navegador-'+navegador+(oscuro ? '-oscuro' : ''),{requisito:'RNF-004',...equipo(browser),oscuro,casos,
            alcance:'Comprobaciones de navegación, teclado, consulta, permisos y movimientos. No sustituye toda la matriz de aceptación de los 22 RF.'});
        await browser.close();
    }
})().catch(e=>{console.error(e.message);process.exitCode=1;});

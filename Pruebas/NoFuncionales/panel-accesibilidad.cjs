const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { abrir, ingresar, guardar, baseUrl, carpeta } = require('./comun.cjs');

(async () => {
    fs.mkdirSync(carpeta,{recursive:true});
    const browser = await abrir();
    const contexto = await browser.newContext({viewport:{width:1440,height:1000}});
    const p = await contexto.newPage();
    const errores = []; p.on('pageerror', e => errores.push(e.message));
    // Permite separar las interacciones del análisis automático de contraste.
    const analizar = !process.argv.includes('--sin-analisis');
    let comprobaciones=0;
    function comprobar(condicion, nombre) { assert.ok(condicion,nombre); comprobaciones++; console.log('OK',nombre); }
    try {
        await p.goto(baseUrl+'/Cuenta/Login');
        const boton=p.getByRole('button',{name:'Accesibilidad',exact:true});
        comprobar(await boton.isVisible(),'Panel disponible antes de iniciar sesión');
        await boton.focus(); await p.keyboard.press('Enter');
        comprobar(await p.getByLabel('Tamaño del texto').evaluate(e=>e===document.activeElement),'Abrir con teclado lleva al primer control');
        await p.getByLabel('Tamaño del texto').selectOption('muy-grande');
        await p.getByLabel('Contraste alto',{exact:true}).check();
        await p.getByLabel('Subrayar enlaces',{exact:true}).check();
        comprobar(await p.locator('html').evaluate(e=>getComputedStyle(e).fontSize)==='24px','Texto al 150 %');
        comprobar(await p.locator('body').evaluate(e=>getComputedStyle(e).backgroundColor)==='rgb(255, 255, 255)','Contraste alto aplicado');
        await p.keyboard.press('Escape');
        comprobar(await boton.evaluate(e=>e===document.activeElement),'Escape cierra y devuelve el foco');
        comprobar(await boton.getAttribute('aria-expanded')==='false','Estado cerrado accesible');
        await p.reload();
        comprobar(await p.locator('html').getAttribute('data-texto')==='muy-grande','Preferencias conservadas al recargar');
        await ingresar(p);
        comprobar(await p.locator('html').getAttribute('data-contraste')==='alto','Preferencias conservadas al iniciar sesión');
        await p.goto(baseUrl+'/Roles');
        const cabecera=await p.locator('.app-header').boundingBox();
        const menu=await p.locator('.app-sidebar').boundingBox();
        comprobar(menu.y >= cabecera.y+cabecera.height-1,'Texto grande no deja el menú debajo de la cabecera');
        comprobar(await p.getByRole('link',{name:'Crear rol',exact:true}).evaluate(e=>getComputedStyle(e).textDecorationLine.includes('underline')),'Enlaces subrayados');
        for (const ancho of [1440,768,390,320]) {
            await p.setViewportSize({width:ancho,height:900});
            await boton.click();
            comprobar(await p.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),'Sin desbordamiento de página a '+ancho+' px');
            const caja=await p.locator('#panel-accesibilidad').boundingBox();
            comprobar(caja.x>=0 && caja.x+caja.width<=ancho && caja.y>=0 && caja.y+caja.height<=900,'Panel dentro de pantalla a '+ancho+' px');
            if (analizar) {
                if (!await p.evaluate(()=>Boolean(window.axe))) {
                    await p.addScriptTag({path:require.resolve('axe-core/axe.min.js')});
                }
                const fallos=await p.evaluate(async()=>{
                    const r=await axe.run(document,{runOnly:{type:'tag',values:['wcag2a','wcag2aa','wcag21aa','wcag22aa']}});
                    return r.violations.map(v=>({regla:v.id,nodos:v.nodes.map(n=>n.target)}));
                });
                comprobar(fallos.length===0,'Contraste y controles accesibles a '+ancho+' px: '+JSON.stringify(fallos));
            }
            if(ancho===390) await p.screenshot({path:path.join(carpeta,'panel-accesibilidad-movil.png'),animations:'disabled'});
            await p.getByRole('button',{name:'Cerrar panel',exact:true}).click();
        }
        await p.setViewportSize({width:1440,height:1000});
        await boton.click();
        await p.getByRole('button',{name:'Restablecer',exact:true}).click();
        comprobar(await p.getByLabel('Tamaño del texto').inputValue()==='normal' && !await p.getByLabel('Contraste alto',{exact:true}).isChecked(),'Restablecer sincroniza controles');
        comprobar(await p.locator('html').evaluate(e=>getComputedStyle(e).fontSize)==='16px','Restablecer recupera el tamaño inicial');
        await p.screenshot({path:path.join(carpeta,'panel-accesibilidad-escritorio.png'),animations:'disabled'});
        await p.getByRole('button',{name:'Cerrar panel',exact:true}).focus();
        await p.keyboard.press('Tab');
        comprobar(!await p.locator('#panel-accesibilidad').isVisible(),'Salir con Tab cierra sin bloquear la navegación');
        await p.reload();
        comprobar(await p.locator('html').getAttribute('data-texto')==='normal','Restablecimiento guardado');
        const bloqueado=await browser.newContext();
        await bloqueado.addInitScript(()=>{
            Storage.prototype.getItem=()=>{throw new Error('Bloqueado');};
            Storage.prototype.setItem=()=>{throw new Error('Bloqueado');};
        });
        const q=await bloqueado.newPage();await q.goto(baseUrl+'/Cuenta/Login');
        await q.getByRole('button',{name:'Accesibilidad',exact:true}).click();
        await q.getByLabel('Tamaño del texto').selectOption('grande');
        comprobar(await q.locator('html').evaluate(e=>getComputedStyle(e).fontSize)==='20px','Funciona con almacenamiento bloqueado');
        comprobar((await q.locator('#estado-accesibilidad').innerText()).includes('no permite guardarlas'),'Informa cuando no puede guardar preferencias');
        comprobar(errores.length===0,'Sin errores JavaScript');
        guardar('panel-accesibilidad',{navegador:browser.version(),comprobaciones,analisisAutomatico:analizar,correcto:true});
        console.log('TOTAL',comprobaciones);
    } finally { await browser.close(); }
})().catch(e=>{console.error(e.message);process.exitCode=1;});

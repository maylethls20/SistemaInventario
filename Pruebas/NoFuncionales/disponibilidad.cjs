const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const { abrir, ingresar, baseUrl, carpeta, guardar } = require('./comun.cjs');
const { minutosProgramados, resumir } = require('./horario.cjs');

(async () => {
    const archivo = process.argv[2];
    if (!archivo) throw Error('Indique el archivo JSON con fechaInicio, dias, desde y hasta acordados antes de comenzar.');
    const config = JSON.parse(fs.readFileSync(archivo, 'utf8'));
    const minutos = minutosProgramados(config);
    // Impide mezclar mediciones de instalaciones u horarios diferentes.
    const id = crypto.createHash('sha256').update(JSON.stringify({ baseUrl, minutos })).digest('hex').slice(0,16);
    fs.mkdirSync(carpeta, { recursive: true });
    const registro = path.join(carpeta, `disponibilidad-${id}.jsonl`);
    const muestras = fs.existsSync(registro) ? fs.readFileSync(registro,'utf8').trim().split('\n').filter(Boolean).map(JSON.parse) : [];
    function informe() {
        const resultado = { requisito:'RNF-005', url:baseUrl, horario:config, zona:'America/Costa_Rica', intervaloSegundos:60,
            criterio:'Minutos sin registro cuentan como no disponibles; no se excluyen mantenimientos ni apagados.',
            limite:'Muestreo cada minuto; no detecta interrupciones que ocurren y terminan entre muestras.',
            ...resumir(minutos,muestras) };
        guardar(`disponibilidad-${id}`, resultado);
        return resultado;
    }
    if (process.argv.includes('--resumen')) { console.log(informe()); return; }
    const usuario = process.env.INVENTARIO_MONITOR_USUARIO, clave = process.env.INVENTARIO_MONITOR_CLAVE;
    if (!usuario || !clave) throw Error('Configure INVENTARIO_MONITOR_USUARIO e INVENTARIO_MONITOR_CLAVE con una cuenta Consulta. No se guardarán en el registro.');
    const browser = await abrir();
    try {
        const pagina = await browser.newPage();
        pagina.setDefaultTimeout(10000); pagina.setDefaultNavigationTimeout(10000);
        const vistos = new Set(muestras.map(m => m.minuto));
        for (const minuto of minutos) {
            if (vistos.has(minuto) || minuto+60000 <= Date.now()) continue;
            while (Date.now()<minuto) await new Promise(r => setTimeout(r, Math.min(30000,minuto-Date.now())));
            let disponible = false;
            const inicio = Date.now();
            try {
                let respuesta = await pagina.goto(baseUrl+'/Existencias');
                if (new URL(pagina.url()).pathname === '/Cuenta/Login') {
                    await ingresar(pagina, usuario, clave);
                    respuesta = await pagina.goto(baseUrl+'/Existencias');
                }
                disponible = respuesta.status()===200 && new URL(pagina.url()).pathname==='/Existencias'
                    && await pagina.locator('main h1').innerText()==='Existencias'
                    && (await pagina.locator('main tbody tr').count()>0 || await pagina.getByText('No hay productos registrados.', {exact:true}).count()>0)
                    && Date.now()<minuto+60000;
            } catch { /* No registrar respuestas, cookies ni credenciales. */ }
            const muestra = { minuto, fecha:new Date(inicio).toISOString(), disponible, duracionMs:Date.now()-inicio };
            muestras.push(muestra); fs.appendFileSync(registro, JSON.stringify(muestra)+'\n');
            console.log(new Date(inicio).toISOString(), disponible?'Disponible':'No disponible');
            informe();
            if (process.argv.includes('--una-muestra')) break;
        }
        console.log(informe());
    } finally { await browser.close(); }
})().catch(e => { console.error(e.message); process.exitCode=1; });

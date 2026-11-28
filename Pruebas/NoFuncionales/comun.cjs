const { chromium, firefox } = require('playwright');
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');

const baseUrl = process.env.INVENTARIO_URL || 'http://localhost:5092';
const carpeta = process.env.INVENTARIO_RESULTADOS || path.join(__dirname, 'resultados');
async function abrir(navegador = process.env.INVENTARIO_NAVEGADOR || 'chromium') {
    const opciones = { headless: process.env.INVENTARIO_VISIBLE !== '1' };
    if (process.env.INVENTARIO_EJECUTABLE) opciones.executablePath = process.env.INVENTARIO_EJECUTABLE;
    else if (navegador === 'chrome' || navegador === 'msedge') opciones.channel = navegador;
    return (navegador === 'firefox' ? firefox : chromium).launch(opciones);
}
async function ingresar(pagina, usuario = 'admin.pruebas', clave = 'Solo-Pruebas1!') {
    await pagina.goto(baseUrl + '/Cuenta/Login');
    await pagina.getByLabel('Usuario', { exact: true }).fill(usuario);
    await pagina.getByLabel('Contraseña', { exact: true }).fill(clave);
    await pagina.getByRole('button', { name: 'Ingresar', exact: true }).click();
    await pagina.waitForURL(u => u.pathname === '/', { timeout: 15000 });
}
async function presentado(pagina) {
    await pagina.evaluate(() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve))));
}
function guardar(nombre, datos) {
    fs.mkdirSync(carpeta, { recursive: true });
    fs.writeFileSync(path.join(carpeta, nombre + '.json'), JSON.stringify(datos, null, 2));
}
function equipo(browser) {
    const limite = archivo => { try { return fs.readFileSync(archivo, 'utf8').trim(); } catch { return null; } };
    return { fecha: new Date().toISOString(), navegador: browser.version(), sistema: `${os.platform()} ${os.release()}`,
        procesador: os.cpus()[0]?.model, procesadores: os.cpus().length, memoriaGB: +(os.totalmem()/1024**3).toFixed(1),
        limitesContenedor: { memoriaBytes: limite('/sys/fs/cgroup/memory.max'), cpuCuotaPeriodo: limite('/sys/fs/cgroup/cpu.max') },
        url: baseUrl, red: process.env.INVENTARIO_RED || 'Sin documentar; indicar INVENTARIO_RED' };
}
module.exports = { abrir, ingresar, presentado, guardar, equipo, baseUrl, carpeta };

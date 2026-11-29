// Costa Rica usa UTC-06:00 todo el año. Cada muestra representa un minuto programado.
function minutosProgramados(config) {
    if (!/^\d{4}-\d{2}-\d{2}$/.test(config.fechaInicio || '')) throw Error('Defina fechaInicio como AAAA-MM-DD.');
    const hora = valor => {
        if (!/^([01]\d|2[0-3]):[0-5]\d$/.test(valor || '')) throw Error('Use horas HH:mm.');
        const [h,m] = valor.split(':').map(Number); return h*60+m;
    };
    const inicio = hora(config.desde), fin = hora(config.hasta);
    if (fin <= inicio) throw Error('El horario debe comenzar y terminar el mismo día.');
    if (!Array.isArray(config.dias) || !config.dias.length || config.dias.some(d => !Number.isInteger(d) || d<0 || d>6))
        throw Error('Indique días de 0 (domingo) a 6 (sábado).');
    const fecha = Date.parse(config.fechaInicio + 'T00:00:00-06:00');
    if (!Number.isFinite(fecha) || new Date(fecha - 6*3600000).toISOString().slice(0,10) !== config.fechaInicio)
        throw Error('La fecha no existe.');
    const minutos = [];
    for (let dia=0; dia<21; dia++) {
        const medianoche = fecha + dia*86400000;
        const semana = new Date(medianoche - 6*3600000).getUTCDay();
        if (config.dias.includes(semana))
            for (let minuto=inicio; minuto<fin; minuto++) minutos.push(medianoche+minuto*60000);
    }
    return minutos;
}
function resumir(minutos, muestras, ahora=Date.now()) {
    const cerrados = minutos.filter(m => m+60000 <= ahora);
    const registros = new Map();
    for (const r of muestras) {
        // Una interrupción registrada no puede borrarse mediante otra muestra del mismo minuto.
        registros.set(r.minuto, registros.has(r.minuto) ? registros.get(r.minuto) && r.disponible === true : r.disponible === true);
    }
    const disponibles = cerrados.filter(m => registros.get(m) === true).length;
    const sinRegistro = cerrados.filter(m => !registros.has(m)).length;
    const porcentaje = cerrados.length ? +(100*disponibles/cerrados.length).toFixed(4) : null;
    return { minutosProgramados: minutos.length, minutosEvaluados: cerrados.length, disponibles,
        noDisponibles: cerrados.length-disponibles, sinRegistro, porcentaje,
        periodoCompleto: cerrados.length === minutos.length,
        cumple: cerrados.length === minutos.length && cerrados.length > 0 && disponibles*100 >= cerrados.length*98 };
}
module.exports = { minutosProgramados, resumir };

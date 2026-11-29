const { test } = require('node:test');
const assert = require('node:assert/strict');
const { minutosProgramados, resumir } = require('./horario.cjs');
const config = {fechaInicio:'2026-11-30',dias:[1,2,3,4,5],desde:'08:00',hasta:'17:00'};
test('tres semanas laborales con horas de Costa Rica', () => {
    const minutos=minutosProgramados(config);
    assert.equal(minutos.length,15*9*60);
    assert.equal(new Date(minutos[0]).toISOString(),'2026-11-30T14:00:00.000Z');
});
test('apagado del monitor o mantenimiento cuenta como indisponibilidad', () => {
    const r=resumir([0,60000,120000],[{minuto:0,disponible:true},{minuto:60000,disponible:false}],180000);
    assert.equal(r.disponibles,1); assert.equal(r.noDisponibles,2); assert.equal(r.sinRegistro,1); assert.equal(r.cumple,false);
});
test('no certificar antes de terminar el período', () => {
    const r=resumir([0,60000],[{minuto:0,disponible:true}],60000);
    assert.equal(r.porcentaje,100); assert.equal(r.periodoCompleto,false); assert.equal(r.cumple,false);
});
test('no sobrescribir una interrupción con un segundo registro exitoso', () => {
    const r=resumir([0],[{minuto:0,disponible:false},{minuto:0,disponible:true}],60000);
    assert.equal(r.disponibles,0);
});
test('rechazar fecha y horario inválidos', () => {
    assert.throws(()=>minutosProgramados({...config,fechaInicio:'2026-02-30'}));
    assert.throws(()=>minutosProgramados({...config,hasta:'07:00'}));
    assert.throws(()=>minutosProgramados({...config,dias:[]}));
});
test('98 por ciento solo al finalizar todos los minutos', () => {
    const minutos=Array.from({length:100},(_,i)=>i*60000);
    const muestras=minutos.slice(0,98).map(minuto=>({minuto,disponible:true}));
    assert.equal(resumir(minutos,muestras,6000000).cumple,true);
    assert.equal(resumir(minutos,muestras.slice(0,97),6000000).cumple,false);
});

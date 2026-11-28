// Búsqueda progresiva: el formulario y la paginación siguen funcionando sin JavaScript.
(function () {
    'use strict';
    var form = document.getElementById('filtros-productos');
    var resultados = document.getElementById('resultados-productos');
    var estado = document.getElementById('estado-busqueda');
    var error = document.getElementById('error-busqueda');
    if (!form || !resultados || !window.fetch || !window.AbortController) { return; }
    var pendiente;
    var numeroSolicitud = 0;

    async function buscar(pagina, moverFoco) {
        if (pendiente) { pendiente.abort(); }
        pendiente = new AbortController();
        var solicitud = ++numeroSolicitud;
        var datos = new URLSearchParams(new FormData(form));
        datos.set('Pagina', pagina);
        var destino = new URL(form.dataset.buscar, window.location.href);
        destino.search = datos.toString();
        resultados.setAttribute('aria-busy', 'true');
        error.hidden = true;
        estado.textContent = 'Buscando productos...';
        try {
            var respuesta = await fetch(destino, { signal: pendiente.signal, headers: { 'X-Requested-With': 'XMLHttpRequest' } });
            if (solicitud !== numeroSolicitud) { return; }
            // Una sesión vencida puede redirigir al login: no insertar su HTML dentro de la tabla.
            if (respuesta.redirected) { window.location.assign(respuesta.url); return; }
            if (!respuesta.ok) { throw new Error('consulta'); }
            var html = await respuesta.text();
            if (solicitud !== numeroSolicitud) { return; }
            resultados.innerHTML = html;
            // La paginación reemplaza el enlace que tenía el foco. Mantener al usuario
            // de teclado en los resultados, en lugar de devolverlo al inicio de la página.
            if (moverFoco) { resultados.focus(); }
            var direccion = new URL(form.action, window.location.href);
            direccion.search = datos.toString();
            window.history.replaceState(null, '', direccion);
            estado.textContent = 'Resultados actualizados.';
        } catch (ex) {
            if (solicitud !== numeroSolicitud || ex.name === 'AbortError') { return; }
            resultados.replaceChildren();
            error.textContent = 'No fue posible buscar los productos. Pulse Buscar para intentarlo nuevamente.';
            error.hidden = false;
            estado.textContent = '';
        } finally {
            if (solicitud === numeroSolicitud) { resultados.setAttribute('aria-busy', 'false'); }
        }
    }
    form.addEventListener('submit', function (evento) {
        evento.preventDefault();
        buscar('1');
    });
    resultados.addEventListener('click', function (evento) {
        var enlace = evento.target.closest('a[data-pagina]');
        if (!enlace || evento.ctrlKey || evento.metaKey || evento.shiftKey || evento.altKey || evento.button !== 0) { return; }
        evento.preventDefault();
        buscar(enlace.dataset.pagina, true);
    });
})();

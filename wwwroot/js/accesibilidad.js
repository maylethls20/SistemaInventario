// Preferencias visuales locales. La navegación con teclado permanece activa siempre.
(function () {
    'use strict';
    var clave = 'inventario.accesibilidad';
    var raiz = document.documentElement;
    function validar(valor) {
        valor = valor && typeof valor === 'object' ? valor : {};
        return {
            texto: ['normal', 'grande', 'muy-grande'].includes(valor.texto) ? valor.texto : 'normal',
            contraste: valor.contraste === true,
            oscuro: valor.oscuro === true,
            subrayado: valor.subrayado === true
        };
    }
    function leer() {
        try { return validar(JSON.parse(localStorage.getItem(clave))); }
        catch (_) { return validar(null); }
    }
    function aplicar(preferencias) {
        raiz.dataset.tema = preferencias.oscuro ? 'oscuro' : 'claro';
        raiz.dataset.texto = preferencias.texto;
        raiz.dataset.contraste = preferencias.contraste ? 'alto' : 'normal';
        raiz.dataset.subrayado = preferencias.subrayado ? 'si' : 'no';
    }
    // Aplicar antes de mostrar la página para evitar cambios de tamaño al navegar.
    var preferencias = leer();
    aplicar(preferencias);

    document.addEventListener('DOMContentLoaded', function () {
        var cabecera = document.querySelector('.app-header');
        function ajustarCabecera() {
            if (!cabecera) { return; }
            var altura = Math.ceil(cabecera.getBoundingClientRect().height) + 'px';
            if (raiz.style.getPropertyValue('--altura-cabecera') !== altura) {
                raiz.style.setProperty('--altura-cabecera', altura);
            }
        }
        ajustarCabecera();
        if (cabecera && window.ResizeObserver) {
            new ResizeObserver(function () { requestAnimationFrame(ajustarCabecera); }).observe(cabecera);
        }
        else { window.addEventListener('resize', ajustarCabecera); }
        var contenedor = document.getElementById('preferencias-accesibilidad');
        if (!contenedor) { return; }
        var boton = document.getElementById('abrir-accesibilidad');
        var panel = document.getElementById('panel-accesibilidad');
        var texto = document.getElementById('tamano-texto');
        var contraste = document.getElementById('contraste-alto');
        var oscuro = document.getElementById('modo-oscuro');
        var subrayado = document.getElementById('subrayar-enlaces');
        var estado = document.getElementById('estado-accesibilidad');
        function reflejar() {
            texto.value = preferencias.texto;
            contraste.checked = preferencias.contraste;
            oscuro.checked = preferencias.oscuro;
            subrayado.checked = preferencias.subrayado;
        }
        function cerrar(devolverFoco) {
            panel.hidden = true;
            boton.setAttribute('aria-expanded', 'false');
            if (devolverFoco) { boton.focus(); }
        }
        function guardar() {
            aplicar(preferencias);
            try {
                localStorage.setItem(clave, JSON.stringify(preferencias));
                estado.textContent = 'Preferencias guardadas.';
            } catch (_) {
                estado.textContent = 'Preferencias aplicadas a esta página. El navegador no permite guardarlas.';
            }
        }
        reflejar();
        contenedor.hidden = false;
        boton.addEventListener('click', function () {
            if (!panel.hidden) { cerrar(true); return; }
            panel.hidden = false;
            boton.setAttribute('aria-expanded', 'true');
            texto.focus();
        });
        panel.addEventListener('change', function () {
            preferencias = validar({ texto: texto.value, contraste: contraste.checked, oscuro: oscuro.checked, subrayado: subrayado.checked });
            guardar();
        });
        document.getElementById('restablecer-accesibilidad').addEventListener('click', function () {
            preferencias = validar(null);
            reflejar();
            guardar();
            estado.textContent = estado.textContent === 'Preferencias guardadas.' ? 'Apariencia restablecida.' : estado.textContent;
        });
        document.getElementById('cerrar-accesibilidad').addEventListener('click', function () { cerrar(true); });
        document.addEventListener('keydown', function (evento) {
            if (evento.key === 'Escape' && !panel.hidden) {
                cerrar(panel.contains(document.activeElement));
            }
        });
        document.addEventListener('click', function (evento) {
            if (!panel.hidden && !contenedor.contains(evento.target)) { cerrar(false); }
        });
        // Al salir con Tab, cerrar el panel para que no tape el siguiente control.
        contenedor.addEventListener('focusout', function (evento) {
            if (evento.relatedTarget && !contenedor.contains(evento.relatedTarget)) { cerrar(false); }
        });
        window.addEventListener('storage', function (evento) {
            if (evento.key === clave || evento.key === null) {
                preferencias = leer(); aplicar(preferencias); reflejar();
            }
        });
    });
})();

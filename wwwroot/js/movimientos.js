// Formularios de movimientos de inventario: filas de productos, tipo de entrada y envío único.
(function () {
    'use strict';

    function reiniciarValidacion(form) {
        if (window.jQuery && jQuery.validator && jQuery.validator.unobtrusive) {
            var $form = jQuery(form);
            $form.removeData('validator');
            $form.removeData('unobtrusiveValidation');
            jQuery.validator.unobtrusive.parse($form);
        }
    }

    function renumerar(cuerpo) {
        var filas = cuerpo.querySelectorAll('[data-linea]');
        filas.forEach(function (fila, i) {
            fila.querySelectorAll('[data-campo]').forEach(function (el) {
                var campo = el.getAttribute('data-campo');
                var nombre = 'Lineas[' + i + '].' + campo;
                if (el.tagName === 'SPAN') {
                    el.setAttribute('data-valmsg-for', nombre);
                } else {
                    el.name = nombre;
                    el.id = 'Lineas_' + i + '__' + campo;
                }
            });
            fila.querySelectorAll('[data-etiqueta]').forEach(function (etiqueta) {
                etiqueta.setAttribute('for', 'Lineas_' + i + '__' + etiqueta.getAttribute('data-etiqueta'));
            });
            var numero = fila.querySelector('[data-numero]');
            if (numero) { numero.textContent = String(i + 1); }
            var quitar = fila.querySelector('[data-quitar]');
            if (quitar) {
                quitar.disabled = filas.length <= 1;
                quitar.setAttribute('aria-label', 'Quitar el producto de la fila ' + (i + 1));
            }
        });
    }

    document.querySelectorAll('[data-lineas]').forEach(function (contenedor) {
        var form = contenedor.closest('form');
        var cuerpo = contenedor.querySelector('[data-cuerpo]');
        var plantilla = document.getElementById(contenedor.getAttribute('data-plantilla'));
        var maximo = parseInt(contenedor.getAttribute('data-maximo'), 10) || 100;
        var agregar = contenedor.querySelector('[data-agregar]');

        agregar.addEventListener('click', function () {
            if (cuerpo.querySelectorAll('[data-linea]').length >= maximo) {
                window.alert('Puede registrar hasta ' + maximo + ' productos por operación.');
                return;
            }
            var fila = plantilla.content.firstElementChild.cloneNode(true);
            cuerpo.appendChild(fila);
            renumerar(cuerpo);
            reiniciarValidacion(form);
            var selector = fila.querySelector('select');
            if (selector) { selector.focus(); }
        });

        cuerpo.addEventListener('click', function (evento) {
            var boton = evento.target.closest('[data-quitar]');
            if (!boton || cuerpo.querySelectorAll('[data-linea]').length <= 1) { return; }
            boton.closest('[data-linea]').remove();
            renumerar(cuerpo);
            reiniciarValidacion(form);
            agregar.focus();
        });

        renumerar(cuerpo);
    });

    // Compra: muestra el proveedor. Inventario inicial: lo oculta.
    var grupoProveedor = document.getElementById('grupo-proveedor');
    var radiosTipo = document.querySelectorAll('[data-tipo-entrada]');
    function actualizarProveedor() {
        var seleccionado = document.querySelector('[data-tipo-entrada]:checked');
        if (grupoProveedor) { grupoProveedor.hidden = !(seleccionado && seleccionado.value === 'Compra'); }
    }
    radiosTipo.forEach(function (radio) { radio.addEventListener('change', actualizarProveedor); });
    if (radiosTipo.length) { actualizarProveedor(); }

    // Evita el doble envío. El servidor también lo impide con la clave de operación.
    document.querySelectorAll('form[data-un-envio]').forEach(function (form) {
        var boton = form.querySelector('[type="submit"]');
        var textoOriginal = boton ? boton.textContent : '';
        form.addEventListener('submit', function (evento) {
            if (window.jQuery && jQuery(form).valid && !jQuery(form).valid()) { return; }
            if (form.dataset.enviando === '1') { evento.preventDefault(); return; }
            form.dataset.enviando = '1';
            if (boton) { boton.disabled = true; boton.textContent = 'Guardando...'; }
        });
        window.addEventListener('pageshow', function () {
            form.dataset.enviando = '';
            if (boton) { boton.disabled = false; boton.textContent = textoOriginal; }
        });
    });
})();

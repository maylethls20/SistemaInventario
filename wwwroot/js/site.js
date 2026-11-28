// Cuando el servidor rechaza un formulario, llevar el foco al mensaje de error.
// Los mensajes escritos siguen visibles para quienes no distinguen los colores.
(function () {
    'use strict';
    var resumen = document.querySelector('.validation-summary-errors');
    if (resumen && resumen.querySelector('li')) {
        resumen.setAttribute('tabindex', '-1');
        resumen.focus();
    }
})();

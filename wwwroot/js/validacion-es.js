// Mensajes compartidos por los formularios y sus filas agregadas dinámicamente.
// Cargar después de jQuery Validation y antes de unobtrusive.
(function ($) {
    'use strict';
    $.extend($.validator.messages, {
        required: 'Este campo es obligatorio.',
        remote: 'Revise el valor de este campo.',
        email: 'Ingrese un correo electrónico válido.',
        url: 'Ingrese una dirección web válida.',
        date: 'Ingrese una fecha válida.',
        dateISO: 'Ingrese una fecha válida (AAAA-MM-DD).',
        number: 'Ingrese un número válido.',
        digits: 'Ingrese únicamente dígitos.',
        equalTo: 'Ingrese el mismo valor nuevamente.',
        maxlength: $.validator.format('Ingrese como máximo {0} caracteres.'),
        minlength: $.validator.format('Ingrese al menos {0} caracteres.'),
        rangelength: $.validator.format('Ingrese entre {0} y {1} caracteres.'),
        range: $.validator.format('Ingrese un valor entre {0} y {1}.'),
        max: $.validator.format('Ingrese una cantidad menor o igual a {0}.'),
        min: $.validator.format('Ingrese una cantidad mayor o igual a {0}.'),
        step: function (paso) {
            return Number(paso) === 1
                ? 'Ingrese una cantidad entera, sin decimales.'
                : $.validator.format('Ingrese un múltiplo de {0}.', paso);
        }
    });
})(jQuery);

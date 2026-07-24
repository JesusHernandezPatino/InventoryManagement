// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Shows a loading state on the submit button of any form that actually submits
// (skips forms rejected by jQuery Unobtrusive Validation, since those call
// preventDefault() before this listener runs).
document.addEventListener('submit', function (event) {
    if (event.defaultPrevented) {
        return;
    }
    var submitButton = event.target.querySelector('button[type="submit"]');
    if (!submitButton || submitButton.disabled) {
        return;
    }
    submitButton.disabled = true;
    submitButton.dataset.originalHtml = submitButton.innerHTML;
    submitButton.innerHTML = '<span class="spinner-border spinner-border-sm" role="status" aria-hidden="true"></span> Procesando...';
});

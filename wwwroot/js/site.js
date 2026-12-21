// Abdullah E Mart - small client-side helpers.
// Confirm before destructive actions (forms with data-confirm attribute).
document.addEventListener('DOMContentLoaded', function () {
    document.querySelectorAll('form[data-confirm]').forEach(function (form) {
        form.addEventListener('submit', function (event) {
            if (!window.confirm(form.getAttribute('data-confirm'))) {
                event.preventDefault();
            }
        });
    });

    // Highlight the current admin sidebar link.
    var path = window.location.pathname.toLowerCase();
    document.querySelectorAll('.admin-sidebar a').forEach(function (link) {
        if (link.getAttribute('href') && path.startsWith(link.getAttribute('href').toLowerCase())) {
            link.classList.add('active');
        }
    });
});

// JavaScript comum a todas as telas do app.
$(function () {
    // Dicas que aparecem ao passar o mouse: data-bs-toggle="tooltip" title="..."
    $('[data-bs-toggle="tooltip"]').each(function () {
        bootstrap.Tooltip.getOrCreateInstance(this);
    });
});

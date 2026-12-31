// JavaScript used by several pages goes here. Code for one page goes in js/pages.

// Check a field again as soon as its value changes. By default a dropdown keeps its old
// error until the user leaves it. The error then disappears while they press Save, the
// button moves up, and the click misses it.
$(document).on('input', 'form select, form input', function () {
    const form = $(this).closest('form');
    if (form.data('validator') && form.data('validator').submitted[this.name]) {
        $(this).valid();
    }
});

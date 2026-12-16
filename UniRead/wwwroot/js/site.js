document.querySelectorAll('.mobile-toggle').forEach(function (button) {
    var panel = document.getElementById(button.getAttribute('aria-controls'));
    if (!panel) return;
    button.classList.add('ready');
    function setOpen(open) {
        button.setAttribute('aria-expanded', String(open));
    }
    button.addEventListener('click', function () {
        setOpen(button.getAttribute('aria-expanded') !== 'true');
    });
    button.parentElement.addEventListener('keydown', function (event) {
        if (event.key === 'Escape' && button.getAttribute('aria-expanded') === 'true') {
            setOpen(false);
            button.focus();
        }
    });
    if (button.classList.contains('menu-toggle')) {
        document.addEventListener('click', function (event) {
            if (!button.contains(event.target)) setOpen(false);
        });
        document.addEventListener('focusin', function (event) {
            if (!button.parentElement.contains(event.target)) setOpen(false);
        });
    }
});

function togglePasswordVisibility(inputId, btn) {
    var input = document.getElementById(inputId);
    if (!input) return;
    var show = input.type === 'password';
    input.type = show ? 'text' : 'password';
    btn.classList.toggle('showing', show);
}

// Reveal lower home sections once, leaving them visible without JavaScript.
(function () {
    var sections = document.querySelectorAll('.hero ~ .section');
    if (!sections.length || !window.IntersectionObserver || !Element.prototype.animate) return;
    var reduced = window.matchMedia('(prefers-reduced-motion: reduce)');
    var observer = new IntersectionObserver(function (entries) {
        entries.forEach(function (entry) {
            if (!entry.isIntersecting) return;
            observer.unobserve(entry.target);
            if (reduced.matches) return;
            var items = entry.target.querySelectorAll('.section-head, .step-card, .why-grid > :first-child, .feature, .cta');
            items.forEach(function (item, index) {
                item.animate([
                    { opacity: 0, transform: 'translateY(14px)' },
                    { opacity: 1, transform: 'translateY(0)' }
                ], { duration: 380, delay: index * 60, easing: 'ease-out', fill: 'backwards' });
            });
        });
    });
    sections.forEach(function (section) { observer.observe(section); });
})();

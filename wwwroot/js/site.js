// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

(() => {
    const root = document.documentElement;
    const toggleButtons = document.querySelectorAll('[data-theme-toggle]');

    function setTheme(theme) {
        const isDark = theme === 'dark';
        root.dataset.theme = isDark ? 'dark' : 'light';
        root.style.colorScheme = isDark ? 'dark' : 'light';

        toggleButtons.forEach(button => {
            const label = isDark ? 'Activer le mode clair' : 'Activer le mode sombre';
            button.setAttribute('aria-label', label);
            button.title = label;
            button.querySelector('i')?.classList.replace(
                isDark ? 'bi-moon-stars-fill' : 'bi-sun-fill',
                isDark ? 'bi-sun-fill' : 'bi-moon-stars-fill');

            const visibleLabel = button.querySelector('[data-theme-label]');
            if (visibleLabel) {
                visibleLabel.textContent = isDark ? 'Mode clair' : 'Mode sombre';
            }
        });
    }

    let savedTheme = 'light';
    try {
        savedTheme = localStorage.getItem('rm-theme') === 'dark' ? 'dark' : 'light';
    } catch { }
    setTheme(savedTheme);

    toggleButtons.forEach(button => {
        button.addEventListener('click', () => {
            const nextTheme = root.dataset.theme === 'dark' ? 'light' : 'dark';
            setTheme(nextTheme);
            try {
                localStorage.setItem('rm-theme', nextTheme);
            } catch { }
        });
    });
})();

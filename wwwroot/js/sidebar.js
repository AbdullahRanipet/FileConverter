(function () {
    document.addEventListener('DOMContentLoaded', function () {
        // submenu toggle
        document.querySelectorAll('.menu-toggle').forEach(function (el) {
            el.addEventListener('click', function (e) {
                e.preventDefault();
                var parent = el.parentElement;
                parent.classList.toggle('open');
            });
        });

        var sidebar = document.getElementById('appSidebar');
        var backdrop = document.getElementById('sidebarBackdrop');
        var toggle = document.querySelector('.sidebar-toggle');

        function openSidebar() {
            if (!sidebar) return;
            sidebar.classList.add('open-mobile');
            backdrop.classList.add('visible');
            document.body.classList.add('no-scroll');
        }
        function closeSidebar() {
            if (!sidebar) return;
            sidebar.classList.remove('open-mobile');
            backdrop.classList.remove('visible');
            document.body.classList.remove('no-scroll');
        }

        if (toggle) {
            toggle.addEventListener('click', function () {
                if (sidebar.classList.contains('open-mobile')) closeSidebar(); else openSidebar();
            });
        }

        if (backdrop) {
            backdrop.addEventListener('click', function () {
                closeSidebar();
            });
        }

        // close sidebar when route changes (simple handler)
        window.addEventListener('popstate', function () { closeSidebar(); });
    });
})();

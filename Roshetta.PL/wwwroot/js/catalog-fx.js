(function () {
    'use strict';

    var reduce = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    var canHover = window.matchMedia('(hover: hover) and (pointer: fine)').matches;

    /* ---------- image shimmer: stop it when the image is loaded ---------- */
    document.querySelectorAll('img.rs-med-img, img.rs-thumb').forEach(function (img) {
        function done() { img.classList.add('is-loaded'); }
        if (img.complete) { done(); }
        else { img.addEventListener('load', done); img.addEventListener('error', done); }
    });

    /* ---------- filter pills (All / OTC / Rx) ---------- */
    var bar = document.querySelector('[data-rs-filter]');
    if (bar) {
        var glider = bar.querySelector('.rs-filter-glider');
        var cols = document.querySelectorAll('[data-rs-type]');
        var empty = document.getElementById('rsFilterEmpty');

        var place = function (btn) {
            if (!glider || !btn) return;
            glider.style.width = btn.offsetWidth + 'px';
            glider.style.transform = 'translateX(' + btn.offsetLeft + 'px)';
        };
        var current = function () { return bar.querySelector('.rs-filter-pill.active'); };

        place(current());
        window.addEventListener('load', function () { place(current()); });
        window.addEventListener('resize', function () { place(current()); });
        if (document.fonts && document.fonts.ready) { document.fonts.ready.then(function () { place(current()); }); }

        bar.addEventListener('click', function (e) {
            var btn = e.target.closest('.rs-filter-pill');
            if (!btn) return;

            bar.querySelectorAll('.rs-filter-pill').forEach(function (b) { b.classList.toggle('active', b === btn); });
            place(btn);

            var f = btn.getAttribute('data-filter');
            var shown = 0;
            cols.forEach(function (c) {
                var ok = f === 'all' || c.getAttribute('data-rs-type') === f;
                c.style.display = ok ? '' : 'none';
                if (ok) {
                    shown++;
                    c.classList.remove('rs-pop');
                    void c.offsetWidth;
                    c.style.animationDelay = (shown * 0.05) + 's';
                    c.classList.add('rs-pop');
                }
            });
            if (empty) empty.hidden = shown !== 0;
        });
    }

    /* ---------- 3D tilt with glare ---------- */
    if (canHover && !reduce) {
        document.querySelectorAll('[data-tilt]').forEach(function (card) {
            card.addEventListener('mousemove', function (e) {
                var r = card.getBoundingClientRect();
                var x = (e.clientX - r.left) / r.width;
                var y = (e.clientY - r.top) / r.height;
                card.style.setProperty('--ry', ((x - 0.5) * 12).toFixed(2) + 'deg');
                card.style.setProperty('--rx', ((0.5 - y) * 12).toFixed(2) + 'deg');
                card.style.setProperty('--mx', (x * 100).toFixed(1) + '%');
                card.style.setProperty('--my', (y * 100).toFixed(1) + '%');
            });
            card.addEventListener('mouseleave', function () {
                card.style.setProperty('--rx', '0deg');
                card.style.setProperty('--ry', '0deg');
            });
        });
    }

    /* ---------- confetti ---------- */
    function confetti() {
        if (reduce) return;
        var cv = document.createElement('canvas');
        cv.className = 'rs-confetti';
        cv.width = window.innerWidth;
        cv.height = window.innerHeight;
        document.body.appendChild(cv);

        var ctx = cv.getContext('2d');
        var colors = ['#22C55E', '#4DB6D9', '#1E3A8A', '#F59E0B', '#EC4899', '#2DD4BF'];
        var parts = [];
        for (var i = 0; i < 140; i++) {
            parts.push({
                x: window.innerWidth / 2 + (Math.random() - 0.5) * 200,
                y: window.innerHeight * 0.3,
                vx: (Math.random() - 0.5) * 14,
                vy: Math.random() * -12 - 4,
                s: Math.random() * 7 + 4,
                r: Math.random() * 6.28,
                vr: (Math.random() - 0.5) * 0.4,
                c: colors[i % colors.length]
            });
        }

        var start = performance.now();
        function frame(now) {
            var t = now - start;
            ctx.clearRect(0, 0, cv.width, cv.height);
            parts.forEach(function (p) {
                p.vy += 0.35;
                p.vx *= 0.99;
                p.x += p.vx;
                p.y += p.vy;
                p.r += p.vr;
                ctx.save();
                ctx.translate(p.x, p.y);
                ctx.rotate(p.r);
                ctx.globalAlpha = Math.max(0, 1 - t / 2600);
                ctx.fillStyle = p.c;
                ctx.fillRect(-p.s / 2, -p.s / 3, p.s, p.s * 0.6);
                ctx.restore();
            });
            if (t < 2600) { requestAnimationFrame(frame); } else { cv.remove(); }
        }
        requestAnimationFrame(frame);
    }

    /* ---------- toasts (replace the success / error alerts) ---------- */
    var wrap = null;
    function showToast(msg, type) {
        if (!wrap) {
            wrap = document.createElement('div');
            wrap.className = 'rs-toast-wrap';
            document.body.appendChild(wrap);
        }

        var t = document.createElement('div');
        t.className = 'rs-toast rs-toast-' + type;
        t.setAttribute('role', 'status');

        var icon = document.createElement('span');
        icon.className = 'rs-toast-icon';
        icon.textContent = type === 'success' ? '\u2713' : '!';

        var text = document.createElement('span');
        text.textContent = msg;

        var timeBar = document.createElement('span');
        timeBar.className = 'rs-toast-bar';

        t.appendChild(icon);
        t.appendChild(text);
        t.appendChild(timeBar);
        wrap.appendChild(t);

        requestAnimationFrame(function () { t.classList.add('show'); });

        var timer = setTimeout(close, 4500);
        function close() {
            clearTimeout(timer);
            t.classList.remove('show');
            setTimeout(function () { t.remove(); }, 400);
        }
        t.addEventListener('click', close);
    }

    document.querySelectorAll('.rs-admin .alert-success, .rs-admin .alert-danger').forEach(function (a) {
        var type = a.classList.contains('alert-success') ? 'success' : 'error';
        var msg = a.textContent.trim();
        a.remove();
        showToast(msg, type);
        if (type === 'success' && /created/i.test(msg)) { confetti(); }
    });

    /* ---------- spinner on submit (also blocks double clicks) ---------- */
    document.addEventListener('submit', function (e) {
        if (e.defaultPrevented) return;
        var form = e.target;
        if (!form.closest || !form.closest('.rs-admin, .rs-catalog')) return;
        var btn = e.submitter || form.querySelector('button[type=submit]');
        if (!btn) return;
        btn.classList.add('is-loading');
        setTimeout(function () { btn.disabled = true; }, 0);
    });
    window.addEventListener('pageshow', function (e) {
        if (e.persisted) {
            document.querySelectorAll('.is-loading').forEach(function (b) {
                b.classList.remove('is-loading');
                b.disabled = false;
            });
        }
    });

    /* ---------- lightbox ---------- */
    document.addEventListener('click', function (e) {
        var img = e.target.closest ? e.target.closest('img[data-zoom]') : null;
        if (!img) return;

        var box = document.createElement('div');
        box.className = 'rs-lightbox';
        var big = document.createElement('img');
        big.src = img.currentSrc || img.src;
        big.alt = img.alt;
        box.appendChild(big);
        document.body.appendChild(box);
        requestAnimationFrame(function () { box.classList.add('show'); });

        function onKey(ev) { if (ev.key === 'Escape') close(); }
        function close() {
            document.removeEventListener('keydown', onKey);
            box.classList.remove('show');
            setTimeout(function () { box.remove(); }, 250);
        }
        box.addEventListener('click', close);
        document.addEventListener('keydown', onKey);
    });
})();

/* =========================================================
   WeatherUI - site.js (GÜNCEL)
   - Navbar active + scroll effect
   - Reveal animations
   - About fun stats hover
   - Home: Next-3-days forecast chart (tempChart)
   - Home: Last-3-days observations chart (obsChart)
   - ForecastHistory: Past 3 days forecast chart (pastForecastChart)
   - Cinematic background (aurora + stardust)
   - Magnetic cards + shine + ripples (kartlarda var)
   - Chart üstünde particle/ripple YOK (kullanıcı isteği)
   ========================================================= */

(() => {
    // Kullanıcı "hareket azalt" seçmişse ağır animasyonları kapat
    const reduce =
        window.matchMedia &&
        window.matchMedia("(prefers-reduced-motion: reduce)").matches;

    // -----------------------------
    // 0) Utilities
    // -----------------------------
    const clamp = (v, min, max) => Math.max(min, Math.min(max, v));
    const lerp = (a, b, t) => a + (b - a) * t;

    // -----------------------------
    // 1) Navbar: aktif link + scroll class
    // -----------------------------
    const markActiveNav = () => {
        const path = (window.location.pathname || "/").toLowerCase();
        const links = document.querySelectorAll(".app-navbar .nav-link");

        links.forEach((a) => {
            a.classList.remove("active");
            const href = (a.getAttribute("href") || "").toLowerCase();
            if (!href) return;

            if (path === "/" && (href === "/" || href.includes("/home/index"))) {
                a.classList.add("active");
                return;
            }

            const cleanHref = href.replace(/\/$/, "");
            if (cleanHref && cleanHref !== "/" && path.includes(cleanHref)) {
                a.classList.add("active");
            }
        });
    };

    const navbarScrollEffect = () => {
        const nav = document.querySelector(".app-navbar");
        if (!nav) return;

        const onScroll = () => {
            nav.classList.toggle("is-scrolled", (window.scrollY || 0) > 10);
        };

        window.addEventListener("scroll", onScroll, { passive: true });
        onScroll();
    };

    // -----------------------------
    // 2) Reveal animasyon (IntersectionObserver)
    // -----------------------------
    const revealOnView = () => {
        const els = document.querySelectorAll(
            ".app-hero, .app-surface, .page-card, .about-hero, .about-stat, .wc-surface, .wc-card, .chart-wrap"
        );
        if (!("IntersectionObserver" in window) || !els.length) return;

        els.forEach((el) => el.classList.add("reveal"));

        const io = new IntersectionObserver(
            (entries) => {
                entries.forEach((e) => {
                    if (e.isIntersecting) {
                        e.target.classList.add("reveal-in");
                        io.unobserve(e.target);
                    }
                });
            },
            { threshold: 0.12 }
        );

        els.forEach((el) => io.observe(el));
    };

    // -----------------------------
    // 3) About stat kartları: fun hover + sparkle
    // -----------------------------
    const funStats = () => {
        const stats = document.querySelectorAll(".about-hero .about-stat");
        if (!stats.length) return;
        if (reduce) return;

        const classes = ["fun-bounce", "fun-wiggle", "fun-jelly", "fun-pop"];
        const pick = () => classes[Math.floor(Math.random() * classes.length)];
        const clear = (el) => classes.forEach((c) => el.classList.remove(c));

        const sparkle = (el) => {
            const s = document.createElement("span");
            s.className = "sparkle";
            s.style.left = `${Math.random() * 70 + 10}%`;
            s.style.top = `${Math.random() * 50 + 10}%`;
            el.appendChild(s);
            setTimeout(() => s.remove(), 650);
        };

        stats.forEach((card) => {
            card.addEventListener("pointerenter", () => {
                clear(card);
                void card.offsetWidth; // reflow: animasyonu yeniden başlat
                card.classList.add(pick());

                sparkle(card);
                setTimeout(() => sparkle(card), 90);
                setTimeout(() => sparkle(card), 180);
            });

            card.addEventListener("animationend", () => clear(card));
        });
    };

    // =========================================================
    // 4) HOME — Next 3 Days Forecast Chart (tempChart)
    //    - Data: <script id="next3days-data" type="application/json">{...}</script>
    // =========================================================
    const initNext3DaysChart = () => {
        const canvas = document.getElementById("tempChart");
        const dataEl = document.getElementById("next3days-data");
        if (!canvas || !dataEl) return;

        if (!window.Chart) return;

        let payload;
        try {
            payload = JSON.parse(dataEl.textContent || "{}");
        } catch (e) {
            console.warn("next3days-data JSON parse hatası:", e);
            return;
        }

        const points = (payload.days || [])
            .flatMap((d) => d.points || [])
            .filter((p) => p && p.forecast_for);

        if (!points.length) return;

        const labels = [];
        const temps = [];
        const precs = [];
        const dayKeys = [];

        for (const p of points) {
            const dt = new Date(p.forecast_for);

            // Label: dd.MM HH:00
            const dd = String(dt.getDate()).padStart(2, "0");
            const mm = String(dt.getMonth() + 1).padStart(2, "0");
            const hh = String(dt.getHours()).padStart(2, "0");
            labels.push(`${dd}.${mm} ${hh}:00`);

            temps.push(p.temperature_c ?? null);
            precs.push(p.precip_mm ?? 0);

            // Gün değişimini yakalamak için anahtar
            const y = dt.getFullYear();
            const m = String(dt.getMonth() + 1).padStart(2, "0");
            const d = String(dt.getDate()).padStart(2, "0");
            dayKeys.push(`${y}-${m}-${d}`);
        }

        // Gün kırılımları (dikey çizgi)
        const dayBreaks = [];
        for (let i = 1; i < dayKeys.length; i++) {
            if (dayKeys[i] !== dayKeys[i - 1]) dayBreaks.push(i);
        }

        // Dikey gün ayraç çizgileri plugin
        const daySeparatorPlugin = {
            id: "daySeparators",
            afterDraw(chart) {
                const { ctx, chartArea, scales } = chart;
                if (!chartArea) return;

                ctx.save();
                ctx.strokeStyle = "rgba(255,255,255,.10)";
                ctx.lineWidth = 1;

                for (const idx of dayBreaks) {
                    const x = scales.x.getPixelForValue(idx);
                    ctx.beginPath();
                    ctx.moveTo(x, chartArea.top);
                    ctx.lineTo(x, chartArea.bottom);
                    ctx.stroke();
                }

                ctx.restore();
            },
        };

        // Canvas gradient (sıcaklık doldurma)
        const ctx = canvas.getContext("2d");
        const gradient = ctx.createLinearGradient(0, 0, 0, canvas.height);
        gradient.addColorStop(0, "rgba(99,102,241,.45)");
        gradient.addColorStop(1, "rgba(99,102,241,0)");

        // Sayfada tekrar init olursa eski chart'ı temizle
        if (canvas.__chart) {
            canvas.__chart.destroy();
            canvas.__chart = null;
        }

        // Chart oluştur
        const chart = new Chart(ctx, {
            data: {
                labels,
                datasets: [
                    {
                        type: "line",
                        label: "Sıcaklık (°C)",
                        data: temps,
                        tension: 0.35,
                        borderWidth: 2,
                        pointRadius: 0,
                        pointHoverRadius: 5,
                        fill: true,
                        backgroundColor: gradient,
                        borderColor: "rgba(99,102,241,.95)",
                        yAxisID: "y",
                    },
                    {
                        type: "bar",
                        label: "Yağış (mm)",
                        data: precs,
                        yAxisID: "y1",
                        borderRadius: 10,
                        barThickness: 10,
                        backgroundColor: "rgba(16,185,129,.35)",
                        borderColor: "rgba(16,185,129,.55)",
                    },
                ],
            },
            plugins: [daySeparatorPlugin],
            options: {
                responsive: true,
                maintainAspectRatio: false,
                animation: { duration: 900, easing: "easeOutQuart" },
                interaction: { mode: "index", intersect: false },
                plugins: {
                    legend: { display: false },
                    tooltip: {
                        padding: 12,
                        callbacks: {
                            title: (items) => items?.[0]?.label ?? "",
                            label: (item) => {
                                const v = item.raw;
                                if (item.dataset.type === "bar") return `Yağış: ${v ?? 0} mm`;
                                return v == null ? "Sıcaklık: Veri yok" : `Sıcaklık: ${v} °C`;
                            },
                        },
                    },
                },
                scales: {
                    x: {
                        ticks: { maxTicksLimit: 8, color: "rgba(255,255,255,.78)" },
                        grid: { color: "rgba(255,255,255,.06)" },
                    },
                    y: {
                        position: "left",
                        ticks: { color: "rgba(255,255,255,.78)" },
                        grid: { color: "rgba(255,255,255,.06)" },
                    },
                    y1: {
                        position: "right",
                        beginAtZero: true,
                        ticks: { color: "rgba(255,255,255,.65)" },
                        grid: { drawOnChartArea: false },
                    },
                },
            },
        });

        // FX sistemi chart'ı buradan yakalıyor
        canvas.__chart = chart;
    };

    // =========================================================
    // 4B) HOME — Last 3 Days Observations Chart (obsChart)
    //    - Data: <script id="obs-data" type="application/json">[...]</script>
    // =========================================================
    const initLastDaysObsChart = () => {
        const canvas = document.getElementById("obsChart");
        const dataEl = document.getElementById("obs-data");
        if (!canvas || !dataEl) return;

        if (!window.Chart) {
            console.warn("Chart.js yok. _Layout.cshtml içinde Chart.js site.js'den önce yüklenmeli.");
            return;
        }

        let list;
        try {
            list = JSON.parse(dataEl.textContent || "[]");
        } catch (e) {
            console.error("obs-data JSON parse hatası:", e);
            return;
        }

        if (!Array.isArray(list) || list.length === 0) return;

        // observed_at'e göre sırala
        list.sort((a, b) => new Date(a.observed_at) - new Date(b.observed_at));

        const labels = [];
        const temps = [];
        const precs = [];
        const dayKeys = [];

        for (const o of list) {
            if (!o?.observed_at) continue;

            const dt = new Date(o.observed_at);

            const dd = String(dt.getDate()).padStart(2, "0");
            const mm = String(dt.getMonth() + 1).padStart(2, "0");
            const hh = String(dt.getHours()).padStart(2, "0");
            labels.push(`${dd}.${mm} ${hh}:00`);

            temps.push(o.temperature_c ?? null);
            precs.push(o.precip_mm ?? 0);

            const y = dt.getFullYear();
            const m = String(dt.getMonth() + 1).padStart(2, "0");
            const d = String(dt.getDate()).padStart(2, "0");
            dayKeys.push(`${y}-${m}-${d}`);
        }

        // Gün ayraçları
        const dayBreaks = [];
        for (let i = 1; i < dayKeys.length; i++) {
            if (dayKeys[i] !== dayKeys[i - 1]) dayBreaks.push(i);
        }

        const daySeparatorPlugin = {
            id: "obsDaySeparators",
            afterDraw(chart) {
                const { ctx, chartArea, scales } = chart;
                if (!chartArea) return;

                ctx.save();
                ctx.strokeStyle = "rgba(255,255,255,.10)";
                ctx.lineWidth = 1;

                for (const idx of dayBreaks) {
                    const x = scales.x.getPixelForValue(idx);
                    ctx.beginPath();
                    ctx.moveTo(x, chartArea.top);
                    ctx.lineTo(x, chartArea.bottom);
                    ctx.stroke();
                }

                ctx.restore();
            },
        };

        // Eski chart varsa temizle
        if (canvas.__chart) {
            canvas.__chart.destroy();
            canvas.__chart = null;
        }

        const ctx = canvas.getContext("2d");

        const chart = new Chart(ctx, {
            data: {
                labels,
                datasets: [
                    {
                        type: "line",
                        label: "Sıcaklık (°C)",
                        data: temps,
                        tension: 0.35,
                        borderWidth: 2,
                        pointRadius: 0,
                        fill: false,
                        yAxisID: "y",
                    },
                    {
                        type: "bar",
                        label: "Yağış (mm)",
                        data: precs,
                        borderWidth: 0,
                        borderRadius: 10,
                        barThickness: 10,
                        yAxisID: "y1",
                    },
                ],
            },
            plugins: [daySeparatorPlugin],
            options: {
                responsive: true,
                maintainAspectRatio: false,
                animation: { duration: 700, easing: "easeOutQuart" },
                interaction: { mode: "index", intersect: false },
                plugins: { legend: { display: false }, tooltip: { padding: 12 } },
                scales: {
                    x: {
                        ticks: { maxTicksLimit: 10, color: "rgba(255,255,255,.78)" },
                        grid: { color: "rgba(255,255,255,.06)" },
                    },
                    y: {
                        position: "left",
                        ticks: { color: "rgba(255,255,255,.78)" },
                        grid: { color: "rgba(255,255,255,.06)" },
                    },
                    y1: {
                        position: "right",
                        beginAtZero: true,
                        ticks: { color: "rgba(255,255,255,.65)" },
                        grid: { drawOnChartArea: false },
                    },
                },
            },
        });

        canvas.__chart = chart;
    };

    // =========================================================
    // 4C) ForecastHistory — Past 3 Days Forecast Chart (pastForecastChart)
    //    - Data: <script id="past-forecast-data" type="application/json">[...]</script>
    // =========================================================
    const initPastForecastChart = () => {
        const canvas = document.getElementById("pastForecastChart");
        const dataEl = document.getElementById("past-forecast-data");
        if (!canvas || !dataEl) return;

        if (!window.Chart) return;

        let list;
        try {
            list = JSON.parse(dataEl.textContent || "[]");
        } catch (e) {
            console.error("past-forecast-data JSON parse hatası:", e);
            return;
        }

        if (!Array.isArray(list) || list.length === 0) return;

        // forecast_for'a göre sırala
        list.sort((a, b) => new Date(a.forecast_for) - new Date(b.forecast_for));

        const labels = [];
        const temps = [];
        const precs = [];
        const dayKeys = [];

        for (const p of list) {
            if (!p?.forecast_for) continue;

            const dt = new Date(p.forecast_for);

            const dd = String(dt.getDate()).padStart(2, "0");
            const mm = String(dt.getMonth() + 1).padStart(2, "0");
            const hh = String(dt.getHours()).padStart(2, "0");
            labels.push(`${dd}.${mm} ${hh}:00`);

            temps.push(p.temperature_c ?? null);
            precs.push(p.precip_mm ?? 0);

            const y = dt.getFullYear();
            const m = String(dt.getMonth() + 1).padStart(2, "0");
            const d = String(dt.getDate()).padStart(2, "0");
            dayKeys.push(`${y}-${m}-${d}`);
        }

        const dayBreaks = [];
        for (let i = 1; i < dayKeys.length; i++) {
            if (dayKeys[i] !== dayKeys[i - 1]) dayBreaks.push(i);
        }

        const daySeparatorPlugin = {
            id: "pastDaySeparators",
            afterDraw(chart) {
                const { ctx, chartArea, scales } = chart;
                if (!chartArea) return;

                ctx.save();
                ctx.strokeStyle = "rgba(255,255,255,.10)";
                ctx.lineWidth = 1;

                for (const idx of dayBreaks) {
                    const x = scales.x.getPixelForValue(idx);
                    ctx.beginPath();
                    ctx.moveTo(x, chartArea.top);
                    ctx.lineTo(x, chartArea.bottom);
                    ctx.stroke();
                }

                ctx.restore();
            },
        };

        if (canvas.__chart) {
            canvas.__chart.destroy();
            canvas.__chart = null;
        }

        const ctx = canvas.getContext("2d");

        const chart = new Chart(ctx, {
            data: {
                labels,
                datasets: [
                    {
                        type: "line",
                        label: "Sıcaklık (°C)",
                        data: temps,
                        tension: 0.35,
                        borderWidth: 2,
                        pointRadius: 0,
                        fill: false,
                        yAxisID: "y",
                    },
                    {
                        type: "bar",
                        label: "Yağış (mm)",
                        data: precs,
                        borderWidth: 0,
                        borderRadius: 10,
                        barThickness: 10,
                        yAxisID: "y1",
                    },
                ],
            },
            plugins: [daySeparatorPlugin],
            options: {
                responsive: true,
                maintainAspectRatio: false,
                animation: { duration: 800, easing: "easeOutQuart" },
                interaction: { mode: "index", intersect: false },
                plugins: { legend: { display: false }, tooltip: { padding: 12 } },
                scales: {
                    x: {
                        ticks: { maxTicksLimit: 10, color: "rgba(255,255,255,.78)" },
                        grid: { color: "rgba(255,255,255,.06)" },
                    },
                    y: {
                        position: "left",
                        ticks: { color: "rgba(255,255,255,.78)" },
                        grid: { color: "rgba(255,255,255,.06)" },
                    },
                    y1: {
                        position: "right",
                        beginAtZero: true,
                        ticks: { color: "rgba(255,255,255,.65)" },
                        grid: { drawOnChartArea: false },
                    },
                },
            },
        });

        canvas.__chart = chart;
    };

    // -----------------------------
    // 5) CINEMATIC BACKGROUND (Aurora + Stardust)
    // -----------------------------
    const pointer = {
        x: innerWidth * 0.5,
        y: innerHeight * 0.4,
        active: false,
    };

    function initCinematicBackground() {
        if (reduce) return null;

        const c = document.createElement("canvas");
        c.className = "fx-bg-canvas";
        document.body.appendChild(c);

        const ctx = c.getContext("2d", { alpha: true });
        let dpr = Math.max(1, Math.min(2, window.devicePixelRatio || 1));

        const S = {
            w: 0,
            h: 0,
            t: 0,
            blobs: [],
            dust: [],
            ripples: [],
        };

        const colors = [
            { r: 99, g: 102, b: 241 }, // indigo
            { r: 16, g: 185, b: 129 }, // emerald
            { r: 236, g: 72, b: 153 }, // pink
        ];

        function resize() {
            S.w = Math.floor(innerWidth * dpr);
            S.h = Math.floor(innerHeight * dpr);
            c.width = S.w;
            c.height = S.h;
            c.style.width = innerWidth + "px";
            c.style.height = innerHeight + "px";
        }

        function makeBlob(i) {
            const col = colors[i % colors.length];
            return {
                x: Math.random() * S.w,
                y: Math.random() * S.h,
                r: (240 + Math.random() * 520) * dpr,
                a: 0.16 + Math.random() * 0.16,
                vx: (-0.18 + Math.random() * 0.36) * dpr,
                vy: (-0.16 + Math.random() * 0.32) * dpr,
                wob: Math.random() * 10,
                col,
            };
        }

        function makeDust() {
            return {
                x: Math.random() * S.w,
                y: Math.random() * S.h,
                vx: (-0.14 + Math.random() * 0.28) * dpr,
                vy: (-0.14 + Math.random() * 0.28) * dpr,
                r: (0.8 + Math.random() * 2.2) * dpr,
                a: 0.08 + Math.random() * 0.2,
                tw: Math.random() * 10,
            };
        }

        // Ripple API (kart click/hover efektinde kullanıyoruz)
        function addRipple(screenX, screenY, strength = 1) {
            S.ripples.push({ x: screenX * dpr, y: screenY * dpr, t: 0, s: strength });
            if (S.ripples.length > 18) S.ripples.shift();
        }
        c.__fxAddRipple = addRipple;

        resize();
        S.blobs = Array.from({ length: 8 }, (_, i) => makeBlob(i));
        S.dust = Array.from({ length: 150 }, () => makeDust());

        function frame() {
            S.t += 0.016;

            ctx.clearRect(0, 0, S.w, S.h);

            // çok hafif karartma (iz bırakma hissi)
            ctx.globalCompositeOperation = "source-over";
            ctx.fillStyle = "rgba(11,16,32,0.08)";
            ctx.fillRect(0, 0, S.w, S.h);

            // Aurora additive glow
            ctx.globalCompositeOperation = "lighter";

            const px = pointer.x * dpr;
            const py = pointer.y * dpr;

            for (const b of S.blobs) {
                // pointer'a çok küçük çekim
                const ax = (px - b.x) * 0.0000032;
                const ay = (py - b.y) * 0.000003;
                b.vx += ax;
                b.vy += ay;

                b.x += b.vx + Math.sin(S.t * 0.7 + b.wob) * 0.12 * dpr;
                b.y += b.vy + Math.cos(S.t * 0.62 + b.wob) * 0.1 * dpr;

                if (b.x < -b.r) b.x = S.w + b.r;
                if (b.x > S.w + b.r) b.x = -b.r;
                if (b.y < -b.r) b.y = S.h + b.r;
                if (b.y > S.h + b.r) b.y = -b.r;

                const g = ctx.createRadialGradient(b.x, b.y, 0, b.x, b.y, b.r);
                g.addColorStop(0, `rgba(${b.col.r},${b.col.g},${b.col.b},${b.a})`);
                g.addColorStop(0.6, `rgba(${b.col.r},${b.col.g},${b.col.b},${b.a * 0.32})`);
                g.addColorStop(1, `rgba(${b.col.r},${b.col.g},${b.col.b},0)`);

                ctx.fillStyle = g;
                ctx.beginPath();
                ctx.arc(b.x, b.y, b.r, 0, Math.PI * 2);
                ctx.fill();
            }

            // Stardust twinkle
            for (const p of S.dust) {
                p.tw += 0.03;
                p.x += p.vx;
                p.y += p.vy;

                if (p.x < -20) p.x = S.w + 20;
                if (p.x > S.w + 20) p.x = -20;
                if (p.y < -20) p.y = S.h + 20;
                if (p.y > S.h + 20) p.y = -20;

                const tw = (Math.sin(p.tw) + 1) * 0.5;
                ctx.fillStyle = `rgba(255,255,255,${p.a * (0.3 + tw)})`;
                ctx.beginPath();
                ctx.arc(p.x, p.y, p.r * (0.7 + tw * 0.6), 0, Math.PI * 2);
                ctx.fill();
            }

            // UI ripples (kart click/hover)
            for (let i = S.ripples.length - 1; i >= 0; i--) {
                const r = S.ripples[i];
                r.t += 0.022;

                const rad = (r.t * 560 * r.s) * dpr;
                const a = (1 - r.t) * 0.22;
                if (a <= 0) {
                    S.ripples.splice(i, 1);
                    continue;
                }

                const gg = ctx.createRadialGradient(r.x, r.y, rad * 0.2, r.x, r.y, rad);
                gg.addColorStop(0, `rgba(255,255,255,${a * 0.45})`);
                gg.addColorStop(0.35, `rgba(255,255,255,${a * 0.18})`);
                gg.addColorStop(1, `rgba(255,255,255,0)`);

                ctx.fillStyle = gg;
                ctx.beginPath();
                ctx.arc(r.x, r.y, rad, 0, Math.PI * 2);
                ctx.fill();
            }

            requestAnimationFrame(frame);
        }

        window.addEventListener(
            "resize",
            () => {
                dpr = Math.max(1, Math.min(2, window.devicePixelRatio || 1));
                resize();
            },
            { passive: true }
        );

        requestAnimationFrame(frame);
        return c;
    }

    // -----------------------------
    // 6) DOM FX: giriş + ripple
    // -----------------------------
    function addEntranceFx() {
        if (reduce) return;
        document.querySelectorAll(".app-hero, .app-surface, .chart-wrap").forEach((el) => {
            el.classList.add("fx-enter");
            requestAnimationFrame(() => el.classList.add("fx-in"));
        });
    }

    function spawnDomRipple(targetEl, clientX, clientY) {
        if (reduce) return;
        const r = targetEl.getBoundingClientRect();
        const x = clientX - r.left;
        const y = clientY - r.top;

        const div = document.createElement("div");
        div.className = "fx-ripple";
        div.style.left = x + "px";
        div.style.top = y + "px";
        targetEl.appendChild(div);
        setTimeout(() => div.remove(), 950);
    }

    // -----------------------------
    // 7) Magnetic Glass Cards (kartlarda ripple var)
    // -----------------------------
    function attachMagneticCards(bgCanvas) {
        if (reduce) return;

        const cards = document.querySelectorAll(".wc-card");
        if (!cards.length) return;

        cards.forEach((card) => {
            let raf = 0;
            let tx = 0, ty = 0;
            let cx = 0, cy = 0;
            let rx = 0, ry = 0;

            const animate = () => {
                cx = lerp(cx, tx, 0.18);
                cy = lerp(cy, ty, 0.18);

                const nx = cx / card.clientWidth - 0.5;
                const ny = cy / card.clientHeight - 0.5;

                rx = lerp(rx, clamp(-ny * 10, -8, 8), 0.14);
                ry = lerp(ry, clamp(nx * 14, -12, 12), 0.14);

                card.style.transform = `perspective(950px) rotateX(${rx}deg) rotateY(${ry}deg) translateY(-4px)`;
                card.style.setProperty("--mx", `${cx}px`);
                card.style.setProperty("--my", `${cy}px`);

                raf = requestAnimationFrame(animate);
            };

            card.addEventListener(
                "pointermove",
                (e) => {
                    const rect = card.getBoundingClientRect();
                    tx = e.clientX - rect.left;
                    ty = e.clientY - rect.top;
                    card.classList.add("fx-hot");

                    // Kartlarda hafif ripple (WOW)
                    if (Math.random() < 0.07) spawnDomRipple(card, e.clientX, e.clientY);
                    if (bgCanvas?.__fxAddRipple && Math.random() < 0.1) {
                        bgCanvas.__fxAddRipple(e.clientX, e.clientY, 0.85);
                    }

                    if (!raf) raf = requestAnimationFrame(animate);
                },
                { passive: true }
            );

            card.addEventListener(
                "pointerleave",
                () => {
                    cancelAnimationFrame(raf);
                    raf = 0;
                    card.classList.remove("fx-hot");
                    card.style.transform = "";
                },
                { passive: true }
            );

            card.addEventListener("click", (e) => {
                spawnDomRipple(card, e.clientX, e.clientY);
                bgCanvas?.__fxAddRipple?.(e.clientX, e.clientY, 1.35);
            });
        });
    }

    // -----------------------------
    // 8) Chart spotlight (SADECE ışık / shine)
    //    ❌ Grafik üstünde particle / ripple YOK
    // -----------------------------
    function attachChartSpotlight() {
        // Sayfada birden fazla chart-wrap olabilir (Home’da 2 chart gibi).
        // O yüzden hepsine bağlanıyoruz.
        const wraps = document.querySelectorAll(".chart-wrap");
        if (!wraps.length) return;

        wraps.forEach((wrap) => {
            wrap.addEventListener(
                "pointermove",
                (e) => {
                    const r = wrap.getBoundingClientRect();
                    wrap.style.setProperty("--mx", `${e.clientX - r.left}px`);
                    wrap.style.setProperty("--my", `${e.clientY - r.top}px`);
                    wrap.classList.add("fx-hot");
                },
                { passive: true }
            );

            wrap.addEventListener(
                "pointerleave",
                () => wrap.classList.remove("fx-hot"),
                { passive: true }
            );
        });
    }

    // -----------------------------
    // 9) Neon Chart UI: badge + crosshair + glow point
    //    - SADECE Home’daki tempChart için (obsChart / pastForecastChart'e karışmasın)
    // -----------------------------
    function attachNeonChartUiForTempChart() {
        const canvas = document.getElementById("tempChart");
        if (!canvas) return;

        const wrap = canvas.closest(".chart-wrap") || canvas.parentElement;
        if (!wrap) return;

        // floating badge
        if (!wrap.querySelector(".fx-chart-badge")) {
            const badge = document.createElement("div");
            badge.className = "fx-chart-badge";
            badge.innerHTML = `<div><b>—</b></div>`;
            wrap.appendChild(badge);
        }
        const badge = wrap.querySelector(".fx-chart-badge");

        // chart hazır olana kadar bekle
        const waitForChart = (tries = 0) => {
            const chart = canvas.__chart;
            if (!chart) {
                if (tries < 120) return requestAnimationFrame(() => waitForChart(tries + 1));
                return;
            }

            const onMove = (evt) => {
                const elements = chart.getElementsAtEventForMode(
                    evt,
                    "index",
                    { intersect: false },
                    false
                );

                if (!elements?.length) {
                    badge.style.display = "none";
                    chart.draw();
                    return;
                }

                const idx = elements[0].index;
                const label = chart.data.labels[idx];
                const tempVal = chart.data.datasets[0]?.data?.[idx];
                const precVal = chart.data.datasets[1]?.data?.[idx];

                badge.style.display = "block";
                badge.innerHTML = `
          <div style="font-weight:900; margin-bottom:4px;">${label}</div>
          <div>Sıcaklık: <b>${tempVal ?? "—"}°C</b></div>
          <div>Yağış: <b>${precVal ?? 0} mm</b></div>`;

                chart.draw();

                requestAnimationFrame(() => {
                    const { ctx, chartArea, scales } = chart;
                    if (!chartArea) return;

                    const px = scales.x.getPixelForValue(idx);
                    const py = scales.y.getPixelForValue(tempVal ?? 0);

                    ctx.save();
                    ctx.globalCompositeOperation = "lighter";

                    // neon vertical crosshair
                    ctx.strokeStyle = "rgba(255,255,255,.16)";
                    ctx.lineWidth = 1;
                    ctx.beginPath();
                    ctx.moveTo(px, chartArea.top);
                    ctx.lineTo(px, chartArea.bottom);
                    ctx.stroke();

                    // glow point
                    ctx.fillStyle = "rgba(255,255,255,.08)";
                    ctx.beginPath();
                    ctx.arc(px, py, 18, 0, Math.PI * 2);
                    ctx.fill();

                    ctx.fillStyle = "rgba(99,102,241,.40)";
                    ctx.beginPath();
                    ctx.arc(px, py, 10, 0, Math.PI * 2);
                    ctx.fill();

                    ctx.fillStyle = "rgba(255,255,255,.92)";
                    ctx.beginPath();
                    ctx.arc(px, py, 3.2, 0, Math.PI * 2);
                    ctx.fill();

                    ctx.restore();
                });
            };

            canvas.addEventListener("pointermove", onMove, { passive: true });
            canvas.addEventListener(
                "pointerleave",
                () => {
                    badge.style.display = "none";
                    chart.draw();
                },
                { passive: true }
            );
        };

        waitForChart();
    }

    // -----------------------------
    // 10) Pointer tracking (arka plan aurora pointer’ı takip etsin)
    // -----------------------------
    function trackPointer() {
        window.addEventListener(
            "pointermove",
            (e) => {
                pointer.active = true;
                pointer.x = e.clientX;
                pointer.y = e.clientY;
            },
            { passive: true }
        );
        window.addEventListener(
            "pointerleave",
            () => (pointer.active = false),
            { passive: true }
        );
    }

    // -----------------------------
    // BOOT
    // -----------------------------
    document.addEventListener("DOMContentLoaded", () => {
        // Navbar + küçük UI davranışları
        markActiveNav();
        navbarScrollEffect();
        revealOnView();
        funStats();

        // ✅ Chart init’leri (sayfada varsa çalışır, yoksa sessizce çıkar)
        initNext3DaysChart();     // Home
        initLastDaysObsChart();   // Home
        initPastForecastChart();  // ForecastHistory

        // Cinematic background + kart efektleri
        trackPointer();
        const bg = initCinematicBackground();
        addEntranceFx();
        attachMagneticCards(bg);

        // Chart wrap spotlight (tüm chart-wrap’lerde çalışır)
        attachChartSpotlight();

        // Neon UI sadece tempChart’a
        attachNeonChartUiForTempChart();
    });
})();



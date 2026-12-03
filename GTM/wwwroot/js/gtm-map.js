(function () {
    // Окно Нярминского: долгота 76.15–78.15, широта 66.62–67.24.
    // Схемы вне этого окна переносятся сюда с сохранением взаимного расположения,
    // чтобы подложка ГСС была одной и той же.
    const frame = { lon0: 76.15, lon1: 78.15, lat0: 66.62, lat1: 67.24 };

    function prepare(raw) {
        const points = (raw || []).filter(function (p) {
            return Number.isFinite(+p.x) && Number.isFinite(+p.y);
        });
        const geo = points.length > 0 && points.every(function (p) {
            return Math.abs(+p.x) <= 180 && Math.abs(+p.y) <= 90;
        });
        const inFrame = geo && points.every(function (p) {
            return +p.x >= 75 && +p.x <= 80 && +p.y >= 66 && +p.y <= 68.2;
        });
        let minX = Infinity, maxX = -Infinity, minY = Infinity, maxY = -Infinity;
        points.forEach(function (p) {
            minX = Math.min(minX, +p.x);
            maxX = Math.max(maxX, +p.x);
            minY = Math.min(minY, +p.y);
            maxY = Math.max(maxY, +p.y);
        });
        const sx = Math.max(1e-9, maxX - minX);
        const sy = Math.max(1e-9, maxY - minY);
        const placed = points.map(function (p) {
            const x = +p.x;
            const y = +p.y;
            const lng = inFrame ? x : frame.lon0 + (x - minX) / sx * (frame.lon1 - frame.lon0);
            const lat = inFrame ? y : frame.lat0 + (y - minY) / sy * (frame.lat1 - frame.lat0);
            const copy = {};
            Object.keys(p).forEach(function (key) { copy[key] = p[key]; });
            copy.lat = lat;
            copy.lng = lng;
            return copy;
        });
        return { points: placed, reprojected: !inFrame && points.length > 0 };
    }

    function tiles(map) {
        L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
            attribution: "&copy; OpenStreetMap",
            maxZoom: 19
        }).addTo(map);
    }

    function legend(map) {
        const control = L.control({ position: "bottomleft" });
        control.onAdd = function () {
            const div = L.DomUtil.create("div", "legend-box");
            div.innerHTML =
                "<div><i class='lg lg-well'></i> добыча</div>" +
                "<div><i class='lg lg-inj'></i> закачка</div>" +
                "<div><i class='lg lg-hub'></i> УКПГ / ГПЗ</div>" +
                "<div><i class='lg lg-line'></i> шлейф</div>";
            return div;
        };
        control.addTo(map);
    }

    window.GtmMap = { prepare: prepare, tiles: tiles, legend: legend };
})();

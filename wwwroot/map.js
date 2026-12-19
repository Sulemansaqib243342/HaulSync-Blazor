window.hsMaps = window.hsMaps || {};

window.hsMapRender = function (elId, oLat, oLon, oName, dLat, dLon, dName, cLat, cLon, step) {
    const el = document.getElementById(elId);
    if (!el || typeof L === 'undefined') return;

    let entry = window.hsMaps[elId];
    if (!entry) {
        const map = L.map(elId, { zoomControl: true, scrollWheelZoom: false });
        L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
            attribution: '&copy; OpenStreetMap'
        }).addTo(map);
        entry = { map, layer: L.layerGroup().addTo(map) };
        window.hsMaps[elId] = entry;
        map.fitBounds([[oLat, oLon], [dLat, dLon]], { padding: [26, 26] });
    }

    entry.layer.clearLayers();
    L.polyline([[oLat, oLon], [dLat, dLon]], { color: '#94a3b8', weight: 4, dashArray: '6 6' }).addTo(entry.layer);
    L.polyline([[oLat, oLon], [cLat, cLon]], { color: '#2563eb', weight: 5 }).addTo(entry.layer);

    L.circleMarker([oLat, oLon], { radius: 6, color: '#0f172a', fillColor: '#0f172a', fillOpacity: 1 })
        .bindPopup('Origin: ' + oName).addTo(entry.layer);
    L.circleMarker([dLat, dLon], { radius: 6, color: '#16a34a', fillColor: '#16a34a', fillOpacity: 1 })
        .bindPopup('Destination: ' + dName).addTo(entry.layer);
    L.circleMarker([cLat, cLon], { radius: 8, color: '#ffffff', weight: 3, fillColor: '#2563eb', fillOpacity: 1 })
        .bindPopup('Truck (' + step + ')').addTo(entry.layer);
};

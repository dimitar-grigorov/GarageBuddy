// A map is <div class="map"> with data-coordinates to show a place, or with data-input to choose one for a field.
const middleOfBulgaria = [42.7339, 25.4858];

function readCoordinates(text) {
  const parts = (text ?? '').split(',').map(part => Number.parseFloat(part));
  return parts.length === 2 && parts.every(Number.isFinite) ? parts : null;
}

document.querySelectorAll('.map').forEach(element => {
  const input = element.dataset.input ? document.getElementById(element.dataset.input) : null;
  const place = readCoordinates(input ? input.value : element.dataset.coordinates);

  const map = L.map(element).setView(place ?? middleOfBulgaria, place ? 14 : 7);
  L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
    maxZoom: 19,
    attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
  }).addTo(map);
  const marker = L.marker(place ?? middleOfBulgaria, { draggable: input !== null }).addTo(map);

  if (!input) {
    return;
  }

  function choose(position) {
    marker.setLatLng(position);
    const { lat, lng } = marker.getLatLng();
    input.value = `${lat.toFixed(6)}, ${lng.toFixed(6)}`;
  }

  marker.on('dragend', () => choose(marker.getLatLng()));
  map.on('click', event => choose(event.latlng));

  document.getElementById('whereAmI')?.addEventListener('click', () => {
    navigator.geolocation?.getCurrentPosition(({ coords }) => {
      const position = [coords.latitude, coords.longitude];
      map.setView(position, 16);
      choose(position);
    });
  });
});

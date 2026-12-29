// A map is <div class="map"> with data-coordinates to show a place, or with data-input to choose one for a field.
const middleOfBulgaria = [42.7339, 25.4858];

function readCoordinates(text) {
  const parts = (text ?? '').split(',').map(part => Number.parseFloat(part));
  return parts.length === 2 && parts.every(Number.isFinite) ? parts : null;
}

document.querySelectorAll('.map').forEach(element => {
  const input = element.dataset.input ? document.getElementById(element.dataset.input) : null;
  const place = readCoordinates(input ? input.value : element.dataset.coordinates);

  // On a phone one finger scrolls the page and two move the map.
  const map = L.map(element, { dragging: !L.Browser.mobile }).setView(place ?? middleOfBulgaria, place ? 14 : 7);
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

    // A script writes in silence, and the check of the form waits for this.
    input.dispatchEvent(new Event('input', { bubbles: true }));
  }

  marker.on('dragend', () => choose(marker.getLatLng()));
  map.on('click', event => choose(event.latlng));

  function explain() {
    Swal.fire({
      icon: 'info',
      text: window.isSecureContext
        ? 'The browser did not say where you are. Allow it to use your location, or click the place on the map.'
        : 'A browser says where you are only to a site with https. Click the place on the map instead.',
    });
  }

  document.getElementById('useMyLocation')?.addEventListener('click', () => {
    if (!navigator.geolocation) {
      explain();
      return;
    }

    navigator.geolocation.getCurrentPosition(({ coords }) => {
      const position = [coords.latitude, coords.longitude];
      map.setView(position, 16);
      choose(position);
    }, explain);
  });
});

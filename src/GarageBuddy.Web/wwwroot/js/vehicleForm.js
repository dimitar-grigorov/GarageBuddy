// Another brand means another list of models.
const modelsUrl = document.getElementById('vehicleForm').dataset.models;
const brand = document.getElementById('BrandId');
const model = document.getElementById('BrandModelId');

brand.addEventListener('change', async () => {
  const chosen = brand.value;
  model.length = 1;
  if (!chosen) {
    return;
  }

  const response = await fetch(`${modelsUrl}?brandId=${encodeURIComponent(chosen)}`);
  const models = response.ok ? await response.json() : [];

  // An answer for a brand that is no longer chosen is late and of no use.
  if (brand.value === chosen) {
    models.forEach(m => model.add(new Option(m.text, m.id)));
  }
});

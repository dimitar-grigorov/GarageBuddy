// Another brand means another list of models.
const modelsUrl = document.currentScript.dataset.models;
const brand = document.getElementById('BrandId');
const model = document.getElementById('BrandModelId');
const message = document.querySelector('[data-valmsg-for=BrandModelId]');

brand.addEventListener('change', async () => {
  const chosen = brand.value;
  model.length = 1;
  if (!chosen) {
    return;
  }

  // When the login has ended, the answer is the login page.
  const response = await fetch(`${modelsUrl}?brandId=${encodeURIComponent(chosen)}`).catch(() => null);
  const models = response?.ok && !response.redirected ? await response.json() : null;

  // An answer for a brand that is no longer chosen is late and of no use.
  if (brand.value === chosen) {
    message.textContent = models ? '' : 'The models could not be loaded. Check the connection and whether you are still logged in.';
    models?.forEach(m => model.add(new Option(m.text, m.id)));
  }
});

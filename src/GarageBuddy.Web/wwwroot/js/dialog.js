// A link with data-dialog="true" opens the form behind it in a window over the list. Without this script it opens as an ordinary page.
const dialog = document.createElement('dialog');
dialog.className = 'form-dialog';
document.body.append(dialog);

// Grows with every click. An answer that comes after the next click is late and is ignored.
let clicks = 0;

// Shows the form of a page. False when there is none, for example because the login has expired.
function show(html, address) {
  const form = new DOMParser().parseFromString(html, 'text/html').querySelector('form[data-dialog-form]');
  const card = form?.closest('.card');
  if (!card) {
    return false;
  }

  // The form saves where it came from, no matter what was clicked since.
  form.action = address;
  dialog.ariaLabel = card.querySelector('.card-title').textContent;
  dialog.replaceChildren(document.adoptNode(card));
  if (!dialog.open) {
    dialog.showModal();
  }
  (dialog.querySelector('.input-validation-error') ?? dialog.querySelector('input:not([type=hidden]), select, textarea'))?.focus();
  return true;
}

document.addEventListener('click', async event => {
  const link = event.target.closest('a[data-dialog=true]');
  if (!link || event.ctrlKey || event.metaKey || event.shiftKey) {
    return;
  }

  event.preventDefault();
  const click = ++clicks;
  const address = link.href;
  const response = await fetch(address).catch(() => null);
  const html = response?.ok ? await response.text() : '';
  if (click === clicks && !show(html, address)) {
    location.href = address;
  }
});

dialog.addEventListener('click', event => {
  if (event.target === dialog || event.target.closest('[data-dialog-close]')) {
    event.preventDefault();
    dialog.close();
  }
});

dialog.addEventListener('submit', async event => {
  event.preventDefault();
  const click = clicks;
  const form = event.target;
  const button = form.querySelector('[type=submit]');
  button.disabled = true;

  // A saved form answers with another address. It is opened here, so that the message about it is seen.
  // With the header an ended login answers with 401 and not with the address of the login page.
  const headers = { 'X-Requested-With': 'XMLHttpRequest' };
  const response = await fetch(form.action, { method: 'POST', body: new FormData(form), headers, redirect: 'manual' }).catch(() => null);
  const html = response?.ok ? await response.text() : '';
  if (click !== clicks) {
    return;
  }

  if (response?.type === 'opaqueredirect') {
    location.reload();
  } else if (!show(html, form.action)) {
    button.disabled = false;
    form.querySelector('.text-danger').textContent = response?.status === 401
      ? 'It was not saved, because you are logged out. Log in again in another tab, then save here.'
      : 'It was not saved. Check the connection and try again.';
  }
});

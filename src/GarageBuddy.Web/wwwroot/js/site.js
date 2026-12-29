// Times in the time zone of the browser. The Swedish format is year-month-day.
const formatTime = value => new Date(value).toLocaleString('sv-SE', { dateStyle: 'short', timeStyle: 'short' });
document.querySelectorAll('time').forEach(element => { element.textContent = formatTime(element.dateTime); });

// The short message after a saved form.
const notification = document.getElementById('notification');
if (notification) {
  Swal.fire({
    toast: true,
    position: 'top-end',
    icon: 'success',
    titleText: notification.dataset.text,
    showConfirmButton: false,
    timer: 3000,
    timerProgressBar: true,
  });
}

// A corrected field loses its message at once and not when it is left.
document.addEventListener('input', event => {
  if (event.target.classList.contains('input-validation-error')) {
    $(event.target).valid?.();
  }
});

// Before the checks of the forms are made, which happens in the same event.
$(() => {
  // The server cuts the spaces around a text, so they must not count here either.
  $.validator?.setDefaults({
    normalizer(value) { return typeof value === 'string' && this.type !== 'password' ? value.trim() : value; },
  });

  // A field that already has the focus is not scrolled to by the browser, and Save would seem to do nothing.
  $('form').on('invalid-form.validate', (_, validator) => validator.errorList[0]?.element.scrollIntoView({ block: 'nearest' }));
});

// Leaving a field can add or remove a message, which moves the button before the click is over. So pressing a button does not leave the field.
document.addEventListener('mousedown', event => {
  if (event.target.closest('[type=submit]')) {
    event.preventDefault();
  }
});

// A second click on a slow connection would save the same thing twice.
document.addEventListener('submit', event => {
  // Later than the checks of the form, which may still stop it.
  setTimeout(() => {
    if (!event.defaultPrevented) {
      event.target.querySelectorAll('[type=submit]').forEach(button => { button.disabled = true; });
    }
  });
});
window.addEventListener('pageshow', () => {
  document.querySelectorAll('[type=submit]').forEach(button => { button.disabled = false; });
});

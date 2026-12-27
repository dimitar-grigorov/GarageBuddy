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

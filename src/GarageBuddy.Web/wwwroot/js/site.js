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

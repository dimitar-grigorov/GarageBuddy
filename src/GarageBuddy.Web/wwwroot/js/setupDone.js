// The setup has ended and the garage is starting on the same address. Wait until it answers.
const timer = setInterval(async () => {
  try {
    const response = await fetch('/health/ready', { cache: 'no-store' });
    if (response.ok) {
      clearInterval(timer);
      location.href = document.getElementById('login').href;
    }
  } catch {
    // Not started yet.
  }
}, 1000);

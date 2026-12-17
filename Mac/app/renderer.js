'use strict';
window.starfm.rows().then(rows => {
  const container = document.getElementById('rows');
  for (const text of rows) {
    const row = document.createElement('div'); row.className = 'row'; row.textContent = text;
    container.append(row);
  }
  requestAnimationFrame(() => window.starfm.ready(document.documentElement.scrollHeight));
});
document.addEventListener('click', () => window.starfm.dismiss());

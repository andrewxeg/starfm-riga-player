'use strict';
async function refresh() {
  const items = await window.starfmHistory.list(), body = document.getElementById('tracks');
  body.replaceChildren();
  for (const item of items) {
    const row = document.createElement('tr');
    const date = new Date(item.observed);
    const values = [Number.isNaN(date.valueOf()) ? '' : date.toLocaleString(undefined, { month: 'short', day: 'numeric', hour: '2-digit', minute: '2-digit' }), item.englishSong || item.song, item.englishArtist || item.artist];
    values.forEach((value, i) => {
      const cell = document.createElement('td'); cell.textContent = value;
      cell.title = i === 1 ? item.song : i === 2 ? item.artist : '';
      row.append(cell);
    });
    row.addEventListener('contextmenu', event => { event.preventDefault(); window.starfmHistory.menu(item.id); });
    body.append(row);
  }
  if (!items.length) document.getElementById('status').textContent = 'No tracks recorded yet. New tracks will appear here as the station updates.';
}
window.starfmHistory.onChange(refresh);
window.starfmHistory.onStatus(status => { document.getElementById('status').textContent = status; });
refresh();

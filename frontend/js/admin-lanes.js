requireAdmin();
renderNav();

async function load() {
  const result = await api('/admin/lanes');
  if (!result.ok) {
    showMessage('laneMsg', errorText(result), true);
    return;
  }

  let html = '';
  for (const lane of result.data) {
    const cls = lane.isBlocked ? 'lane blocked' : 'lane';
    const status = lane.isBlocked ? 'Заблокирована' : 'Свободна для брони';
    const label = lane.isBlocked ? 'Разблокировать' : 'Заблокировать';
    const style = lane.isBlocked ? 'btn s' : 'btn s o';

    html += `<div class='${cls}'>
      <b>Дорожка ${lane.number}</b>
      <div class='note'>${status}</div>
      <button class='${style}' onclick='toggleLane(${lane.id}, ${!lane.isBlocked})'>${label}</button>
    </div>`;
  }
  document.getElementById('lanes').innerHTML = html;
}

async function toggleLane(id, block) {
  const result = await api('/admin/lanes/' + id + '/block', 'PUT', { isBlocked: block });
  if (!result.ok) {
    let text = errorText(result);
    // сервер присылает номера броней, которые мешают блокировке
    if (result.data && result.data.bookingIds) {
      text += ' (брони №' + result.data.bookingIds.join(', ') + ')';
    }
    showMessage('laneMsg', text, true);
    return;
  }

  showMessage('laneMsg', 'Сохранено', false);
  load();
}

load();
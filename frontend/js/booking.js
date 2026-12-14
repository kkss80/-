requireLogin();
renderNav();

const dateInput = document.getElementById('date');
const durationInput = document.getElementById('duration');
const playersInput = document.getElementById('players');

// режим изменения: booking.html?edit=5
const editId = new URLSearchParams(location.search).get('edit');
let selectedStart = null;

dateInput.min = todayStr();
dateInput.value = todayStr();

// при изменении параметров старые результаты скрываем
dateInput.onchange = clearResults;
durationInput.onchange = clearResults;
playersInput.oninput = clearResults;

if (editId) {
  loadForEdit();
}

function clearResults() {
  document.getElementById('slotsCard').style.display = 'none';
  document.getElementById('summaryCard').style.display = 'none';
  document.getElementById('bookMsg').textContent = '';
  selectedStart = null;
}

// подставляем данные изменяемой брони в форму
async function loadForEdit() {
  const result = await api('/bookings/' + editId);
  if (!result.ok) {
    showMessage('bookMsg', errorText(result), true);
    return;
  }

  const b = result.data;
  if (b.status !== 'Pending') {
    showMessage('bookMsg', 'Изменить можно только бронь, ожидающую оплаты', true);
    return;
  }

  document.getElementById('pageTitle').textContent = 'Изменение брони №' + b.id;
  dateInput.value = b.date;
  durationInput.value = b.durationHours;
  playersInput.value = b.playersCount;
  showSlots();
}

async function showSlots() {
  clearResults();

  if (!dateInput.value) {
    showMessage('bookMsg', 'Выберите дату', true);
    return;
  }
  if (!playersInput.value) {
    showMessage('bookMsg', 'Укажите количество игроков', true);
    return;
  }

  const result = await api(
    '/slots?date=' + dateInput.value +
    '&durationHours=' + durationInput.value +
    '&players=' + playersInput.value
  );
  if (!result.ok) {
    showMessage('bookMsg', errorText(result), true);
    return;
  }

  renderSlots(result.data);
}

function renderSlots(data) {
  document.getElementById('slotsCard').style.display = 'block';
  document.getElementById('slotsInfo').textContent =
    'Нужно дорожек: ' + data.lanesNeeded + '. Выберите время начала игры.';

  const box = document.getElementById('slots');
  box.innerHTML = '';

  for (const slot of data.slots) {
    const button = document.createElement('button');
    button.className = 'slot';
    const note = slot.isPast ? 'время прошло' : 'свободно дорожек: ' + slot.freeLanes;
    button.innerHTML = slot.time + '<small>' + note + '</small>';
    button.disabled = !slot.available;
    button.onclick = function () {
      selectSlot(slot.startHour, button);
    };
    box.appendChild(button);
  }
}

async function selectSlot(startHour, button) {
  for (const item of document.querySelectorAll('.slot')) {
    item.classList.remove('selected');
  }
  button.classList.add('selected');
  selectedStart = startHour;

  const result = await api(
    '/price?date=' + dateInput.value +
    '&startHour=' + startHour +
    '&durationHours=' + durationInput.value +
    '&players=' + playersInput.value
  );
  if (!result.ok) {
    showMessage('bookMsg', errorText(result), true);
    return;
  }

  document.getElementById('bookMsg').textContent = '';
  renderSummary(result.data);
}

function renderSummary(data) {
  document.getElementById('summaryCard').style.display = 'block';

  let rows = '';
  for (const hour of data.hours) {
    rows += '<tr><td>' + hour.time + '</td><td>' + formatMoney(hour.pricePerHour) + '</td></tr>';
  }

  const label = editId ? 'Сохранить изменения' : 'Забронировать';

  document.getElementById('summary').innerHTML = `
    <table>
      <tr><th>Начало часа</th><th>Цена за час (одна дорожка)</th></tr>
      ${rows}
    </table>
    <p>Стоимость одной дорожки: <b>${formatMoney(data.pricePerLane)}</b></p>
    <p>Дорожек: <b>${data.lanesCount}</b></p>
    <p style='font-size: 20px'>Итого: <b>${formatMoney(data.total)}</b></p>`;

  document.getElementById('bookArea').innerHTML = `
    <button class='btn' id='saveBtn' onclick='saveBooking()'>${label}</button>
    <div id='saveMsg' class='message'></div>`;
}

async function saveBooking() {
  const button = document.getElementById('saveBtn');
  button.disabled = true;

  const body = {
    date: dateInput.value,
    startHour: selectedStart,
    durationHours: Number(durationInput.value),
    playersCount: Number(playersInput.value)
  };

  let result;
  if (editId) {
    result = await api('/bookings/' + editId, 'PUT', body);
  } else {
    result = await api('/bookings', 'POST', body);
  }

  if (!result.ok) {
    button.disabled = false;
    showMessage('saveMsg', errorText(result), true);
    return;
  }

  // после создания или изменения переходим к оплате
  location.href = 'payment.html?id=' + result.data.id;
}
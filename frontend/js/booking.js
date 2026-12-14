requireLogin();
renderNav();

const dateInput = document.getElementById('date');
const durationInput = document.getElementById('duration');
const playersInput = document.getElementById('players');
const editId = new URLSearchParams(location.search).get('edit');
let selectedStart = null;

dateInput.min = todayStr();
dateInput.value = todayStr();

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
  document.getElementById('summary').innerHTML =
    '<table>' +
    '<tr><th>Начало часа</th><th>Цена за час (одна дорожка)</th></tr>' +
    rows +
    '</table>' +
    '<p>Стоимость одной дорожки: <b>' + formatMoney(data.pricePerLane) + '</b></p>' +
    '<p>Дорожек: <b>' + data.lanesCount + '</b></p>' +
    '<p style="font-size:20px">Итого: <b>' + formatMoney(data.total) + '</b></p>';

  const area = document.getElementById('bookArea');
  if (editId) {
    area.innerHTML = '<button class="btn" onclick="saveEdit()">Сохранить изменения</button>';
  } else {
    area.innerHTML = '<button class="btn" onclick="createBooking()">Забронировать</button>';
  }
}

async function createBooking() {
  if (selectedStart === null) return;
  const result = await api('/bookings', 'POST', {
    date: dateInput.value,
    startHour: selectedStart,
    durationHours: Number(durationInput.value),
    playersCount: Number(playersInput.value)
  });
  if (!result.ok) {
    showMessage('bookMsg', errorText(result), true);
    return;
  }
  const id = result.data.id;
  location.href = 'payment.html?id=' + id;
}

async function saveEdit() {
  if (selectedStart === null) return;
  const result = await api('/bookings/' + editId, 'PUT', {
    date: dateInput.value,
    startHour: selectedStart,
    durationHours: Number(durationInput.value),
    playersCount: Number(playersInput.value)
  });
  if (!result.ok) {
    showMessage('bookMsg', errorText(result), true);
    return;
  }
  location.href = 'my-bookings.html';
}
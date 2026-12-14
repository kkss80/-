requireAdmin();
renderNav();

let bookings = [];
let editId = null;

function field(id) {
  return document.getElementById(id);
}

// список часов начала: с 10:00 до 02:00 следующих суток (24 = 00:00, 25 = 01:00)
function fillHours() {
  let html = '';
  for (let h = 10; h <= 26; h++) {
    html += '<option value=' + h + '>' + String(h % 24).padStart(2, '0') + ':00</option>';
  }
  field('fStart').innerHTML = html;
  field('fStart').value = 18;
}

fillHours();
field('fDate').min = todayStr();
field('fDate').value = todayStr();

async function load() {
  const date = field('filterDate').value;
  const result = await api('/admin/bookings' + (date ? '?date=' + date : ''));
  if (!result.ok) {
    showMessage('listMsg', errorText(result), true);
    return;
  }
  bookings = result.data;
  render();
}

function showAll() {
  field('filterDate').value = '';
  load();
}

function render() {
  const body = field('rows');
  if (bookings.length === 0) {
    body.innerHTML = '<tr><td colspan=7>Броней нет</td></tr>';
    return;
  }

  let html = '';
  for (const b of bookings) {
    let actions = '';
    if (b.status === 'Pending' || b.status === 'Paid') {
      actions = `<button class='btn s o' onclick='startEdit(${b.id})'>Изменить</button>
        <button class='btn s o' onclick='cancelBooking(${b.id})'>Отменить</button>`;
    }

    html += `<tr>
      <td>${b.id}</td>
      <td>${esc(b.userName)} (${esc(b.userLogin)})</td>
      <td>${dateRu(b.date)}, ${b.time}</td>
      <td>${b.playersCount} / ${b.lanesCount}</td>
      <td>${formatMoney(b.totalPrice)}</td>
      <td><span class='pill'>${STATUS_TEXT[b.status]}</span></td>
      <td>${actions}</td>
    </tr>`;
  }
  body.innerHTML = html;
}

// переносим данные брони в форму
function startEdit(id) {
  const b = bookings.find(function (item) { return item.id === id; });
  editId = id;

  field('formTitle').textContent = 'Изменение брони №' + id;
  field('fLogin').value = b.userLogin;
  field('fLogin').disabled = true;
  field('paidBox').style.display = 'none';
  field('fDate').value = b.date;
  field('fStart').value = b.startHour;
  field('fDuration').value = b.durationHours;
  field('fPlayers').value = b.playersCount;
  field('saveBtn').textContent = 'Сохранить изменения';
  field('resetBtn').style.display = 'inline-block';
  window.scrollTo(0, 0);
}

function resetForm() {
  editId = null;
  field('formTitle').textContent = 'Новая бронь для клиента';
  field('fLogin').value = '';
  field('fLogin').disabled = false;
  field('paidBox').style.display = 'block';
  field('fDate').value = todayStr();
  field('fStart').value = 18;
  field('fDuration').value = 2;
  field('fPlayers').value = 4;
  field('saveBtn').textContent = 'Создать бронь';
  field('resetBtn').style.display = 'none';
}

async function saveBooking() {
  const body = {
    date: field('fDate').value,
    startHour: Number(field('fStart').value),
    durationHours: Number(field('fDuration').value),
    playersCount: Number(field('fPlayers').value)
  };

  let result;
  if (editId) {
    result = await api('/admin/bookings/' + editId, 'PUT', body);
  } else {
    body.userLogin = field('fLogin').value.trim();
    body.paid = field('fPaid').checked;
    if (!body.userLogin) {
      showMessage('formMsg', 'Укажите логин клиента', true);
      return;
    }
    result = await api('/admin/bookings', 'POST', body);
  }

  if (!result.ok) {
    showMessage('formMsg', errorText(result), true);
    return;
  }

  const text = editId ? 'Бронь изменена' : 'Бронь создана, сумма ' + formatMoney(result.data.totalPrice);
  resetForm();
  showMessage('formMsg', text, false);
  load();
}

async function cancelBooking(id) {
  if (!confirm('Отменить бронь №' + id + '?')) {
    return;
  }

  const result = await api('/admin/bookings/' + id + '/cancel', 'POST');
  if (!result.ok) {
    showMessage('listMsg', errorText(result), true);
    return;
  }

  const refund = result.data.refundAmount;
  const text = refund > 0 ? 'Бронь отменена. Возврат: ' + formatMoney(refund) : 'Бронь отменена';
  showMessage('listMsg', text, false);
  load();
}

load();
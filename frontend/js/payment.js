requireLogin();
renderNav();

const bookingId = new URLSearchParams(location.search).get('id');
let timer = null;

async function init() {
  if (!bookingId) {
    showMessage('payMsg', 'Бронь не выбрана', true);
    document.getElementById('payForm').style.display = 'none';
    return;
  }

  const result = await api('/bookings/' + bookingId);
  if (!result.ok) {
    showMessage('payMsg', errorText(result), true);
    document.getElementById('payForm').style.display = 'none';
    return;
  }

  const b = result.data;
  document.getElementById('bookingTitle').textContent = 'Ваша бронь №' + b.id;
  document.getElementById('info').innerHTML = `
    <table>
      <tr><td>Дата</td><td>${dateRu(b.date)}</td></tr>
      <tr><td>Время</td><td>${b.time}</td></tr>
      <tr><td>Игроков</td><td>${b.playersCount}</td></tr>
      <tr><td>Дорожки</td><td>${b.lanes.join(', ')}</td></tr>
      <tr><td>К оплате</td><td><b>${formatMoney(b.totalPrice)}</b></td></tr>
    </table>`;

  // оплатить можно только бронь, ожидающую оплаты
  if (b.status !== 'Pending') {
    document.getElementById('payForm').style.display = 'none';
    showMessage('payMsg', 'Статус брони: ' + STATUS_TEXT[b.status] + '. Оплата недоступна', true);
    return;
  }

  document.getElementById('payBtn').textContent = 'Оплатить ' + formatMoney(b.totalPrice);
  startTimer(new Date(b.payBefore + 'Z'));
}

function startTimer(deadline) {
  const label = document.getElementById('timer');

  function tick() {
    const left = Math.floor((deadline - new Date()) / 1000);
    if (left <= 0) {
      clearInterval(timer);
      label.textContent = 'Время на оплату истекло, создайте бронь заново';
      document.getElementById('payBtn').disabled = true;
      return;
    }
    label.textContent = 'Осталось на оплату: ' + Math.floor(left / 60) + ' мин ' + (left % 60) + ' с';
  }

  tick();
  timer = setInterval(tick, 1000);
}

async function pay() {
  const button = document.getElementById('payBtn');
  button.disabled = true;

  const body = {
    bookingId: Number(bookingId),
    cardNumber: document.getElementById('card').value,
    expiry: document.getElementById('expiry').value,
    cvv: document.getElementById('cvv').value
  };

  const result = await api('/payments', 'POST', body);
  button.disabled = false;

  if (!result.ok) {
    showMessage('payMsg', errorText(result), true);
    return;
  }

  clearInterval(timer);
  document.getElementById('payMsg').textContent = '';
  document.getElementById('payForm').style.display = 'none';
  document.getElementById('timer').textContent = '';
  document.getElementById('result').style.display = 'block';
  document.getElementById('resultText').textContent =
    'Бронь оплачена. Статус платежа: Оплачено, ' + formatMoney(result.data.amount);
}

init();
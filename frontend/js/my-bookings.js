requireLogin();
renderNav();

async function load() {
  const result = await api('/bookings/my');
  if (!result.ok) {
    showMessage('listMsg', errorText(result), true);
    return;
  }

  const list = result.data;

  // для отменённых броней узнаём, сколько денег вернули
  const refunds = {};
  const cancelled = list.filter(function (b) { return b.status === 'Cancelled'; });
  await Promise.all(cancelled.map(async function (b) {
    const payment = await api('/payments/booking/' + b.id);
    if (payment.ok && payment.data.paymentStatus === 'Refunded') {
      refunds[b.id] = payment.data.refundAmount;
    }
  }));

  render(list, refunds);
}

function render(list, refunds) {
  const body = document.getElementById('rows');

  if (list.length === 0) {
    body.innerHTML = '<tr><td colspan="6">У вас пока нет броней</td></tr>';
    return;
  }

  let html = '';
  for (const b of list) {
    let status = STATUS_TEXT[b.status];
    if (refunds[b.id] !== undefined) {
      status += ' (возврат ' + formatMoney(refunds[b.id]) + ')';
    }

    let actions = '';
    if (b.status === 'Pending') {
      actions += `<a class='btn s' href='payment.html?id=${b.id}'>Оплатить</a>`;
      actions += `<a class='btn s o' href='booking.html?edit=${b.id}'>Изменить</a>`;
    }
    if (b.status === 'Pending' || b.status === 'Paid') {
      actions += `<button class='btn s o' onclick='cancelBooking(${b.id})'>Отменить</button>`;
    }

    html += `<tr>
      <td>${b.id}</td>
      <td>${dateRu(b.date)}, ${b.time}</td>
      <td>${b.playersCount} / ${b.lanesCount}</td>
      <td>${formatMoney(b.totalPrice)}</td>
      <td><span class='pill'>${status}</span></td>
      <td>${actions}</td>
    </tr>`;
  }
  body.innerHTML = html;
}

async function cancelBooking(id) {
  if (!confirm('Отменить бронь №' + id + '?')) {
    return;
  }

  const result = await api('/bookings/' + id + '/cancel', 'POST');
  if (!result.ok) {
    showMessage('listMsg', errorText(result), true);
    return;
  }

  const refund = result.data.refundAmount;
  if (refund > 0) {
    showMessage('listMsg', 'Бронь отменена. Возврат: ' + formatMoney(refund), false);
  } else {
    showMessage('listMsg', 'Бронь отменена', false);
  }
  load();
}

load();
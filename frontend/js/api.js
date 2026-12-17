// ---------- данные пользователя в браузере ----------
function saveAuth(data) {
  localStorage.setItem('token', data.token);
  localStorage.setItem('name', data.name);
  localStorage.setItem('role', data.role);
}

function getToken() {
  return localStorage.getItem('token');
}

function isAdmin() {
  return localStorage.getItem('role') === 'Admin';
}

function logout() {
  localStorage.clear();
  location.href = 'index.html';
}

// если пользователь не вошёл, отправляем на страницу входа
function requireLogin() {
  if (!getToken()) {
    location.href = 'index.html';
  }
}

// страница только для администратора
function requireAdmin() {
  requireLogin();
  if (!isAdmin()) {
    location.href = 'booking.html';
  }
}

// ---------- запросы к серверу ----------
async function api(path, method, body) {
  const headers = { 'Content-Type': 'application/json' };
  const token = getToken();
  if (token) {
    headers['Authorization'] = 'Bearer ' + token;
  }

  let response;
  try {
    response = await fetch(API_URL + path, {
      method: method || 'GET',
      headers: headers,
      body: body ? JSON.stringify(body) : undefined
    });
  } catch (e) {
    return { ok: false, status: 0, data: { error: 'Сервер недоступен. Проверьте, что backend запущен' } };
  }

  let data = null;
  try {
    data = await response.json();
  } catch (e) {
    data = null;
  }

  // токен устарел: выходим (кроме попытки входа)
  if (response.status === 401 && token && !path.startsWith('/auth/login')) {
    logout();
  }

  return { ok: response.ok, status: response.status, data: data };
}

function errorText(result) {
  if (result.data && result.data.error) {
    return result.data.error;
  }
  return 'Произошла ошибка (код ' + result.status + ')';
}

// ---------- помощники ----------
// защита от вставки HTML: все тексты, которые ввёл пользователь, выводим через esc()
function esc(text) {
  return String(text)
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/'/g, '&#39;');
}

function showMessage(id, text, isError) {
  const el = document.getElementById(id);
  el.textContent = text;
  el.className = 'message ' + (isError ? 'error' : 'success');
}

function todayStr() {
  const d = new Date();
  const month = String(d.getMonth() + 1).padStart(2, '0');
  const day = String(d.getDate()).padStart(2, '0');
  return d.getFullYear() + '-' + month + '-' + day;
}

function formatMoney(value) {
  return value.toLocaleString('ru-RU') + ' ₽';
}

// '2026-12-19' -> '19.12.2026'
function dateRu(str) {
  const p = str.split('-');
  return p[2] + '.' + p[1] + '.' + p[0];
}

const STATUS_TEXT = {
  Pending: 'Ожидает оплаты',
  Paid: 'Оплачена',
  Cancelled: 'Отменена',
  Expired: 'Просрочена'
};

// ---------- верхнее меню ----------
function renderNav() {
  const nav = document.getElementById('nav');
  let html = '<strong>Боулинг-клуб</strong>';

  if (getToken()) {
    html += '<a href="booking.html">Забронировать</a>';
    html += '<a href="my-bookings.html">Мои брони</a>';
    if (isAdmin()) {
      html += '<a href="admin-lanes.html">Дорожки</a>';
      html += '<a href="admin-bookings.html">Все брони</a>';
    }
    html += '<span class="spacer"></span>';
    html += '<a href="profile.html">' + esc(localStorage.getItem('name')) + '</a>';
    html += '<a href="#" id="logoutLink">Выйти</a>';
  }

  nav.innerHTML = html;

  const link = document.getElementById('logoutLink');
  if (link) {
    link.onclick = function (event) {
      event.preventDefault();
      logout();
    };
  }
}
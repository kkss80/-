requireLogin();
renderNav();

async function loadProfile() {
  const result = await api('/auth/me');
  if (!result.ok) {
    showMessage('nameMsg', errorText(result), true);
    return;
  }

  document.getElementById('pLogin').value = result.data.login;
  document.getElementById('pName').value = result.data.name;
  document.getElementById('pRole').value = result.data.role === 'Admin' ? 'Администратор' : 'Клиент';
}

async function saveName() {
  const name = document.getElementById('pName').value.trim();
  if (!name) {
    showMessage('nameMsg', 'Введите имя', true);
    return;
  }

  const result = await api('/auth/me', 'PUT', { name: name });
  if (!result.ok) {
    showMessage('nameMsg', errorText(result), true);
    return;
  }

  // обновляем имя в верхнем меню
  localStorage.setItem('name', result.data.name);
  renderNav();
  showMessage('nameMsg', 'Имя сохранено', false);
}

async function savePassword() {
  const oldPass = document.getElementById('oldPass').value;
  const newPass = document.getElementById('newPass').value;
  const newPass2 = document.getElementById('newPass2').value;

  if (!oldPass || !newPass) {
    showMessage('passMsg', 'Заполните текущий и новый пароль', true);
    return;
  }
  if (newPass.length < 6) {
    showMessage('passMsg', 'Новый пароль должен быть не короче 6 символов', true);
    return;
  }
  if (newPass !== newPass2) {
    showMessage('passMsg', 'Пароли не совпадают', true);
    return;
  }

  const result = await api('/auth/me', 'PUT', { currentPassword: oldPass, newPassword: newPass });
  if (!result.ok) {
    showMessage('passMsg', errorText(result), true);
    return;
  }

  document.getElementById('oldPass').value = '';
  document.getElementById('newPass').value = '';
  document.getElementById('newPass2').value = '';
  showMessage('passMsg', 'Пароль изменён', false);
}

loadProfile();
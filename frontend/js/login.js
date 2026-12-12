renderNav();
// если уже вошли, сразу переходим к бронированию
if (getToken()) {
  location.href = "booking.html";
}
async function doLogin() {
  const login = document.getElementById("loginLogin").value;
  const password = document.getElementById("loginPassword").value;
  if (!login || !password) {
    showMessage("loginMsg", "Введите логин и пароль", true);
    return;
  }
  const result = await api("/auth/login", "POST", { login: login, password: password });
  if (!result.ok) {
    showMessage("loginMsg", errorText(result), true);
    return;
  }
  saveAuth(result.data);
  location.href = "booking.html";
}
async function doRegister() {
  const name = document.getElementById("regName").value;
  const login = document.getElementById("regLogin").value;
  const password = document.getElementById("regPassword").value;
  const password2 = document.getElementById("regPassword2").value;
  if (!name || !login || !password) {
    showMessage("regMsg", "Заполните все поля", true);
    return;
  }
  if (password !== password2) {
    showMessage("regMsg", "Пароли не совпадают", true);
    return;
  }
  const result = await api("/auth/register", "POST", { login: login, password: password, name: name });
  if (!result.ok) {
    showMessage("regMsg", errorText(result), true);
    return;
  }
  saveAuth(result.data);
  location.href = "booking.html";
}
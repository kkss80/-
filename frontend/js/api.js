// ---------- токен и данные пользователя ----------
function saveAuth(data) {
  localStorage.setItem("token", data.token);
  localStorage.setItem("name", data.name);
  localStorage.setItem("role", data.role);
}
function getToken() {
  return localStorage.getItem("token");
}
function logout() {
  localStorage.clear();
  location.href = "index.html";
}
// если пользователь не вошёл, отправляем на страницу входа
function requireLogin() {
  if (!getToken()) {
    location.href = "index.html";
  }
}
// ---------- запросы к серверу ----------
async function api(path, method, body) {
  method = method || "GET";
  const headers = { "Content-Type": "application/json" };
  const token = getToken();
  if (token) {
    headers["Authorization"] = "Bearer " + token;
  }
  let response;
  try {
    response = await fetch(API_URL + path, {
      method: method,
      headers: headers,
      body: body ? JSON.stringify(body) : undefined
    });
  } catch (e) {
    return { ok: false, status: 0, data: { error: "Сервер недоступен. Проверьте, что backend запущен" } };
  }
  let data = null;
  try {
    data = await response.json();
  } catch (e) {
    data = null;
  }
  // токен устарел или недействителен: выходим
  if (response.status === 401 && token && !path.startsWith("/auth/")) {
    logout();
  }
  return { ok: response.ok, status: response.status, data: data };
}
function errorText(result) {
  if (result.data && result.data.error) {
    return result.data.error;
  }
  if (result.data && result.data.title) {
    return result.data.title;
  }
  return "Произошла ошибка (код " + result.status + ")";
}
// ---------- мелкие помощники ----------
function showMessage(id, text, isError) {
  const el = document.getElementById(id);
  el.textContent = text;
  el.className = "message " + (isError ? "error" : "success");
}
function todayStr() {
  const d = new Date();
  const month = String(d.getMonth() + 1).padStart(2, "0");
  const day = String(d.getDate()).padStart(2, "0");
  return d.getFullYear() + "-" + month + "-" + day;
}
function formatMoney(value) {
  return value.toLocaleString("ru-RU") + " ₽";
}
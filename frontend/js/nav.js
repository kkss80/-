function addLink(parent, text, href) {
  const a = document.createElement("a");
  a.textContent = text;
  a.href = href;
  parent.appendChild(a);
}
function renderNav() {
  const nav = document.getElementById("nav");
  if (!nav) return;
  nav.innerHTML = "";
  const title = document.createElement("strong");
  title.textContent = "🎳 Боулинг-клуб";
  nav.appendChild(title);
  if (getToken()) {
    addLink(nav, "Забронировать", "booking.html");
    const spacer = document.createElement("span");
    spacer.className = "spacer";
    nav.appendChild(spacer);
    const who = document.createElement("span");
    who.textContent = localStorage.getItem("name");
    nav.appendChild(who);
    const exit = document.createElement("a");
    exit.textContent = "Выйти";
    exit.href = "#";
    exit.onclick = function (event) {
      event.preventDefault();
      logout();
    };
    nav.appendChild(exit);
  }
}
requireLogin();
renderNav();

const dateInput = document.getElementById("date");
const durationInput = document.getElementById("duration");
const playersInput = document.getElementById("players");

dateInput.min = todayStr();
dateInput.value = todayStr();

// при изменении параметров старые результаты скрываем
dateInput.onchange = clearResults;
durationInput.onchange = clearResults;
playersInput.oninput = clearResults;

function clearResults() {
  document.getElementById("slotsCard").style.display = "none";
  document.getElementById("summaryCard").style.display = "none";
  document.getElementById("bookMsg").textContent = "";
}

async function showSlots() {
  clearResults();
  const date = dateInput.value;
  const duration = durationInput.value;
  const players = playersInput.value;

  if (!date) {
    showMessage("bookMsg", "Выберите дату", true);
    return;
  }
  if (!players) {
    showMessage("bookMsg", "Укажите количество игроков", true);
    return;
  }

  const result = await api("/slots?date=" + date + "&durationHours=" + duration + "&players=" + players);

  if (!result.ok) {
    showMessage("bookMsg", errorText(result), true);
    return;
  }

  renderSlots(result.data);
}

function renderSlots(data) {
  document.getElementById("slotsCard").style.display = "block";
  document.getElementById("slotsInfo").textContent =
    "Нужно дорожек: " + data.lanesNeeded + ". Выберите время начала игры.";

  const box = document.getElementById("slots");
  box.innerHTML = "";

  for (const slot of data.slots) {
    const div = document.createElement("div");
    div.className = "slot";
    
    const time = document.createElement("span");
    time.textContent = slot.time;
    div.appendChild(time);

    const small = document.createElement("small");
    if (slot.isPast) {
      small.textContent = "время прошло";
    } else {
      small.textContent = "свободно дорожек: " + slot.freeLanes;
    }
    div.appendChild(small);

    if (slot.available) {
      div.onclick = function () {
        selectSlot(slot.startHour, div);
      };
    } else {
      div.className = "slot disabled";
    }
    box.appendChild(div);
  }
}

let selectedStart = null;

async function selectSlot(startHour, element) {
  // подсветка выбранного слота
  for (const item of document.querySelectorAll(".slot")) {
    item.classList.remove("selected");
  }
  element.classList.add("selected");
  selectedStart = startHour;

  const result = await api(
    "/price?date=" + dateInput.value +
    "&startHour=" + startHour +
    "&durationHours=" + durationInput.value +
    "&players=" + playersInput.value
  );

  if (!result.ok) {
    showMessage("bookMsg", errorText(result), true);
    return;
  }
  document.getElementById("bookMsg").textContent = "";
  renderSummary(result.data);
}

function renderSummary(data) {
  document.getElementById("summaryCard").style.display = "block";
  let rows = "";
  for (const hour of data.hours) {
    rows += "<tr><td>" + hour.time + "</td><td>" + formatMoney(hour.pricePerHour) + "</td></tr>";
  }
  document.getElementById("summary").innerHTML =
    "<table>" +
    "<tr><th>Начало часа</th><th>Цена за час (одна дорожка)</th></tr>" +
    rows +
    "</table>" +
    "<p>Стоимость одной дорожки: <b>" + formatMoney(data.pricePerLane) + "</b></p>" +
    "<p>Дорожек: <b>" + data.lanesCount + "</b></p>" +
    "<p style='font-size:20px'>Итого: <b>" + formatMoney(data.total) + "</b></p>";
}
/* Скрипт для страницы ReadOnly.cshtml (режим "Только чтение").
   Отвечает только за переключение вкладок и загрузку списка серверов без возможности правки. */

// Ссылка на тело таблицы <tbody>, куда будут добавляться строки из базы данных
const tbody = document.getElementById('servers-tbody');

// Список полей JSON-объекта в том же порядке, в каком идут колонки в шапке таблицы <thead>
const fields = ['invNum', 'serverName', 'ip', 'os', 'specs', 'location', 'comment'];

// Переключает вкладки в левом меню (Серверы, ПК, Ноутбуки, Nettop)
function switchWindow(windowId, title, btnElement) {
    // Скрываем все окна и снимаем синюю подсветку со всех кнопок меню
    document.querySelectorAll('.window').forEach(win => win.classList.remove('active'));
    document.querySelectorAll('.nav-item').forEach(nav => nav.classList.remove('active'));

    // Показываем выбранное окно, меняем заголовок в шапке и подсвечиваем нажатую кнопку
    document.getElementById(windowId).classList.add('active');
    document.getElementById('page-title').innerText = title;
    btnElement.classList.add('active');
}

// Асинхронно запрашивает данные с сервера (/api/servers) и отрисовывает таблицу
async function loadServers() {
    const res = await fetch('/api/servers'); // Отправляем GET-запрос в ServersController
    if (!res.ok) return;                      // Если сервер вернул ошибку — прерываем выполнение
    const data = await res.json();            // Преобразуем ответ сервера из JSON в массив объектов

    tbody.innerHTML = ''; // Очищаем таблицу перед заполнением

    // Проходим по каждому серверу из полученного списка и собираем строку <tr>
    data.forEach(item => {
        const tr = document.createElement('tr');
        fields.forEach(field => {
            const td = document.createElement('td');
            td.textContent = item[field] || ''; // Если значение в БД пустое (null), ставим пустую строку
            tr.appendChild(td);
        });
        tbody.appendChild(tr);
    });
}

// Запускаем загрузку данных сразу при открытии страницы
loadServers();
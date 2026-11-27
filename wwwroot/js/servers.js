/* Скрипт для основной таблицы серверов (Index.cshtml).
   Отвечает за загрузку данных, инлайн-редактирование ячеек, выделение строк протяжкой/Ctrl, удаление и добавление. */

// Ссылки на основные элементы интерфейса: тело таблицы и плашку статуса сохранения
const tbody = document.getElementById('servers-tbody');
const statusBadge = document.getElementById('save-status');

// Порядок полей объекта, строго соответствующий колонкам в шапке таблицы <thead>
const fields = ['invNum', 'serverName', 'ip', 'os', 'specs', 'location', 'comment'];

// Показывает зеленое уведомление "Сохранено в БД" на 1.5 секунды и плавно скрывает его
function showSaved() {
    statusBadge.classList.add('show');
    setTimeout(() => statusBadge.classList.remove('show'), 1500);
}

// Переключает вкладки в левом меню (Серверы, ПК, Ноутбуки, Nettop, Пользователи)
function switchWindow(windowId, title, btnElement) {
    // Скрываем все окна и снимаем активную подсветку со всех кнопок меню
    document.querySelectorAll('.window').forEach(win => win.classList.remove('active'));
    document.querySelectorAll('.nav-item').forEach(nav => nav.classList.remove('active'));

    // Показываем выбранное окно, обновляем заголовок в шапке и подсвечиваем нажатую кнопку
    document.getElementById(windowId).classList.add('active');
    document.getElementById('page-title').innerText = title;
    btnElement.classList.add('active');
}

/* 1. Загрузка данных из PostgreSQL */
async function loadServers() {
    const res = await fetch('/api/servers'); // Запрашиваем список серверов у ServersController
    if (!res.ok) return;
    const data = await res.json();            // Преобразуем ответ из JSON в массив объектов
    tbody.innerHTML = '';                     // Очищаем таблицу перед заполнением
    data.forEach(item => appendRow(item));    // Отрисовываем каждую запись отдельной строкой
}

// Создает HTML-строку <tr> для одного сервера и добавляет её в таблицу
function appendRow(item) {
    const tr = document.createElement('tr');
    tr.dataset.invNum = item.invNum; // Сохраняем инвентарный номер в data-атрибут строки (как ключ для БД)

    fields.forEach(field => {
        const td = document.createElement('td');
        td.setAttribute('contenteditable', 'true'); // Делаем ячейку редактируемой прямо при клике
        td.dataset.field = field;                   // Запоминаем системное имя колонки (для отправки на сервер)
        td.textContent = item[field] || '';         // Подставляем значение из БД (или пустоту, если null)
        tr.appendChild(td);
    });
    tbody.appendChild(tr);
}

/* 2. Инлайн-редактирование (Enter или клик мимо) */
let oldCellValue = ''; // Переменная для хранения текста ячейки до начала редактирования

// При клике в ячейку запоминаем её исходное значение
tbody.addEventListener('focusin', (e) => {
    if (e.target.tagName === 'TD') {
        oldCellValue = e.target.textContent.trim();
    }
});

// При нажатии Enter отменяем перенос строки и снимаем фокус с ячейки (это запустит событие focusout)
tbody.addEventListener('keydown', (e) => {
    if (e.target.tagName === 'TD' && e.key === 'Enter') {
        e.preventDefault();
        e.target.blur();
    }
});

// Когда пользователь закончил редактировать ячейку (нажал Enter или кликнул мимо)
tbody.addEventListener('focusout', async (e) => {
    if (e.target.tagName !== 'TD') return;
    const td = e.target;
    const newValue = td.textContent.trim();
    if (newValue === oldCellValue) return; // Если текст не изменился — лишний запрос в БД не отправляем

    const tr = td.closest('tr');
    const oldInvNum = tr.dataset.invNum; // Старый инв. номер для поиска строки в БД
    const field = td.dataset.field;      // Имя измененного поля

    // Отправляем обновленное значение ячейки на бэкенд (/api/servers/update-cell)
    const res = await fetch('/api/servers/update-cell', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ oldInvNum, field, value: newValue })
    });

    if (res.ok) {
        // Если меняли сам первичный ключ (invNum), обновляем его в атрибуте строки
        if (field === 'invNum') tr.dataset.invNum = newValue;
        showSaved();
    } else {
        // При ошибке (например, дубликат Инв. №) предупреждаем и возвращаем старый текст
        alert('Ошибка сохранения! Возможно, такой Инв. № уже существует или поле пустое.');
        td.textContent = oldCellValue;
    }
});

/* 3. Выделение строк протяжкой мыши (как в Excel) + Ctrl */
let isDragging = false; // Флаг: зажата ли левая кнопка мыши для протяжки
let startRow = null;    // Строка, с которой начали выделение

// Нажатие левой кнопки мыши по строке таблицы
tbody.addEventListener('mousedown', (e) => {
    const row = e.target.closest('tr');
    if (!row || e.button !== 0) return;

    isDragging = true;
    startRow = row;

    if (e.ctrlKey || e.metaKey) {
        // С зажатым Ctrl — добавляем или снимаем выделение с конкретной строки
        row.classList.toggle('selected');
    } else {
        // Обычный клик — снимаем выделение со всех остальных строк и выделяем текущую
        document.querySelectorAll('#servers-tbody tr').forEach(r => r.classList.remove('selected'));
        row.classList.add('selected');
    }
});

// Движение мыши с зажатой кнопкой: выделяем диапазон строк от startRow до текущей строки
tbody.addEventListener('mousemove', (e) => {
    if (!isDragging || !startRow) return;
    const currentRow = e.target.closest('tr');
    if (!currentRow || currentRow === startRow) return;

    // Снимаем фокус с редактируемой ячейки и убираем стандартное синее выделение текста браузером
    document.activeElement.blur();
    window.getSelection().removeAllRanges();

    const allRows = Array.from(tbody.querySelectorAll('tr'));
    const [min, max] = [
        Math.min(allRows.indexOf(startRow), allRows.indexOf(currentRow)),
        Math.max(allRows.indexOf(startRow), allRows.indexOf(currentRow))
    ];

    allRows.forEach((r, idx) => r.classList.toggle('selected', idx >= min && idx <= max));
});

// Отпускание кнопки мыши в любом месте окна завершает протяжку
window.addEventListener('mouseup', () => { isDragging = false; });

/* 4. Удаление выбранных строк */
document.getElementById('btn-delete').addEventListener('click', async () => {
    const selectedRows = Array.from(document.querySelectorAll('#servers-tbody tr.selected'));
    if (selectedRows.length === 0) {
        alert('Выделите хотя бы одну строку для удаления.');
        return;
    }

    // Собираем массив инвентарных номеров всех выделенных строк и отправляем на удаление
    const invNums = selectedRows.map(r => r.dataset.invNum);
    const res = await fetch('/api/servers/delete', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(invNums)
    });

    if (res.ok) {
        selectedRows.forEach(r => r.remove()); // Удаляем строки со страницы без перезагрузки
        showSaved();
    }
});

/* 5. Добавление новой строки */
const inputs = document.querySelectorAll('.add-input');
const addButton = document.getElementById('btn-add-server');

// Отслеживаем ввод текста: кнопка "Добавить сервер" становится активной только если заполнен Инв. №
inputs.forEach(input => {
    input.addEventListener('input', () => {
        const hasInv = document.getElementById('new-invNum').value.trim() !== '';
        addButton.disabled = !hasInv;
        addButton.classList.toggle('active', hasInv);
    });
});

// Отправка данных из нижней строки <tfoot> на сервер для создания новой записи
addButton.addEventListener('click', async () => {
    const payload = {
        invNum: document.getElementById('new-invNum').value.trim(),
        serverName: document.getElementById('new-serverName').value.trim(),
        ip: document.getElementById('new-ip').value.trim(),
        os: document.getElementById('new-os').value.trim(),
        specs: document.getElementById('new-specs').value.trim(),
        location: document.getElementById('new-location').value.trim(),
        comment: document.getElementById('new-comment').value.trim()
    };

    const res = await fetch('/api/servers', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload)
    });

    if (res.ok) {
        const created = await res.json();
        appendRow(created);             // Добавляем созданный сервер в конец таблицы
        inputs.forEach(i => i.value = ''); // Очищаем поля ввода
        addButton.disabled = true;
        addButton.classList.remove('active');
        showSaved();
    } else {
        const errText = await res.text();
        alert('Ошибка добавления: ' + errText);
    }
});

// Запускаем первоначальную загрузку таблицы при открытии страницы
loadServers();

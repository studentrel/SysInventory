/*Указатели на методы. К примеру кнопка с уникальным именем 
id="btn-open-add-user". Указывает на метод btnOpenModal*/

// Ссылки на элементы окна добавления нового пользователя и саму таблицу пользователей
const modalOverlay = document.getElementById('add-user-modal');
const btnOpenModal = document.getElementById('btn-open-add-user');
const btnCloseModal = document.getElementById('btn-close-user-modal');
const btnSubmitModal = document.getElementById('btn-submit-user-modal');
const modalRoleSelect = document.getElementById('modal-user-role');
const usersTbody = document.getElementById('users-tbody');

/* Элементы окна редактирования пользователя */
const editModalOverlay = document.getElementById('edit-user-modal');
const btnCloseEditModal = document.getElementById('btn-close-edit-modal');
const btnSubmitEditModal = document.getElementById('btn-submit-edit-modal');
const editRoleSelect = document.getElementById('edit-user-role');

let cachedUsers = [];     // Локальный кэш списка пользователей (чтобы мгновенно подставлять данные при нажатии "Изменить")
let editingUserId = null; // ID пользователя, которого админ редактирует в данный момент

// Словарь для перевода системных названий ролей из БД на понятный русский язык
const roleLabels = {
    'User': 'Только чтение',
    'Moderator': 'Возможность редактирования (модератор)',
    'Admin': 'Возможность администрирования (админ)'
};

// Переключает экран на вкладку "Управление пользователями" и запускает загрузку списка из БД
function openUsersWindow() {
    document.querySelectorAll('.window').forEach(win => win.classList.remove('active'));
    document.querySelectorAll('.nav-item').forEach(nav => nav.classList.remove('active'));
    document.getElementById('users-window').classList.add('active');
    document.getElementById('page-title').innerText = 'Управление пользователями';
    loadUsers();
}

// Запрашивает с бэкенда (/api/users) список пользователей и ролей, обновляет таблицу и выпадающие списки
async function loadUsers() {
    try {
        const res = await fetch('/api/users');
        if (!res.ok) {
            alert('Ошибка загрузки пользователей: статус ' + res.status);
            return;
        }
        const data = await res.json();
        cachedUsers = data.users; // Сохраняем свежий список пользователей в память

        // Формируем HTML-пункты <option> для выпадающих списков ролей в обоих модальных окнах
        const rolesOptionsHtml = data.roles
            .map(r => `<option value="${r.id}">${roleLabels[r.name] || r.name}</option>`)
            .join('');

        if (modalRoleSelect) modalRoleSelect.innerHTML = rolesOptionsHtml;
        if (editRoleSelect) editRoleSelect.innerHTML = rolesOptionsHtml;

        if (!usersTbody) return;
        usersTbody.innerHTML = ''; // Очищаем таблицу перед новой отрисовкой

        // Создаем строку <tr> для каждого пользователя из полученного массива
        data.users.forEach(u => {
            const tr = document.createElement('tr');
            const isMainAdmin = u.login.toLowerCase() === 'admin'; // Проверяем, является ли запись главным системным админом

            // Кнопка "Изменить" доступна для всех, а кнопку "Удалить" скрываем для главного Admin
            const editBtnHtml = `<button type="button" class="btn btn-primary btn-edit-user" data-user-id="${u.id}" style="padding:6px 14px; margin-right:6px;">Изменить</button>`;
            const deleteBtnHtml = !isMainAdmin
                ? `<button type="button" class="btn btn-danger btn-del-user" data-user-id="${u.id}" style="padding:6px 14px;">Удалить</button>`
                : '';

            tr.innerHTML = `
                <td>${u.id}</td>
                <td><strong>${u.login}</strong></td>
                <td>${u.fullName || ''}</td>
                <td>${roleLabels[u.roleName] || u.roleName}</td>
                <td>${editBtnHtml}${deleteBtnHtml}</td>
            `;
            usersTbody.appendChild(tr);
        });
    } catch (err) {
        alert('Не удалось связаться с /api/users: ' + err.message);
    }
}

/* Обработка кнопок "Изменить" и "Удалить" в таблице (через делегирование событий на tbody) */
if (usersTbody) {
    usersTbody.addEventListener('click', async (e) => {
        /* Кнопка "Изменить": находит пользователя в кэше и заполняет поля модального окна */
        if (e.target.classList.contains('btn-edit-user')) {
            const userId = parseInt(e.target.dataset.userId);
            const user = cachedUsers.find(u => u.id === userId);
            if (!user) return;

            editingUserId = user.id;
            const isMainAdmin = user.login.toLowerCase() === 'admin';

            const fullNameInput = document.getElementById('edit-user-fullname');
            const loginInput = document.getElementById('edit-user-login');
            const passwordInput = document.getElementById('edit-user-password');

            // Подставляем текущие данные пользователя (поле пароля оставляем пустым)
            fullNameInput.value = user.fullName || '';
            loginInput.value = user.login;
            passwordInput.value = '';
            editRoleSelect.value = user.roleId;

            /* Для главного Admin защищаем логин и роль от случайного изменения */
            loginInput.disabled = isMainAdmin;
            editRoleSelect.disabled = isMainAdmin;

            editModalOverlay.classList.add('open'); // Показываем окно редактирования
            fullNameInput.focus();
            return;
        }

        /* Кнопка "Удалить": запрашивает подтверждение и отправляет DELETE-запрос на сервер */
        if (e.target.classList.contains('btn-del-user')) {
            const userId = e.target.dataset.userId;
            if (!confirm('Удалить этого пользователя?')) return;

            const res = await fetch(`/api/users/${userId}`, { method: 'DELETE' });
            if (res.ok) loadUsers(); // Перерисовываем таблицу после удаления
            else alert(await res.text());
        }
    });
}

/* Закрытие и сохранение окна редактирования */
if (btnCloseEditModal && editModalOverlay) {
    btnCloseEditModal.addEventListener('click', () => {
        editModalOverlay.classList.remove('open');
    });
}

// Закрытие окна редактирования при клике по темному фону вокруг карточки
if (editModalOverlay) {
    editModalOverlay.addEventListener('click', (e) => {
        if (e.target === editModalOverlay) editModalOverlay.classList.remove('open');
    });
}

// Отправка обновленных данных пользователя в UsersController (/api/users/update)
if (btnSubmitEditModal) {
    btnSubmitEditModal.addEventListener('click', async () => {
        const fullName = document.getElementById('edit-user-fullname').value.trim();
        const login = document.getElementById('edit-user-login').value.trim();
        const newPassword = document.getElementById('edit-user-password').value;
        const roleId = parseInt(editRoleSelect.value);

        const res = await fetch('/api/users/update', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ id: editingUserId, login, fullName, roleId, newPassword })
        });

        if (res.ok) {
            editModalOverlay.classList.remove('open');
            loadUsers(); // Обновляем таблицу, чтобы сразу увидеть изменения
        } else {
            alert(await res.text());
        }
    });
}

/* Окно добавления нового пользователя (открывается по кнопке "+") */
if (btnOpenModal && modalOverlay) {
    btnOpenModal.addEventListener('click', () => {
        modalOverlay.classList.add('open');
        const nameInput = document.getElementById('modal-user-fullname');
        if (nameInput) nameInput.focus();
        loadUsers(); // Подгружаем актуальный список ролей в выпадающий список
    });
}

if (btnCloseModal && modalOverlay) {
    btnCloseModal.addEventListener('click', () => {
        modalOverlay.classList.remove('open');
    });
}

// Закрытие окна создания при клике по темному фону вокруг карточки
if (modalOverlay) {
    modalOverlay.addEventListener('click', (e) => {
        if (e.target === modalOverlay) modalOverlay.classList.remove('open');
    });
}

// Отправка данных нового пользователя на сервер (/api/users)
if (btnSubmitModal) {
    btnSubmitModal.addEventListener('click', async () => {
        const fullName = document.getElementById('modal-user-fullname').value.trim();
        const login = document.getElementById('modal-user-login').value.trim();
        const password = document.getElementById('modal-user-password').value;
        const roleId = parseInt(modalRoleSelect.value);

        const res = await fetch('/api/users', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ login, password, fullName, roleId })
        });

        if (res.ok) {
            // Очищаем поля формы, закрываем окно и обновляем таблицу пользователей
            document.getElementById('modal-user-fullname').value = '';
            document.getElementById('modal-user-login').value = '';
            document.getElementById('modal-user-password').value = '';
            modalOverlay.classList.remove('open');
            loadUsers();
        } else {
            alert(await res.text());
        }
    });
}

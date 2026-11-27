// API-контроллер управления учетными записями: просмотр списка, создание, редактирование и удаление пользователей.

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SysInventory.Data;
using SysInventory.Models;

namespace SysInventory.Controllers;

// Весь контроллер наглухо закрыт от Moderator и User — обращаться сюда может только Admin
[Authorize(Roles = "Admin")]
// Базовый адрес для AJAX-запросов из JavaScript: /api/users
[Route("api/[controller]")]
// Указывает, что контроллер принимает и возвращает данные в формате JSON
[ApiController]
public class UsersController : ControllerBase
{
    // Поле для хранения подключения к базе данных PostgreSQL
    private readonly AppDbContext _db;

    // Конструктор: получает подключение к БД от системы и сохраняет в поле _db
    public UsersController(AppDbContext db) => _db = db;

    // GET: /api/users — отдает список всех пользователей (без хешей паролей!) и список ролей
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        /* Загружаем пользователей, подтягиваем их роли (Include) и через Select формируем 
           безопасный объект без поля PasswordHash, чтобы не светить хеши в браузере */
        var users = await _db.Users
            .Include(u => u.Role)
            .OrderBy(u => u.Id)
            .Select(u => new
            {
                u.Id,
                u.Login,
                u.FullName,
                u.RoleId,
                RoleName = u.Role != null ? u.Role.Name : ""
            })
            .ToListAsync();

        // Загружаем справочник ролей для заполнения выпадающих списков в окнах
        var roles = await _db.Roles.OrderBy(r => r.Id).ToListAsync();

        return Ok(new { users, roles });
    }

    // Вспомогательная модель (DTO) для приема данных при создании нового пользователя
    public record CreateUserDto(string Login, string Password, string? FullName, int RoleId);

    // POST: /api/users — регистрирует нового пользователя в базе данных
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserDto dto)
    {
        // Проверяем, что обязательные поля заполнены
        if (string.IsNullOrWhiteSpace(dto.Login) || string.IsNullOrWhiteSpace(dto.Password))
            return BadRequest("Логин и пароль обязательны");

        // Убираем случайные пробелы и проверяем, не занят ли логин (без учета регистра букв)
        var normalizedLogin = dto.Login.Trim();
        if (await _db.Users.AnyAsync(u => u.Login.ToLower() == normalizedLogin.ToLower()))
            return BadRequest("Пользователь с таким логином уже существует");

        // Создаем нового пользователя и превращаем его пароль в криптографический хеш
        var hasher = new PasswordHasher<User>();
        var user = new User
        {
            Login = normalizedLogin,
            FullName = dto.FullName?.Trim(),
            RoleId = dto.RoleId
        };
        user.PasswordHash = hasher.HashPassword(user, dto.Password);

        // Добавляем в базу и сохраняем
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return Ok();
    }

    // Вспомогательная модель (DTO) для приема данных из окна редактирования пользователя
    public record UpdateUserDto(int Id, string Login, string? FullName, int RoleId, string? NewPassword);

    // POST: /api/users/update — сохраняет изменения ФИО, логина, роли и (опционально) нового пароля
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] UpdateUserDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Login))
            return BadRequest("Логин не может быть пустым");

        // Ищем редактируемого пользователя в базе по его ID
        var user = await _db.Users.FindAsync(dto.Id);
        if (user == null) return NotFound();

        // Проверяем, не занят ли новый логин другим пользователем (исключая текущую запись u.Id != dto.Id)
        var normalizedLogin = dto.Login.Trim();
        if (await _db.Users.AnyAsync(u => u.Id != dto.Id && u.Login.ToLower() == normalizedLogin.ToLower()))
            return BadRequest("Пользователь с таким логином уже существует");

        // Проверяем, является ли эта запись главным системным администратором
        bool isMainAdmin = user.Login.Equals("Admin", StringComparison.OrdinalIgnoreCase);

        // Защита от случайного переименования или понижения прав главного Admin
        if (!isMainAdmin)
        {
            user.Login = normalizedLogin;
            user.RoleId = dto.RoleId;
        }

        // Обновляем ФИО
        user.FullName = dto.FullName?.Trim();

        // Обновляем пароль только если админ вписал новый в поле (если оставил пустым — старый сохранится)
        if (!string.IsNullOrWhiteSpace(dto.NewPassword))
        {
            var hasher = new PasswordHasher<User>();
            user.PasswordHash = hasher.HashPassword(user, dto.NewPassword);
        }

        await _db.SaveChangesAsync();
        return Ok();
    }

    // DELETE: /api/users/{id} — удаляет учетную запись из базы по ее ID
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound();

        // Блокируем удаление главного администратора, чтобы не потерять доступ к системе
        if (user.Login.Equals("Admin", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Нельзя удалить главного администратора");

        _db.Users.Remove(user);
        await _db.SaveChangesAsync();
        return Ok();
    }
}

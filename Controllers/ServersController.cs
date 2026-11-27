// API-контроллер для работы с таблицей серверов: загрузка списка, добавление, точечное редактирование ячеек и удаление.

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SysInventory.Data;
using SysInventory.Models;

namespace SysInventory.Controllers;

// Просматривать данные могут все авторизованные пользователи (включая роль User)
[Authorize]
// Задает базовый URL-адрес для запросов из JavaScript: /api/servers
[Route("api/[controller]")]
// Указывает, что контроллер возвращает не HTML-страницы, а чистые данные в формате JSON
[ApiController]
public class ServersController : ControllerBase
{
    // Поле для хранения подключения к базе данных PostgreSQL
    private readonly AppDbContext _db;

    // Конструктор: получает подключение к БД от системы и сохраняет в поле _db
    public ServersController(AppDbContext db) => _db = db;

    // GET: /api/servers — загружает все серверы из БД, сортирует по инвентарному номеру и отдает в JS
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var list = await _db.Servers.OrderBy(s => s.InvNum).ToListAsync();
        return Ok(list);
    }

    // POST: /api/servers — добавляет новый сервер в БД (доступно только Admin и Moderator)
    [HttpPost]
    [Authorize(Roles = "Admin,Moderator")]
    public async Task<IActionResult> Create([FromBody] Server model)
    {
        // Проверяем, что обязательное поле инвентарного номера заполнено
        if (string.IsNullOrWhiteSpace(model.InvNum))
            return BadRequest("Инвентарный номер обязателен");

        // Проверяем, нет ли уже в базе сервера с таким же инвентарным номером (первичным ключом)
        if (await _db.Servers.AnyAsync(s => s.InvNum == model.InvNum))
            return BadRequest("Сервер с таким инвентарным номером уже существует");

        // Жестко присваиваем код категории "serv" (Сервер)
        model.CategoryCode = "serv";

        // Добавляем запись в контекст и сохраняем изменения в PostgreSQL
        _db.Servers.Add(model);
        await _db.SaveChangesAsync();

        // Возвращаем созданную запись обратно в JS, чтобы сразу отрисовать её в таблице
        return Ok(model);
    }

    // Вспомогательная структура (DTO) для приема данных об одной измененной ячейке из JavaScript
    public record CellUpdateDto(string OldInvNum, string Field, string? Value);

    // POST: /api/servers/update-cell — обновляет одно конкретное поле прямо в базе данных
    [HttpPost("update-cell")]
    [Authorize(Roles = "Admin,Moderator")]
    public async Task<IActionResult> UpdateCell([FromBody] CellUpdateDto dto)
    {
        var val = dto.Value?.Trim();

        /* По названию измененной колонки (dto.Field) выполняем прямой SQL-запрос UPDATE в базе.
           ExecuteUpdateAsync позволяет изменять даже первичный ключ (invNum), если новый номер не пустой. */
        int updated = dto.Field switch
        {
            "invNum" => !string.IsNullOrWhiteSpace(val)
                ? await _db.Servers.Where(s => s.InvNum == dto.OldInvNum)
                    .ExecuteUpdateAsync(s => s.SetProperty(p => p.InvNum, val))
                : 0,
            "serverName" => await _db.Servers.Where(s => s.InvNum == dto.OldInvNum)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.ServerName, val)),
            "ip" => await _db.Servers.Where(s => s.InvNum == dto.OldInvNum)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Ip, val)),
            "os" => await _db.Servers.Where(s => s.InvNum == dto.OldInvNum)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Os, val)),
            "specs" => await _db.Servers.Where(s => s.InvNum == dto.OldInvNum)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Specs, val)),
            "location" => await _db.Servers.Where(s => s.InvNum == dto.OldInvNum)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Location, val)),
            "comment" => await _db.Servers.Where(s => s.InvNum == dto.OldInvNum)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Comment, val)),
            _ => 0
        };

        // Если хотя бы одна строка в БД обновилась — возвращаем успех (200 OK), иначе — ошибку
        return updated > 0 ? Ok() : BadRequest("Не удалось обновить запись");
    }

    // POST: /api/servers/delete — массово удаляет все выделенные строки по списку их инвентарных номеров
    [HttpPost("delete")]
    [Authorize(Roles = "Admin,Moderator")]
    public async Task<IActionResult> Delete([FromBody] List<string> invNums)
    {
        if (invNums == null || invNums.Count == 0) return BadRequest();

        // Выполняет прямой SQL-запрос DELETE FROM servers WHERE "Инв_ном" IN (...)
        await _db.Servers
            .Where(s => invNums.Contains(s.InvNum))
            .ExecuteDeleteAsync();

        return Ok();
    }
}

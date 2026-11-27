// Отвечает за открытие главной страницы и разделение интерфейса по ролям пользователей.

using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SysInventory.Models;
using Microsoft.AspNetCore.Authorization;

namespace SysInventory.Controllers;

// Закрывает весь контроллер от неавторизованных гостей (без входа кидает на страницу авторизации)
[Authorize]
public class HomeController : Controller
{
    // Стандартный инструмент для записи системных логов и ошибок в консоль
    private readonly ILogger<HomeController> _logger;

    // Конструктор: автоматически получает логгер от системы при создании контроллера
    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    // Главная страница приложения: распределяет пользователей по их уровням доступа
    public IActionResult Index()
    {
        // Если вошел обычный пользователь ("Только чтение") — открываем страницу ReadOnly.cshtml
        if (User.IsInRole("User"))
        {
            return View("ReadOnly");
        }

        // Для Admin и Moderator открываем полную страницу Index.cshtml с возможностью редактирования
        return View();
    }

    // Стандартная страница шаблона (в проекте не используется, оставлена по умолчанию)
    public IActionResult Privacy()
    {
        return View();
    }

    // Стандартный обработчик критических сбоев: отключает кэширование и показывает страницу ошибки
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

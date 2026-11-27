// Принимает логин/пароль из формы, сверяет криптографический хеш с базой и выдает браузеру авторизационную куку.

using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SysInventory.Data;
using SysInventory.Models;

namespace SysInventory.Controllers;

public class AccountController : Controller
{
    //Поле, в котором контроллер хранит подключение к базе данных PostgreSQL.
    private readonly AppDbContext _db;

    /*В Program.cs мы зарегистрировали базу данных, система при каждом запросе сама открывает соединение с PostgreSQL
     и передает его сюда.  => _db = db - перекладывает полученное подключение из временного параметра db в постоянное 
     поле класса _db, чтобы метод Login ниже мог делать запросы к таблицам. */
    public AccountController(AppDbContext db) => _db = db;

    //При обычном открытии страницы отрисовывает файл Login.cshtml
    [HttpGet]
    public IActionResult Login() => View();

    // Отвечает за проверку логина и пароля при авторизации
    [HttpPost]
    public async Task<IActionResult> Login(string login, string password)
    {
        //Ищет пользователя в базе по введенному логину, и если не находит возвращает текст ошибки.
        var user = await _db.Users.Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Login == login);

        if (user == null)
        {
            ViewBag.Error = "Неверный логин или пароль";
            return View();
        }

        //Инструмент для работы с паролями. Превращает обычный пароль в зашифрованный хеш
        var hasher = new PasswordHasher<User>();

        /*Сверяет введенный пользователем пароль с зашифрованным хешем из базы данных, 
        и если они не совпадают возвращает ошибку.*/
        var result = hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (result == PasswordVerificationResult.Failed)
        {
            ViewBag.Error = "Неверный логин или пароль";
            return View();
        }

        /*Создает цифровой паспорт пользователя, чтобы сайт при каждом переходе по страницам знал, 
        кто именно вошел и какие у него права. */
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, user.Login),
            new Claim("FullName", user.FullName ?? user.Login),
            new Claim(ClaimTypes.Role, user.Role?.Name ?? "User")
        };

        //Берет цифровой паспорт и зашифровывает эти данные в куки
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

        //Перенаправляет пользователя на главную страницу 
        return RedirectToAction("Index", "Home");
    }

    //Завершает сессию пользователя. Удаляет данные из куки и возвращает пользователя на страницу
    //авторизации
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login");
    }
}
// Главный файл запуска приложения: настраивает подключение к PostgreSQL, авторизацию по кукам,
// создает главного администратора при старте и запускает веб-сервер.

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SysInventory.Data;
using SysInventory.Models;

// Создаем строитель веб-приложения (загружает настройки из appsettings.json)
var builder = WebApplication.CreateBuilder(args);

// Регистрируем поддержку контроллеров и HTML-представлений (архитектура MVC)
builder.Services.AddControllersWithViews();

// Подключаем контекст базы данных AppDbContext к PostgreSQL по строке соединения "DefaultConnection"
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Настраиваем систему входа через зашифрованные Cookie-файлы браузера
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";               // Куда отправлять неавторизованных пользователей
        options.AccessDeniedPath = "/Account/AccessDenied"; // Куда отправлять при нехватке прав доступа
    });

// Собираем готовое приложение со всеми зарегистрированными сервисами
var app = builder.Build();

/* Блок инициализации при запуске: гарантирует, что в базе всегда есть учетная запись 
   главного администратора (Admin / 1234567), чтобы нельзя было случайно потерять доступ к системе */
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var adminRole = db.Roles.FirstOrDefault(r => r.Name == "Admin");
    if (adminRole != null)
    {
        var hasher = new PasswordHasher<User>();
        var admin = db.Users.FirstOrDefault(u => u.Login.ToLower() == "admin");
        if (admin == null)
        {
            admin = new User { Login = "Admin", FullName = "Администратор", RoleId = adminRole.Id };
            db.Users.Add(admin);
        }
        admin.Login = "Admin";
        admin.PasswordHash = hasher.HashPassword(admin, "1234567");
        db.SaveChanges();
    }
}

// В боевом режиме (не при разработке) перенаправляем сбои на красивую страницу ошибки
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles(); // Разрешаем браузеру скачивать CSS, JS и картинки из папки wwwroot
app.UseRouting();     // Включаем разбор URL-адресов запросов

app.UseAuthentication(); // 1. Сначала определяем, кто пользователь (читаем Cookie)
app.UseAuthorization();  // 2. Затем проверяем, пускать ли его на запрашиваемую страницу (проверка ролей)

// Настраиваем маршрут по умолчанию: при открытии сайта запускается HomeController -> метод Index
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Запускаем веб-сервер и начинаем принимать запросы от браузеров
app.Run();
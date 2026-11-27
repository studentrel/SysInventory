// Контекст базы данных (Entity Framework Core): связывает C#-классы из Models с таблицами PostgreSQL.

using Microsoft.EntityFrameworkCore;
using SysInventory.Models;

namespace SysInventory.Data;

// Наследуемся от базового класса DbContext, который умеет переводить C#-запросы в чистый SQL
public class AppDbContext : DbContext
{
    // Конструктор: принимает настройки подключения к PostgreSQL (строку соединения из Program.cs)
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    /* Наборы данных (DbSet) — каждый соответствует отдельной таблице в базе данных.
       Именно через эти свойства контроллеры выполняют чтение, добавление, обновление и удаление записей. */
    public DbSet<Category> Categories => Set<Category>(); // Таблица categories (справочник категорий)
    public DbSet<Server> Servers => Set<Server>();       // Таблица servers (учет серверов)
    public DbSet<Role> Roles => Set<Role>();             // Таблица roles (роли доступа)
    public DbSet<User> Users => Set<User>();             // Таблица users (учетные записи пользователей)
}
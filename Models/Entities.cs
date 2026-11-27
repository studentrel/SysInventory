// Модели данных (Сущности): описывают структуру таблиц и колонок из базы данных PostgreSQL в виде C#-классов.

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SysInventory.Models;

// Привязывает класс к таблице "categories" (справочник видов оборудования: serv, pc, lt, nt, net)
[Table("categories")]
public class Category
{
    [Key] // Указывает, что это первичный ключ (PRIMARY KEY)
    [Column("code")] // Точное имя колонки в PostgreSQL
    public string Code { get; set; } = null!;

    [Column("name")]
    public string Name { get; set; } = null!;
}

// Привязывает класс к таблице "servers" (учет серверов)
[Table("servers")]
public class Server
{
    [Key] // Первичный ключ — уникальный инвентарный номер сервера
    [Column("Инв_ном")]
    public string InvNum { get; set; } = null!;

    [Column("category_code")] // Внешний ключ на таблицу categories (по умолчанию "serv")
    public string CategoryCode { get; set; } = "serv";

    // Знак "?" после string означает, что колонка в БД может быть пустой (NULL)
    [Column("Имя_сервера")]
    public string? ServerName { get; set; }

    [Column("Айпи")]
    public string? Ip { get; set; }

    [Column("ОС")]
    public string? Os { get; set; }

    [Column("Характеристика")]
    public string? Specs { get; set; }

    [Column("Расположение")]
    public string? Location { get; set; }

    [Column("Комментарий")]
    public string? Comment { get; set; }
}

// Привязывает класс к таблице "roles" (справочник ролей: Admin, Moderator, User)
[Table("roles")]
public class Role
{
    [Key] // Первичный ключ с автоинкрементом (SERIAL)
    [Column("id")]
    public int Id { get; set; }

    [Column("name")]
    public string Name { get; set; } = null!;
}

// Привязывает класс к таблице "users" (учетные записи пользователей системы)
[Table("users")]
public class User
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("login")]
    public string Login { get; set; } = null!;

    [Column("password_hash")] // Храним не открытый пароль, а его криптографический хеш
    public string PasswordHash { get; set; } = null!;

    [Column("full_name")] // ФИО пользователя (необязательное поле)
    public string? FullName { get; set; }

    [Column("role_id")] // Числовой внешний ключ, ссылающийся на id в таблице roles
    public int RoleId { get; set; }

    // Навигационное свойство: позволяет автоматически подгружать объект роли через .Include(u => u.Role)
    [ForeignKey("RoleId")]
    public Role? Role { get; set; }
}
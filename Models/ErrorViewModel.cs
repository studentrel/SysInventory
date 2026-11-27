// Стандартная модель шаблона ASP.NET Core MVC для передачи информации о сбое на страницу ошибки (Error.cshtml).

namespace SysInventory.Models;

public class ErrorViewModel
{
    // Уникальный идентификатор текущего HTTP-запроса, при обработке которого произошла ошибка
    public string? RequestId { get; set; }

    // Вычисляемое свойство: возвращает true, если RequestId не пустой (чтобы показать его на экране)
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
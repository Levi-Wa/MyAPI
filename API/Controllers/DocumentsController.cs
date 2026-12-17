// Подключаем атрибуты и классы ASP.NET Core MVC (ControllerBase, ActionResult, HttpGet/Post/Put/Delete и др.)
using Microsoft.AspNetCore.Mvc;
// Подключаем Singleton DAO, через который контроллер получает доступ к активной БД (IDatabase)
using MyAPP.API.Singletons;
// Подключаем модель сущности Documents из проекта Common
using MyAPP.Common.DB.Entity;

// Пространство имён для всех API-контроллеров
namespace MyAPP.API.Controllers;

// [ApiController] включает автоматическую валидацию и привязку параметров.
// Базовый адрес контроллера: /api/Documents.
[ApiController]
[Route("api/[controller]")]
public class DocumentsController : ControllerBase
{
    // GET /api/Documents — возвращает все документы
    [HttpGet]
    public ActionResult<List<Documents>> GetAll()
    {
        return Ok(DAO.Instance.Documents.GetAll());
    }

    // GET /api/Documents/5 — возвращает один документ по document_id
    [HttpGet("{id:int}")]
    public ActionResult<Documents> GetById(int id)
    {
        var item = DAO.Instance.Documents.GetById(id);
        if (item is null)
            return NotFound(new { error = $"Документ с ID {id} не найден." });

        return Ok(item);
    }

    // GET /api/Documents/by-date-range?from=2026-01-01&to=2026-12-31 — кастомная выборка документов за диапазон дат
    [HttpGet("by-date-range")]
    public ActionResult<List<Documents>> GetByDateRange([FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        // Проверяем, что начало периода не позже конца периода
        if (from > to)
            return BadRequest(new { error = "Дата начала (from) не может быть больше даты окончания (to)." });

        return Ok(DAO.Instance.Documents.GetByDateRange(from, to));
    }

    // GET /api/Documents/by-counterparty/2 — кастомная выборка документов по ID контрагента
    [HttpGet("by-counterparty/{counterpartyId:int}")]
    public ActionResult<List<Documents>> GetByCounterparty(int counterpartyId)
    {
        return Ok(DAO.Instance.Documents.GetByCounterparty(counterpartyId));
    }

    // GET /api/Documents/by-type/1 — кастомная выборка документов по числовому типу документа
    [HttpGet("by-type/{documentType:int}")]
    public ActionResult<List<Documents>> GetByType(int documentType)
    {
        return Ok(DAO.Instance.Documents.GetByType(documentType));
    }

    // POST /api/Documents — создаёт новый документ из JSON-тела запроса
    [HttpPost]
    public IActionResult Add([FromBody] Documents document)
    {
        DAO.Instance.Documents.Add(document);
        return Created(string.Empty, document);
    }

    // PUT /api/Documents/5 — обновляет документ по document_id
    [HttpPut("{id:int}")]
    public IActionResult Update(int id, [FromBody] Documents document)
    {
        if (id <= 0)
            return BadRequest(new { error = "ID должен быть больше 0." });

        // Присваиваем ID из маршрута
        document.DocumentId = (uint)id;

        if (!DAO.Instance.Documents.Update(document))
            return NotFound(new { error = $"Документ с ID {id} не найден." });

        return NoContent();
    }

    // DELETE /api/Documents/5 — удаляет документ по document_id
    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        if (!DAO.Instance.Documents.Delete(id))
            return NotFound(new { error = $"Документ с ID {id} не найден." });

        return NoContent();
    }
}

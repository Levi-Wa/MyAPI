// Подключаем атрибуты и классы ASP.NET Core MVC (ControllerBase, ActionResult, HttpGet/Post/Put/Delete и др.)
using Microsoft.AspNetCore.Mvc;
// Подключаем Singleton DAO, через который контроллер получает доступ к активной БД (IDatabase)
using MyAPP.API.Singletons;
// Подключаем модель сущности MaterialMovements из проекта Common
using MyAPP.Common.DB.Entity;

// Пространство имён для всех API-контроллеров
namespace MyAPP.API.Controllers;

// [ApiController] включает автоматическую валидацию и привязку параметров.
// Базовый адрес контроллера: /api/MaterialMovements.
[ApiController]
[Route("api/[controller]")]
public class MaterialMovementsController : ControllerBase
{
    // GET /api/MaterialMovements — возвращает все строки движения материалов
    [HttpGet]
    public ActionResult<List<MaterialMovements>> GetAll()
    {
        return Ok(DAO.Instance.MaterialMovements.GetAll());
    }

    // GET /api/MaterialMovements/5 — возвращает одну запись движения по record_id
    [HttpGet("{id:int}")]
    public ActionResult<MaterialMovements> GetById(int id)
    {
        var item = DAO.Instance.MaterialMovements.GetById(id);
        if (item is null)
            return NotFound(new { error = $"Запись движения с ID {id} не найдена." });

        return Ok(item);
    }

    // GET /api/MaterialMovements/by-document/3 — кастомная выборка движений по ID документа
    [HttpGet("by-document/{documentId:int}")]
    public ActionResult<List<MaterialMovements>> GetByDocument(int documentId)
    {
        return Ok(DAO.Instance.MaterialMovements.GetByDocument(documentId));
    }

    // GET /api/MaterialMovements/by-catalog/5 (или /by-catalog/СТ-001) — движения по ID материала или каталожному номеру
    [HttpGet("by-catalog/{catalogId}")]
    public ActionResult<List<MaterialMovements>> GetByCatalog(string catalogId)
    {
        if (string.IsNullOrWhiteSpace(catalogId))
            return BadRequest(new { error = "Параметр catalogId не может быть пустым." });

        return Ok(DAO.Instance.MaterialMovements.GetByCatalog(catalogId));
    }

    // GET /api/MaterialMovements/balance/5 (или /balance/СТ-001) — кастомный расчёт текущего остатка материала
    [HttpGet("balance/{catalogId}")]
    public ActionResult<decimal> GetBalance(string catalogId)
    {
        if (string.IsNullOrWhiteSpace(catalogId))
            return BadRequest(new { error = "Параметр catalogId не может быть пустым." });

        return Ok(DAO.Instance.MaterialMovements.GetBalance(catalogId));
    }

    // GET /api/MaterialMovements/total-income/5?from=2026-01-01&to=2026-12-31 — суммарный приход за период дат
    [HttpGet("total-income/{catalogId}")]
    public ActionResult<decimal> GetTotalIncome(string catalogId, [FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        if (string.IsNullOrWhiteSpace(catalogId))
            return BadRequest(new { error = "Параметр catalogId не может быть пустым." });

        if (from > to)
            return BadRequest(new { error = "Дата начала (from) не может быть больше даты окончания (to)." });

        return Ok(DAO.Instance.MaterialMovements.GetTotalIncome(catalogId, from, to));
    }

    // GET /api/MaterialMovements/total-expense/5?from=2026-01-01&to=2026-12-31 — суммарный расход за период дат
    [HttpGet("total-expense/{catalogId}")]
    public ActionResult<decimal> GetTotalExpense(string catalogId, [FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        if (string.IsNullOrWhiteSpace(catalogId))
            return BadRequest(new { error = "Параметр catalogId не может быть пустым." });

        if (from > to)
            return BadRequest(new { error = "Дата начала (from) не может быть больше даты окончания (to)." });

        return Ok(DAO.Instance.MaterialMovements.GetTotalExpense(catalogId, from, to));
    }

    // POST /api/MaterialMovements — добавляет новую запись движения из JSON-тела запроса
    [HttpPost]
    public IActionResult Add([FromBody] MaterialMovements movement)
    {
        DAO.Instance.MaterialMovements.Add(movement);
        return Created(string.Empty, movement);
    }

    // PUT /api/MaterialMovements/5 — обновляет запись движения по record_id
    [HttpPut("{id:int}")]
    public IActionResult Update(int id, [FromBody] MaterialMovements movement)
    {
        if (id <= 0)
            return BadRequest(new { error = "ID должен быть больше 0." });

        // Присваиваем ID из маршрута
        movement.RecordId = (uint)id;

        if (!DAO.Instance.MaterialMovements.Update(movement))
            return NotFound(new { error = $"Запись движения с ID {id} не найдена." });

        return NoContent();
    }

    // DELETE /api/MaterialMovements/5 — удаляет запись движения по record_id
    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        if (!DAO.Instance.MaterialMovements.Delete(id))
            return NotFound(new { error = $"Запись движения с ID {id} не найдена." });

        return NoContent();
    }
}

using Microsoft.AspNetCore.Mvc;
using MyAPP.API.Singletons;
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

    // GET /api/MaterialMovements/by-catalog/5 (или /by-catalog/СТ-001) — движения по ID материала или каталожному номеру.
    // [HttpGet("by-catalog/{catalogId}")] — обрабатывает GET-запрос; '{catalogId}' без ':int' принимает как числа ("5"), так и текст ("СТ-001"),
    // а значение из URL автоматически подставляется в параметр 'string catalogId' метода ниже.
    [HttpGet("by-catalog/{catalogId}")]
    // ActionResult<List<MaterialMovements>> — метод может вернуть либо HTTP-ошибку (например, 400 BadRequest), либо список движений (200 OK)
    public ActionResult<List<MaterialMovements>> GetByCatalog(string catalogId)
    {
        // Проверяем, что параметр не пустой и не состоит из одних пробелов
        if (string.IsNullOrWhiteSpace(catalogId))
            // BadRequest(...) возвращает HTTP-статус 400 Bad Request («некорректный запрос») и анонимный JSON-объект {"error": "..."}
            return BadRequest(new { error = "Параметр catalogId не может быть пустым." });

        // DAO.Instance.MaterialMovements.GetByCatalog(catalogId) запрашивает движения из активной БД
        // (внутри таблицы int.TryParse определит, передан ли числовой ID или строковый артикул),
        // а Ok(...) упаковывает полученный список в HTTP-ответ 200 OK в формате JSON
        return Ok(DAO.Instance.MaterialMovements.GetByCatalog(catalogId));
    }

    // GET /api/MaterialMovements/balance/5 (или /balance/СТ-001) — кастомный расчёт текущего остатка материала
    [HttpGet("balance/{catalogId}")]
    public ActionResult<decimal> GetBalance(string catalogId)
    {
        if (string.IsNullOrWhiteSpace(catalogId))
            return BadRequest(new { error = "Параметр catalogId не может быть пустым." });

        // Возвращаем рассчитанный остаток (число decimal) со статусом 200 OK
        return Ok(DAO.Instance.MaterialMovements.GetBalance(catalogId));
    }

    // GET /api/MaterialMovements/total-income/5?from=2026-01-01&to=2026-12-31 — суммарный приход за период дат.
    // {catalogId} берётся из пути URL, а [FromQuery] DateTime from и to — из строки запроса после '?' (?from=...&to=...)
    [HttpGet("total-income/{catalogId}")]
    public ActionResult<decimal> GetTotalIncome(string catalogId, [FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        if (string.IsNullOrWhiteSpace(catalogId))
            return BadRequest(new { error = "Параметр catalogId не может быть пустым." });

        // Проверяем логику периода: дата начала не должна быть позже даты конца, иначе возвращаем 400 Bad Request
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

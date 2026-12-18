using Microsoft.AspNetCore.Mvc;
using MyAPP.API.Singletons;
using MyAPP.Common.DB.Entity;

// Пространство имён для всех API-контроллеров
namespace MyAPP.API.Controllers;

// [ApiController] включает автоматическую валидацию модели и привязку JSON.
// Базовый адрес контроллера: /api/Counterparties.
[ApiController]
[Route("api/[controller]")]
public class CounterpartiesController : ControllerBase
{
    // GET /api/Counterparties — возвращает список всех контрагентов
    [HttpGet]
    public ActionResult<List<Counterparties>> GetAll()
    {
        // Возвращаем список со статусом 200 OK
        return Ok(DAO.Instance.Counterparties.GetAll());
    }

    // GET /api/Counterparties/5 — ищет одного контрагента по числовому ID
    [HttpGet("{id:int}")]
    public ActionResult<Counterparties> GetById(int id)
    {
        var item = DAO.Instance.Counterparties.GetById(id);
        // Если контрагент не найден (item == null):
        // NotFound(...) возвращает HTTP-ответ 404 Not Found, а 'new { error = ... }' создаёт временный (анонимный) объект,
        // который ASP.NET Core превратит в JSON вида {"error": "Контрагент с ID 5 не найден."}
        if (item is null)
            return NotFound(new { error = $"Контрагент с ID {id} не найден." });

        return Ok(item);
    }

    // GET /api/Counterparties/by-type?type=Поставщик — кастомный поиск контрагентов по типу
    [HttpGet("by-type")]
    public ActionResult<List<Counterparties>> GetByType([FromQuery] string type)
    {
        if (string.IsNullOrWhiteSpace(type))
            return BadRequest(new { error = "Параметр type не может быть пустым." });

        return Ok(DAO.Instance.Counterparties.GetByType(type));
    }

    // GET /api/Counterparties/by-name?name=Металл — кастомный поиск контрагентов по части названия
    [HttpGet("by-name")]
    public ActionResult<List<Counterparties>> GetByName([FromQuery] string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { error = "Параметр name не может быть пустым." });

        return Ok(DAO.Instance.Counterparties.GetByName(name));
    }

    // POST /api/Counterparties — создаёт нового контрагента из JSON-тела запроса
    [HttpPost]
    public IActionResult Add([FromBody] Counterparties counterparty)
    {
        DAO.Instance.Counterparties.Add(counterparty);
        // Возвращаем статус 201 Created и переданный объект
        return Created(string.Empty, counterparty);
    }

    // PUT /api/Counterparties/5 — обновляет существующего контрагента
    [HttpPut("{id:int}")]
    public IActionResult Update(int id, [FromBody] Counterparties counterparty)
    {
        if (id <= 0)
            return BadRequest(new { error = "ID должен быть больше 0." });

        // Присваиваем ID из маршрута, чтобы обновить именно указанную запись
        counterparty.CounterpartyId = (uint)id;

        // '!' означает «НЕ» (отрицание логического true/false):
        //   1) DAO.Instance берёт активную БД (SQLite или MariaDB из config.json);
        //   2) .Counterparties обращается к таблице контрагентов;
        //   3) .Update(counterparty) пытается обновить запись и возвращает bool: true — обновлено, false — ID не найден;
        //   4) '!' превращает false в true, чтобы зайти внутрь if;
        //   5) NotFound(new { error = $"..." }) возвращает HTTP 404 и анонимный JSON-объект {"error": "Контрагент с ID ... не найден."}.
        if (!DAO.Instance.Counterparties.Update(counterparty))
            return NotFound(new { error = $"Контрагент с ID {id} не найден." });

        // Успешное обновление без тела ответа — 204 No Content
        return NoContent();
    }

    // DELETE /api/Counterparties/5 — удаляет контрагента по ID
    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        // '!' («НЕ»): если Delete(id) вернул false (записи с таким ID нет),
        // возвращаем HTTP 404 Not Found с анонимным JSON-объектом {"error": "..."}
        if (!DAO.Instance.Counterparties.Delete(id))
            return NotFound(new { error = $"Контрагент с ID {id} не найден." });

        return NoContent();
    }
}

using Microsoft.AspNetCore.Mvc;
using MyAPP.API.Singletons;
using MyAPP.Common.DB.Entity;

// Пространство имён для всех API-контроллеров
namespace MyAPP.API.Controllers;

// [ApiController] включает автоматическую проверку входящего JSON и удобную привязку параметров.
// [Route("api/[controller]")] задаёт базовый адрес контроллера: слово [controller] заменяется на имя класса без "Controller",
// то есть базовый URL этого контроллера — /api/UnitsMeasure.
[ApiController]
[Route("api/[controller]")]
public class UnitsMeasureController : ControllerBase
{
    // GET /api/UnitsMeasure — возвращает полный список единиц измерения
    // ActionResult<List<UnitsMeasure>> означает, что метод возвращает либо список с кодом 200 OK, либо ошибку HTTP
    [HttpGet]
    public ActionResult<List<UnitsMeasure>> GetAll()
    {
        // Ok(...) упаковывает список в HTTP-ответ со статусом 200 OK и сериализует его в JSON
        return Ok(DAO.Instance.UnitsMeasure.GetAll());
    }

    // GET /api/UnitsMeasure/5 — '{id:int}' берёт число из URL и передаёт его в параметр id (ограничение ':int' принимает только целые числа)
    [HttpGet("{id:int}")]
    public ActionResult<UnitsMeasure> GetById(int id)
    {
        // Запрашиваем одну единицу измерения через свойство UnitsMeasure выбранной БД
        var item = DAO.Instance.UnitsMeasure.GetById(id);
        // Если запись не найдена (null), возвращаем HTTP 404 Not Found с понятным JSON-сообщением
        if (item is null)
            return NotFound(new { error = $"Единица измерения с ID {id} не найдена." });

        // Если найдена — возвращаем объект со статусом 200 OK
        return Ok(item);
    }

    // GET /api/UnitsMeasure/by-name?name=Килограмм — [FromQuery] берёт значение name из строки запроса после '?'
    [HttpGet("by-name")]
    public ActionResult<UnitsMeasure> GetByName([FromQuery] string name)
    {
        // Проверяем, что параметр name действительно передали и он не пустой
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { error = "Параметр name не может быть пустым." });

        var item = DAO.Instance.UnitsMeasure.GetByName(name);
        if (item is null)
            return NotFound(new { error = $"Единица измерения '{name}' не найдена." });

        return Ok(item);
    }

    // POST /api/UnitsMeasure — добавляет новую единицу измерения
    // [FromBody] указывает, что объект UnitsMeasure нужно прочитать из JSON-тела HTTP-запроса
    [HttpPost]
    public IActionResult Add([FromBody] UnitsMeasure unit)
    {
        // Передаём объект в метод Add таблицы units_measure
        DAO.Instance.UnitsMeasure.Add(unit);
        // Created(...) возвращает HTTP-статус 201 Created («ресурс успешно создан»)
        return Created(string.Empty, unit);
    }

    // PUT /api/UnitsMeasure/5 — полностью обновляет единицу измерения по ID из адреса
    [HttpPut("{id:int}")]
    public IActionResult Update(int id, [FromBody] UnitsMeasure unit)
    {
        // Проверяем корректность ID из URL
        if (id <= 0)
            return BadRequest(new { error = "ID должен быть больше 0." });

        // Синхронизируем ID внутри объекта с ID из адресной строки, чтобы обновить именно эту запись
        unit.UnitId = (uint)id;

        // Если Update вернул false, значит записи с таким ID нет в базе — возвращаем 404 Not Found
        if (!DAO.Instance.UnitsMeasure.Update(unit))
            return NotFound(new { error = $"Единица измерения с ID {id} не найдена." });

        // NoContent() возвращает HTTP 204 No Content («обновлено успешно, тело ответа не требуется»)
        return NoContent();
    }

    // DELETE /api/UnitsMeasure/5 — удаляет единицу измерения по ID
    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        // Если Delete вернул false, запись не найдена — возвращаем 404 Not Found
        if (!DAO.Instance.UnitsMeasure.Delete(id))
            return NotFound(new { error = $"Единица измерения с ID {id} не найдена." });

        // Возвращаем HTTP 204 No Content при успешном удалении
        return NoContent();
    }
}

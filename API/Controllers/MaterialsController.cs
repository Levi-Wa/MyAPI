// Подключаем атрибуты и классы ASP.NET Core MVC (ControllerBase, ActionResult, HttpGet/Post/Put/Delete и др.)
using Microsoft.AspNetCore.Mvc;
// Подключаем Singleton DAO, через который контроллер получает доступ к активной БД (IDatabase)
using MyAPP.API.Singletons;
// Подключаем модель сущности Materials из проекта Common
using MyAPP.Common.DB.Entity;

// Пространство имён для всех API-контроллеров
namespace MyAPP.API.Controllers;

// [ApiController] включает автоматическую валидацию и привязку параметров.
// Базовый адрес контроллера: /api/Materials.
[ApiController]
[Route("api/[controller]")]
public class MaterialsController : ControllerBase
{
    // GET /api/Materials — возвращает все материалы из справочника
    [HttpGet]
    public ActionResult<List<Materials>> GetAll()
    {
        return Ok(DAO.Instance.Materials.GetAll());
    }

    // GET /api/Materials/5 — возвращает один материал по catalog_id
    [HttpGet("{id:int}")]
    public ActionResult<Materials> GetById(int id)
    {
        var item = DAO.Instance.Materials.GetById(id);
        if (item is null)
            return NotFound(new { error = $"Материал с ID {id} не найден." });

        return Ok(item);
    }

    // GET /api/Materials/by-name?name=Сталь — кастомный поиск материалов по названию
    [HttpGet("by-name")]
    public ActionResult<List<Materials>> GetByName([FromQuery] string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { error = "Параметр name не может быть пустым." });

        return Ok(DAO.Instance.Materials.GetByName(name));
    }

    // GET /api/Materials/by-unit/1 — кастомная выборка материалов с указанной единицей измерения (unitId)
    [HttpGet("by-unit/{unitId:int}")]
    public ActionResult<List<Materials>> GetByUnitId(int unitId)
    {
        return Ok(DAO.Instance.Materials.GetByUnitId(unitId));
    }

    // GET /api/Materials/5/stock-norm — кастомное получение нормы запаса для указанного материала
    [HttpGet("{id:int}/stock-norm")]
    public ActionResult<decimal> GetStockNorm(int id)
    {
        // Сначала проверяем, существует ли сам материал, чтобы вернуть 404 для несуществующего ID
        if (DAO.Instance.Materials.GetById(id) is null)
            return NotFound(new { error = $"Материал с ID {id} не найден." });

        return Ok(DAO.Instance.Materials.GetStockNorm(id));
    }

    // POST /api/Materials — добавляет новый материал из JSON-тела запроса
    [HttpPost]
    public IActionResult Add([FromBody] Materials material)
    {
        DAO.Instance.Materials.Add(material);
        return Created(string.Empty, material);
    }

    // PUT /api/Materials/5 — обновляет материал по catalog_id
    [HttpPut("{id:int}")]
    public IActionResult Update(int id, [FromBody] Materials material)
    {
        if (id <= 0)
            return BadRequest(new { error = "ID должен быть больше 0." });

        // Берём ID из URL, чтобы гарантировать обновление нужной строки
        material.CatalogId = (uint)id;

        if (!DAO.Instance.Materials.Update(material))
            return NotFound(new { error = $"Материал с ID {id} не найден." });

        return NoContent();
    }

    // DELETE /api/Materials/5 — удаляет материал по catalog_id
    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        if (!DAO.Instance.Materials.Delete(id))
            return NotFound(new { error = $"Материал с ID {id} не найден." });

        return NoContent();
    }
}

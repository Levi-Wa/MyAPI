using MyAPP.Common.DB.Entity;

namespace MyAPP.Common.DB.IDBUnits;

// Интерфейс (контракт без реализации) для операций со справочником единиц измерения.
// Реализуется классами UnitsMeasureTable в драйверах MariaDB и SQLite.
public interface IUnitsMeasure
{
    // Базовые CRUD-операции над единицами измерения
    public bool Add(UnitsMeasure unit);
    public UnitsMeasure? GetById(int unitId); // '?' — может вернуть null, если запись не найдена
    public List<UnitsMeasure> GetAll();
    public bool Update(UnitsMeasure unit);
    public bool Delete(int unitId);

    // Поиск одной единицы измерения по названию (или null, если не найдена)
    public UnitsMeasure? GetByName(string name);
}

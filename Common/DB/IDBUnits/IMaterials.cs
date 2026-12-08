using MyAPP.Common.DB.Entity;

namespace MyAPP.Common.DB.IDBUnits;

// Интерфейс (контракт без реализации) для операций со справочником материалов.
// Реализуется классами MaterialsTable в драйверах MariaDB и SQLite.
public interface IMaterials
{
    // Базовые CRUD-операции (в интерфейсе члены по умолчанию публичные, поэтому слово public можно как писать, так и опускать)
    public bool Add(Materials material);
    public Materials? GetById(int catalogId); // '?' — может вернуть null, если материал не найден
    public List<Materials> GetAll();
    public bool Update(Materials material);
    public bool Delete(int catalogId);

    // Поиск по наименованию, по единице измерения и получение нормы запаса
    List<Materials> GetByName(string name);
    List<Materials> GetByUnitId(int unitId);
    decimal GetStockNorm(int catalogId);
}

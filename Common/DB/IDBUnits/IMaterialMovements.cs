using MyAPP.Common.DB.Entity;

namespace MyAPP.Common.DB.IDBUnits;

// Интерфейс (контракт без реализации) для операций с таблицей движения материалов (приход и расход).
// Реализуется классами MaterialMovementsTable в драйверах MariaDB и SQLite.
public interface IMaterialMovements
{
    // Базовые CRUD-операции над строками движения материалов
    public bool Add(MaterialMovements movement);
    public MaterialMovements? GetById(int recordId); // '?' — может вернуть null, если запись не найдена
    public List<MaterialMovements> GetAll();
    public bool Update(MaterialMovements movement);
    public bool Delete(int recordId);

    // Выборка движений по конкретному документу или по материалу в каталоге
    public List<MaterialMovements> GetByDocument(int documentId);
    public List<MaterialMovements> GetByCatalog(string catalogId);

    // Агрегированные расчёты: текущий остаток, суммарный приход и суммарный расход за период
    public decimal GetBalance(string catalogId);
    public decimal GetTotalIncome(string catalogId, DateTime from, DateTime to);
    public decimal GetTotalExpense(string catalogId, DateTime from, DateTime to);
}

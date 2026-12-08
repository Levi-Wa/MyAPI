using MyAPP.Common.DB.Entity;

namespace MyAPP.Common.DB.IDBUnits;

// Интерфейс (контракт без реализации) для операций с таблицей контрагентов.
// Конкретную логику реализуют классы CounterpartiesTable в проектах MariaDB и SQLite.
public interface ICounterparties
{
    // Базовые CRUD-операции (Create, Read, Update, Delete)
    public bool Add(Counterparties counterparty);
    public Counterparties? GetById(int counterpartyId); // '?' — может вернуть null, если запись не найдена
    public List<Counterparties> GetAll();
    public bool Update(Counterparties counterparty);
    public bool Delete(int counterpartyId);
    
    // Дополнительные методы поиска контрагентов по типу и названию
    public List<Counterparties> GetByType(string type);
    public List<Counterparties> GetByName(string name);
}

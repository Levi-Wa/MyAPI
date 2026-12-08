using MyAPP.Common.DB.Entity;
using MyAPP.Common.DB.IDBUnits;

namespace MyAPP.Drivers.SQLite.Tables;

// Реализация работы с таблицей контрагентов (counterparties) для SQLite через интерфейс ICounterparties
public class CounterpartiesTable : ICounterparties
{
    // SQL-скрипт создания таблицы в синтаксисе SQLite (INTEGER PRIMARY KEY AUTOINCREMENT, TEXT вместо VARCHAR)
    internal const string CreateSql = """
        CREATE TABLE IF NOT EXISTS counterparties (
            counterparty_id INTEGER PRIMARY KEY AUTOINCREMENT,
            name TEXT NOT NULL,
            type TEXT NOT NULL
        );
        """;

    // Исполнитель SQL-запросов для сущностей типа Counterparties
    private readonly SqliteExecutor<Counterparties> _executor;

    // Конструктор получает готовый _executor (передаётся из SqliteDatabase)
    public CounterpartiesTable(SqliteExecutor<Counterparties> executor)
    {
        _executor = executor ?? throw new ArgumentNullException(nameof(executor));
    }

    // Методы интерфейса ICounterparties: пока стоят заглушки (NotImplementedException означает «метод ещё не реализован»)
    public bool Add(Counterparties counterparty) => throw new NotImplementedException();
    public Counterparties? GetById(int counterpartyId) => throw new NotImplementedException();
    public List<Counterparties> GetAll() => throw new NotImplementedException();
    public bool Update(Counterparties counterparty) => throw new NotImplementedException();
    public bool Delete(int counterpartyId) => throw new NotImplementedException();
    public List<Counterparties> GetByType(string type) => throw new NotImplementedException();
    public List<Counterparties> GetByName(string name) => throw new NotImplementedException();
}

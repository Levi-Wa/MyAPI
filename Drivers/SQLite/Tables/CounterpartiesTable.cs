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

    // Методы интерфейса ICounterparties: пока стоят заглушки (далее будут вызывать DAO.Instance; NotImplementedException означает «метод ещё не реализован»)
    public bool Add(Counterparties counterparty) => throw new NotImplementedException();
    public Counterparties? GetById(int counterpartyId) => throw new NotImplementedException();
    public List<Counterparties> GetAll() => throw new NotImplementedException();
    public bool Update(Counterparties counterparty) => throw new NotImplementedException();
    public bool Delete(int counterpartyId) => throw new NotImplementedException();
    public List<Counterparties> GetByType(string type) => throw new NotImplementedException();
    public List<Counterparties> GetByName(string name) => throw new NotImplementedException();
}

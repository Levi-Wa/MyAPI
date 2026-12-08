namespace MyAPP.Common.DB.IDBUnits;

// Главный интерфейс контекста базы данных («контракт» для драйверов MariaDB и SQLite).
// Наследует IDisposable — стандартный интерфейс C# для корректного освобождения неуправляемых ресурсов (метод Dispose).
// Позволяет основному коду (API) работать с любой БД через единый тип IDatabase, не зная деталей конкретной СУБД.
public interface IDatabase : IDisposable
{
    // Свойства только для чтения (get) — предоставляют доступ к операциям над каждой таблицей через её интерфейс
    ICounterparties Counterparties { get; }
    IDocuments Documents { get; }
    IMaterialMovements MaterialMovements { get; }
    IMaterials Materials { get; }
    IUnitsMeasure UnitsMeasure { get; }

    // Проверка доступности подключения к базе данных (возвращает true, если БД отвечает)
    bool TestConnection();

    // Инициализация структуры таблиц базы данных (создаёт таблицы при старте, если их ещё нет)
    void Initialize();

    // Освобождение ресурсов и ожидание завершения активных операций перед остановкой приложения
    void Release();
}

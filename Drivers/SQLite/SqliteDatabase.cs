using System.Data;
using Microsoft.Data.Sqlite;
using MyAPP.Common.DB.Entity;
using MyAPP.Common.DB.IDBUnits;
using MyAPP.Drivers.SQLite.Tables;

namespace MyAPP.Drivers.SQLite;

// Главный класс работы с БД SQLite (реализует общий интерфейс IDatabase из проекта Common).
// Хранит строку подключения к файлу БД и единый Mutex для последовательного выполнения всех операций (SQLite плохо переносит одновременную запись из разных потоков).
public class SqliteDatabase : IDatabase
{
    // Строка подключения, например "Data Source=warehouse.db" (readonly — задаётся только в конструкторе)
    private readonly string _connectionString;
    // Общий мьютекс на всю БД SQLite: гарантирует, что в один момент времени с файлом БД работает только один поток
    private readonly Mutex _mutex = new(false);
    // Флаг освобождения (0 — работает, 1 — закрывается) и счётчик активных операций для безопасного завершения
    private int _released;
    private int _activeOperations;

    // Свойства только для чтения (get) — предоставляют таблицы через единые интерфейсы из Common
    public IUnitsMeasure UnitsMeasure { get; }
    public ICounterparties Counterparties { get; }
    public IMaterials Materials { get; }
    public IDocuments Documents { get; }
    public IMaterialMovements MaterialMovements { get; }

    // Конструктор со значением по умолчанию: если строку не передали, используется файл "warehouse.db"
    public SqliteDatabase(string connectionString = "Data Source=warehouse.db")
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("Строка подключения SQLite не может быть пустой.", nameof(connectionString));

        _connectionString = connectionString;

        // Каждая таблица получает свой SqliteExecutor<ТипСущности> с общими строкой подключения, мьютексом и методами учёта операций
        UnitsMeasure = new UnitsMeasureTable(new SqliteExecutor<UnitsMeasure>(_connectionString, _mutex, BeginOperation, EndOperation));
        Counterparties = new CounterpartiesTable(new SqliteExecutor<Counterparties>(_connectionString, _mutex, BeginOperation, EndOperation));
        Materials = new MaterialsTable(new SqliteExecutor<Materials>(_connectionString, _mutex, BeginOperation, EndOperation));
        Documents = new DocumentsTable(new SqliteExecutor<Documents>(_connectionString, _mutex, BeginOperation, EndOperation));
        MaterialMovements = new MaterialMovementsTable(new SqliteExecutor<MaterialMovements>(_connectionString, _mutex, BeginOperation, EndOperation));
    }

    // Проверяет доступность файла SQLite (под мьютексом открывает соединение и возвращает true, если оно открылось)
    public bool TestConnection()
    {
        BeginOperation();
        try
        {
            _mutex.WaitOne();
            try
            {
                using var connection = new SqliteConnection(_connectionString);
                connection.Open();
                return connection.State == ConnectionState.Open;
            }
            catch
            {
                return false;
            }
            finally
            {
                _mutex.ReleaseMutex();
            }
        }
        finally
        {
            EndOperation();
        }
    }

    // Инициализирует БД SQLite: включает важные настройки PRAGMA и создаёт таблицы при первом запуске
    public void Initialize()
    {
        // Порядок создания учитывает зависимости внешних ключей
        string[] createScripts =
        [
            UnitsMeasureTable.CreateSql,
            CounterpartiesTable.CreateSql,
            MaterialsTable.CreateSql,
            DocumentsTable.CreateSql,
            MaterialMovementsTable.CreateSql
        ];

        BeginOperation();
        try
        {
            _mutex.WaitOne();
            try
            {
                using var connection = new SqliteConnection(_connectionString);
                connection.Open();

                // Включаем проверку внешних ключей (foreign_keys), режим журнала WAL (для более надёжной работы) и ожидание блокировки до 5000 мс
                using (var pragma = connection.CreateCommand())
                {
                    pragma.CommandText = "PRAGMA foreign_keys = ON; PRAGMA journal_mode = WAL; PRAGMA busy_timeout = 5000;";
                    pragma.ExecuteNonQuery();
                }

                foreach (var sql in createScripts)
                {
                    using var command = connection.CreateCommand();
                    command.CommandText = sql;
                    command.ExecuteNonQuery();
                }
            }
            finally
            {
                _mutex.ReleaseMutex();
            }
        }
        finally
        {
            EndOperation();
        }
    }

    // Потокобезопасно регистрирует начало операции (если БД уже закрыта, выбрасывает ObjectDisposedException)
    internal void BeginOperation()
    {
        Interlocked.Increment(ref _activeOperations);
        if (Volatile.Read(ref _released) != 0)
        {
            Interlocked.Decrement(ref _activeOperations);
            throw new ObjectDisposedException(nameof(SqliteDatabase));
        }
    }

    // Потокобезопасно регистрирует завершение операции
    internal void EndOperation()
    {
        Interlocked.Decrement(ref _activeOperations);
    }

    // Освобождает ресурсы при завершении работы приложения: ждёт окончания активных запросов и уничтожает _mutex
    public void Release()
    {
        if (Interlocked.Exchange(ref _released, 1) != 0)
            return;

        SpinWait.SpinUntil(() => Volatile.Read(ref _activeOperations) == 0);
        _mutex.Dispose();
    }

    // Стандартный метод IDisposable (вызывает Release)
    public void Dispose()
    {
        Release();
    }
}

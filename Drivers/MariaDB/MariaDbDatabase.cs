using System.Data;
using MySqlConnector;
using MyAPP.Common.DB.Entity;
using MyAPP.Common.DB.IDBUnits;
using MyAPP.Drivers.MariaDB.Tables;

namespace MyAPP.Drivers.MariaDB;


// Главный класс работы с БД MariaDB (реализует общий интерфейс IDatabase из проекта Common).
// Выступает «контекстом» базы: хранит эталонное подключение, создаёт объекты таблиц и управляет жизненным циклом ресурсов.
public class MariaDbDatabase : IDatabase
{
    // эталонное подключение (readonly — ссылку нельзя перезаписать после конструктора); используется для .Clone() при каждом запросе
    private readonly MySqlConnection _prototypeConnection;
    // Флаг освобождения ресурсов (0 — активно, 1 — уже вызван Release/Dispose; int нужен для потокобезопасного Interlocked)
    private int _released;
    // Счётчик выполняемых прямо сейчас операций с БД, чтобы при закрытии дождаться их завершения
    private int _activeOperations;

    // Свойства только для чтения (get) — доступ к таблицам через общие интерфейсы (код вне драйвера не зависит от MariaDB)
    public IUnitsMeasure UnitsMeasure { get; }
    public ICounterparties Counterparties { get; }
    public IMaterials Materials { get; }
    public IDocuments Documents { get; }
    public IMaterialMovements MaterialMovements { get; }

    // Конструктор: принимает строку подключения, проверяет её на пустоту и инициализирует все таблицы общим исполнителем запросов
    public MariaDbDatabase(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("Строка подключения MariaDB не может быть пустой.", nameof(connectionString));

        _prototypeConnection = new MySqlConnection(connectionString);

        // Каждая таблица получает свой экземпляр MariaDbExecutor<ТипСущности> и ссылки на методы учёта активных операций
        UnitsMeasure = new UnitsMeasureTable(new MariaDbExecutor<UnitsMeasure>(_prototypeConnection, BeginOperation, EndOperation));
        Counterparties = new CounterpartiesTable(new MariaDbExecutor<Counterparties>(_prototypeConnection, BeginOperation, EndOperation));
        Materials = new MaterialsTable(new MariaDbExecutor<Materials>(_prototypeConnection, BeginOperation, EndOperation));
        Documents = new DocumentsTable(new MariaDbExecutor<Documents>(_prototypeConnection, BeginOperation, EndOperation));
        MaterialMovements = new MaterialMovementsTable(new MariaDbExecutor<MaterialMovements>(_prototypeConnection, BeginOperation, EndOperation));
    }

    // Проверяет, удаётся ли открыть соединение с MariaDB (возвращает true при успехе или false при любой ошибке)
    public bool TestConnection()
    {
        BeginOperation();
        try
        {
            using var connection = _prototypeConnection.Clone();
            connection.Open();
            return connection.State == ConnectionState.Open;
        }
        catch
        {
            return false;
        }
        finally
        {
            EndOperation();
        }
    }

    // Создаёт таблицы в БД, если они ещё не существуют (вызывается при старте приложения)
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
            using var connection = _prototypeConnection.Clone();
            connection.Open();

            foreach (var sql in createScripts)
            {
                using var command = connection.CreateCommand();
                command.CommandText = sql;
                command.ExecuteNonQuery();
            }
        }
        finally
        {
            EndOperation();
        }
    }

    // Фиксирует начало операции с БД: увеличивает счётчик потокобезопасно и проверяет, не закрыт ли уже контекст БД
    internal void BeginOperation()
    {
        Interlocked.Increment(ref _activeOperations);
        if (Volatile.Read(ref _released) != 0)
        {
            Interlocked.Decrement(ref _activeOperations);
            throw new ObjectDisposedException(nameof(MariaDbDatabase));
        }
    }

    // Фиксирует завершение операции с БД (уменьшает счётчик активных запросов)
    internal void EndOperation()
    {
        Interlocked.Decrement(ref _activeOperations);
    }

    // Безопасно освобождает ресурсы при остановке приложения: ждёт завершения текущих операций и удаляет эталонное соединение
    public void Release()
    {
        // Interlocked.Exchange атомарно меняет _released на 1 и возвращает старое значение; если уже было != 0, выходим (защита от повторного вызова)
        if (Interlocked.Exchange(ref _released, 1) != 0)
            return;

        // Активно ждём, пока все запущенные операции не вызовут EndOperation() и счётчик не обнулится
        SpinWait.SpinUntil(() => Volatile.Read(ref _activeOperations) == 0);
        _prototypeConnection.Dispose();
    }

    // Стандартный метод интерфейса IDisposable (делегирует освобождение в Release)
    public void Dispose()
    {
        Release();
    }
}

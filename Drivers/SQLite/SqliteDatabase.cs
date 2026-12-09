using System.Data;
using Microsoft.Data.Sqlite;
using MyAPP.Common.DB.IDBUnits;
using MyAPP.Drivers.SQLite.Tables;

// Пространство имён (логический «адрес» кода), отделяющее драйвер SQLite от драйвера MariaDB
namespace MyAPP.Drivers.SQLite;

// Главный класс работы с БД SQLite.
// Program.cs поэтому  может работать с ним так же, как с MariaDbDatabase, не зная деталей SQLite.
public class SqliteDatabase : IDatabase
{
    // Приватное поле хранения строки подключения, например "Data Source=warehouse.db".
    // 'readonly' запрещает перезаписывать это поле где-либо после завершения конструктора.
    // Сохраняется здесь, чтобы метод TestConnection() мог создать отдельное пробное подключение.
    private readonly string _connectionString;

    // Свойства доступа к таблицам БД (только для чтения, без 'set').
    // Стрелка '=>' — сокращённая запись блока 'get { return new ...Table(); }':
    // при каждом обращении (например, database.Materials) возвращается новый лёгкий объект таблицы,
    // который внутри себя работает через общий DAO.Instance. Тип свойства — интерфейс (IMaterials и др.), а не сам класс таблицы.
    public IUnitsMeasure UnitsMeasure => new UnitsMeasureTable();
    public ICounterparties Counterparties => new CounterpartiesTable();
    public IMaterials Materials => new MaterialsTable();
    public IDocuments Documents => new DocumentsTable();
    public IMaterialMovements MaterialMovements => new MaterialMovementsTable();

    // Конструктор класса: вызывается автоматически при создании объекта через 'new SqliteDatabase(...)'.
    // '= "Data Source=warehouse.db"' — значение по умолчанию: если при вызове аргумент не передать, БД создастся в файле warehouse.db.
    public SqliteDatabase(string connectionString = "Data Source=warehouse.db")
    {
        // IsNullOrWhiteSpace проверяет, что строка не null, не пустая ""
        if (string.IsNullOrWhiteSpace(connectionString))
            // Выбрасываем исключение (останавливаем создание объекта с понятным сообщением);
            // nameof(connectionString) превращает имя переменной в строку "connectionString" (удобно при отладке)
            throw new ArgumentException("Строка подключения SQLite не может быть пустой.", nameof(connectionString));

        _connectionString = connectionString;
        // Вызываем статический метод Initialize класса DAO, чтобы создать единственный экземпляр DAO.Instance для всех таблиц SQLite
        DAO.Initialize(connectionString);
    }

    // TestConnection («проверить соединение») — проверяет, удаётся ли открыть файл SQLite.
    // Возвращает bool: true, если подключение открылось; false, если произошла любая ошибка.
    public bool TestConnection()
    {
        // try / catch перехватывает возможные ошибки (например, неверный путь к файлу или нет прав доступа), чтобы программа не упала
        try
        {
            // 'using var' создаёт пробное подключение и автоматически закрывает/удаляет его при выходе из блока try
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            // Сравниваем текущее состояние подключения (State) с константой ConnectionState.Open
            return connection.State == ConnectionState.Open;
        }
        catch
        {
            // При любом исключении возвращаем false вместо падения приложения
            return false;
        }
    }

    // Initialize («инициализировать») — подготавливает БД SQLite при старте приложения ('void' — метод ничего не возвращает).
    // Вызывается в Program.cs перед запуском веб-сервера: применяет настройки PRAGMA и создаёт таблицы через DAO.Instance.
    public void Initialize()
    {
        // string[] — массив строк (записан в компактном синтаксисе '[ ... ]').
        // Порядок создания таблиц важен из-за внешних ключей (FOREIGN KEY):
        // сначала справочники (units_measure, counterparties), затем зависящие от них materials и documents, и в конце material_movements.
        // Первая строка — специальные настройки SQLite (PRAGMA):
        //   foreign_keys = ON — включает проверку внешних ключей (по умолчанию в SQLite выключена);
        //   journal_mode = WAL — режим журнала Write-Ahead Logging для более быстрой и надёжной работы с файлом БД;
        //   busy_timeout = 5000 — ждать до 5000 мс (5 сек), если файл БД временно занят, вместо мгновенной ошибки.
        string[] createScripts =
        [
            "PRAGMA foreign_keys = ON; PRAGMA journal_mode = WAL; PRAGMA busy_timeout = 5000;",
            UnitsMeasureTable.CreateSql,
            CounterpartiesTable.CreateSql,
            MaterialsTable.CreateSql,
            DocumentsTable.CreateSql,
            MaterialMovementsTable.CreateSql
        ];

        // foreach перебирает все строки из массива createScripts по очереди (var сам выводит тип string)
        foreach (var sql in createScripts)
        {
            // Отправляем каждую SQL-команду на выполнение через единственный экземпляр DAO
            DAO.Instance.ExecuteNonQuery(sql);
        }
    }

    // Release («освободить») — метод, обязательный по контракту интерфейса IDatabase; вызывается при остановке приложения в Program.cs.
    // Оставлен пустым, так как DAO открывает и сразу закрывает соединение внутри каждого запроса (в try/finally) и не держит открытых подключений.
    public void Release()
    {
    }

    // Dispose («утилизировать») — метод стандартного интерфейса IDisposable (от которого унаследован IDatabase).
    // Нужен для работы с конструкцией 'using', в данном случае просто перенаправляет вызов в Release().
    public void Dispose()
    {
        Release();
    }
}

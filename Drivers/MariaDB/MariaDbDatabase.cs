using System.Data;
using MySqlConnector;
using MyAPP.Common.DB.IDBUnits;
using MyAPP.Drivers.MariaDB.Tables;

// Пространство имён (логический «адрес» кода), отделяющее драйвер MariaDB от драйвера SQLite
namespace MyAPP.Drivers.MariaDB;

// Главный класс работы с БД MariaDB.
// Program.cs поэтому может работать с ним так же, как с SqliteDatabase, не зная деталей MariaDB.
public class MariaDbDatabase : IDatabase
{
    // Приватное поле хранения строки подключения (сервер, имя БД, логин, пароль).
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

    // Конструктор класса: вызывается автоматически при создании объекта через 'new MariaDbDatabase(connectionString)'.
    // В отличие от SQLite, значение по умолчанию здесь не задано — строку подключения обязательно нужно передать из appsettings.json.
    public MariaDbDatabase(string connectionString)
    {
        // IsNullOrWhiteSpace проверяет, что строка не null, не пустая "" и не состоит из одних пробелов
        if (string.IsNullOrWhiteSpace(connectionString))
            // Выбрасываем исключение (останавливаем создание объекта с понятным сообщением);
            // nameof(connectionString) превращает имя переменной в строку "connectionString" (удобно при отладке)
            throw new ArgumentException("Строка подключения MariaDB не может быть пустой.", nameof(connectionString));

        _connectionString = connectionString;
        // Вызываем статический метод Initialize класса DAO, чтобы создать единственный экземпляр DAO.Instance для всех таблиц MariaDB
        DAO.Initialize(connectionString);
    }

    // TestConnection («проверить соединение») — проверяет, удаётся ли подключиться к серверу MariaDB.
    // Возвращает bool: true, если подключение открылось; false, если сервер недоступен или данные неверны.
    public bool TestConnection()
    {
        // try / catch перехватывает любые сетевые/авторизационные ошибки, чтобы проверка вернула false, а не обрушила программу
        try
        {
            // 'using var' создаёт пробное подключение и автоматически закрывает/удаляет его при выходе из блока try
            using var connection = new MySqlConnection(_connectionString);
            connection.Open();
            // Сравниваем текущее состояние подключения (State) с константой ConnectionState.Open
            return connection.State == ConnectionState.Open;
        }
        catch
        {
            // При любом исключении возвращаем false
            return false;
        }
    }

    // Initialize («инициализировать») — подготавливает БД MariaDB при старте приложения ('void' — метод ничего не возвращает).
    // Вызывается в Program.cs перед запуском веб-сервера и создаёт таблицы через DAO.Instance, если их ещё нет.
    public void Initialize()
    {
        // string[] — массив строк (записан в компактном синтаксисе '[ ... ]').
        // Порядок создания таблиц важен из-за внешних ключей (FOREIGN KEY):
        // сначала справочники (units_measure, counterparties), затем зависящие от них materials и documents, и в конце material_movements.
        string[] createScripts =
        [
            UnitsMeasureTable.CreateSql,
            CounterpartiesTable.CreateSql,
            MaterialsTable.CreateSql,
            DocumentsTable.CreateSql,
            MaterialMovementsTable.CreateSql
        ];

        // foreach перебирает все строки из массива createScripts по очереди (var сам выводит тип string)
        foreach (var sql in createScripts)
        {
            // Отправляем каждый CREATE TABLE-скрипт на выполнение через единственный экземпляр DAO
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

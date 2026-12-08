using Microsoft.Data.Sqlite;

namespace MyAPP.Drivers.SQLite;

// Универсальный исполнитель SQL-запросов к SQLite для конкретной сущности типа T (например, Materials или Documents).
// Все операции последовательно синхронизируются общим Mutex, чтобы потоки не конфликтовали при доступе к файлу БД.
public class SqliteExecutor<T>
{
    private readonly string _connectionString;
    private readonly Mutex _mutex;
    // Необязательные колбэки (Action?) для уведомления SqliteDatabase о начале и завершении каждого запроса
    private readonly Action? _beginOperation;
    private readonly Action? _endOperation;

    // Публичный конструктор без колбэков жизненного цикла (вызывает internal-конструктор с null)
    public SqliteExecutor(string connectionString, Mutex mutex)
        : this(connectionString, mutex, null, null)
    {
    }

    // Основной внутренний конструктор, принимающий строку подключения, общий мьютекс и методы BeginOperation/EndOperation
    internal SqliteExecutor(
        string connectionString,
        Mutex mutex,
        Action? beginOperation,
        Action? endOperation)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("Строка подключения SQLite не может быть пустой.", nameof(connectionString));

        _connectionString = connectionString;
        _mutex = mutex ?? throw new ArgumentNullException(nameof(mutex));
        _beginOperation = beginOperation;
        _endOperation = endOperation;
    }

    // Выполняет SELECT и возвращает список объектов типа T; mapper преобразует строку SqliteDataReader в объект T
    public List<T> ExecuteReadList(
        string sql,
        Func<SqliteDataReader, T> mapper,
        List<SqliteParameter>? parameters = null)
    {
        ArgumentNullException.ThrowIfNull(mapper);

        var result = new List<T>();

        _beginOperation?.Invoke();
        try
        {
            _mutex.WaitOne();
            try
            {
                using var connection = OpenConnection();
                using var command = CreateCommand(connection, sql, parameters);
                using var reader = command.ExecuteReader();

                while (reader.Read())
                {
                    result.Add(mapper(reader));
                }

                return result;
            }
            finally
            {
                _mutex.ReleaseMutex();
            }
        }
        finally
        {
            _endOperation?.Invoke();
        }
    }

    // Выполняет SELECT и возвращает первую найденную запись типа T или null (default), если строка не найдена
    public T? ExecuteReadSingle(
        string sql,
        Func<SqliteDataReader, T> mapper,
        List<SqliteParameter>? parameters = null)
    {
        ArgumentNullException.ThrowIfNull(mapper);

        _beginOperation?.Invoke();
        try
        {
            _mutex.WaitOne();
            try
            {
                using var connection = OpenConnection();
                using var command = CreateCommand(connection, sql, parameters);
                using var reader = command.ExecuteReader();

                if (reader.Read())
                {
                    return mapper(reader);
                }

                return default;
            }
            finally
            {
                _mutex.ReleaseMutex();
            }
        }
        finally
        {
            _endOperation?.Invoke();
        }
    }

    // Выполняет INSERT / UPDATE / DELETE и возвращает число изменённых строк
    public int ExecuteWrite(string sql, List<SqliteParameter>? parameters = null)
    {
        _beginOperation?.Invoke();
        try
        {
            _mutex.WaitOne();
            try
            {
                using var connection = OpenConnection();
                using var command = CreateCommand(connection, sql, parameters);
                return command.ExecuteNonQuery();
            }
            finally
            {
                _mutex.ReleaseMutex();
            }
        }
        finally
        {
            _endOperation?.Invoke();
        }
    }

    // Выполняет скалярный запрос (одно значение, например COUNT(*) или SUM) и преобразует ответ (object?) в TResult через converter
    public TResult ExecuteScalar<TResult>(
        string sql,
        Func<object?, TResult> converter,
        List<SqliteParameter>? parameters = null)
    {
        ArgumentNullException.ThrowIfNull(converter);

        _beginOperation?.Invoke();
        try
        {
            _mutex.WaitOne();
            try
            {
                using var connection = OpenConnection();
                using var command = CreateCommand(connection, sql, parameters);
                return converter(command.ExecuteScalar());
            }
            finally
            {
                _mutex.ReleaseMutex();
            }
        }
        finally
        {
            _endOperation?.Invoke();
        }
    }

    // Открывает новое подключение к файлу SQLite и включает внешние ключи + таймаут ожидания блокировки на уровне этого подключения
    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        try
        {
            connection.Open();

            using var pragma = connection.CreateCommand();
            pragma.CommandText = "PRAGMA foreign_keys = ON; PRAGMA busy_timeout = 5000;";
            pragma.ExecuteNonQuery();

            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    // Создаёт SqliteCommand с текстом SQL и параметрами; null в C# заменяет на DBNull.Value (SQL NULL)
    private static SqliteCommand CreateCommand(
        SqliteConnection connection,
        string sql,
        List<SqliteParameter>? parameters)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;

        if (parameters != null)
        {
            foreach (var parameter in parameters)
            {
                if (parameter.Value is null)
                {
                    parameter.Value = DBNull.Value;
                }
                command.Parameters.Add(parameter);
            }
        }

        return command;
    }
}

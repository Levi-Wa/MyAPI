using MySqlConnector;

namespace MyAPP.Drivers.MariaDB;

// Универсальный исполнитель SQL-запросов к MariaDB для конкретной сущности T (например, Materials или Documents).
// Для каждой операции клонирует эталонное соединение (без Mutex, так как пул соединений MySqlConnector допускает параллельную работу).
public class MariaDbExecutor<T>
{
    // Эталонное подключение, от которого через .Clone() создаются изолированные подключения под каждый запрос
    private readonly MySqlConnection _prototypeConnection;
    // Необязательные делегаты (ссылки на методы без параметров и возврата — Action?) для учёта начала/окончания операции в MariaDbDatabase
    private readonly Action? _beginOperation;
    private readonly Action? _endOperation;

    // Публичный конструктор без колбэков жизненного цикла (передаёт null в основной internal-конструктор через ': this(...)')
    public MariaDbExecutor(MySqlConnection prototypeConnection)
        : this(prototypeConnection, null, null)
    {
    }

    // Внутренний конструктор (internal — доступен только внутри сборки MariaDB), принимающий ещё и BeginOperation/EndOperation
    internal MariaDbExecutor(
        MySqlConnection prototypeConnection,
        Action? beginOperation,
        Action? endOperation)
    {
        // Оператор '??' возвращает левую часть, если она не null; иначе срабатывает правая часть (выброс ошибки)
        _prototypeConnection = prototypeConnection ?? throw new ArgumentNullException(nameof(prototypeConnection));
        _beginOperation = beginOperation;
        _endOperation = endOperation;
    }

    // Выполняет SELECT и возвращает список объектов типа T; mapper преобразует строку MySqlDataReader в объект T
    public List<T> ExecuteReadList(
        string sql,
        Func<MySqlDataReader, T> mapper,
        List<MySqlParameter>? parameters = null)
    {
        ArgumentNullException.ThrowIfNull(mapper);

        var result = new List<T>();

        // '?.' — безопасный вызов: если _beginOperation равен null, ничего не делается; иначе вызывается метод
        _beginOperation?.Invoke();
        try
        {
            // 'using var' автоматически освободит соединение, команду и reader при выходе из блока try
            using var connection = OpenClonedConnection();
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
            _endOperation?.Invoke();
        }
    }

    // Выполняет SELECT и возвращает первую найденную запись типа T или значение по умолчанию (default, т.е. null для классов)
    public T? ExecuteReadSingle(
        string sql,
        Func<MySqlDataReader, T> mapper,
        List<MySqlParameter>? parameters = null)
    {
        ArgumentNullException.ThrowIfNull(mapper);

        // '?.' — безопасный вызов: если _beginOperation равен null, ничего не делается; иначе вызывается метод
        _beginOperation?.Invoke();
        try
        {
            // 'using var' автоматически освободит соединение, команду и reader при выходе из блока try
            using var connection = OpenClonedConnection();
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
            _endOperation?.Invoke();
        }
    }

    // Выполняет INSERT / UPDATE / DELETE и возвращает количество затронутых строк (int)
    public int ExecuteWrite(string sql, List<MySqlParameter>? parameters = null)
    {
        // '?.' — безопасный вызов: если _beginOperation равен null, ничего не делается; иначе вызывается метод
        _beginOperation?.Invoke();
        try
        {
            // 'using var' автоматически освободит соединение, команду и reader при выходе из блока try
            using var connection = OpenClonedConnection();
            using var command = CreateCommand(connection, sql, parameters);
            return command.ExecuteNonQuery();
        }
        finally
        {
            _endOperation?.Invoke();
        }
    }

    // Выполняет скалярный запрос (например, COUNT(*), SUM(...)) и преобразует одиночное значение (object?) в TResult через функцию converter
    public TResult ExecuteScalar<TResult>(
        string sql,
        Func<object?, TResult> converter,
        List<MySqlParameter>? parameters = null)
    {
        ArgumentNullException.ThrowIfNull(converter);

        // '?.' — безопасный вызов: если _beginOperation равен null, ничего не делается; иначе вызывается метод
        _beginOperation?.Invoke();
        try
        {
            // 'using var' автоматически освободит соединение, команду и reader при выходе из блока try
            using var connection = OpenClonedConnection();
            using var command = CreateCommand(connection, sql, parameters);
            return converter(command.ExecuteScalar());
        }
        finally
        {
            _endOperation?.Invoke();
        }
    }

    // Клонирует эталонное подключение и открывает его; при ошибке сразу освобождает клон, чтобы не было утечки соединений
    private MySqlConnection OpenClonedConnection()
    {
        var connection = _prototypeConnection.Clone();
        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    // Создаёт MySqlCommand с текстом SQL и параметрами; значения null в C# заменяет на DBNull.Value (SQL NULL)
    private static MySqlCommand CreateCommand(
        MySqlConnection connection,
        string sql,
        List<MySqlParameter>? parameters)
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

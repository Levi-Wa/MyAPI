// Подключение библиотеки Microsoft.Data.Sqlite для работы с базой данных SQLite (файловая БД без отдельного сервера)
using Microsoft.Data.Sqlite;

// Пространство имён (логическая группа кода), разделяющее драйверы SQLite и MariaDB, чтобы классы с одинаковым именем DAO не конфликтовали
namespace MyAPP.Drivers.SQLite;

// DAO (Data Access Object — «объект доступа к данным»): обёртка для централизованного подключения к SQLite и выполнения SQL-запросов.
// Реализует паттерн «Одиночка» (Singleton) — в программе хранится один общий экземпляр через DAO.Instance.
// Примечание: в текущей версии проекта таблицы используют SqliteExecutor<T>, а этот класс пока не подключён и служит заготовкой/альтернативой.
public class DAO
{
    // Единственный экземпляр DAO на всё приложение (static — общий для всего класса; знак '?' означает, что до инициализации здесь может быть null)
    private static DAO? _Instance;
    // Объект подключения к базе SQLite (хранит строку подключения и состояние соединения с файлом БД)
    private SqliteConnection connection;
    // Мьютекс (взаимное исключение) — не даёт разным потокам одновременно использовать одно и то же поле connection
    private Mutex connectionMutex;

    // Точка первичной настройки: создаёт единственный экземпляр DAO с переданной строкой подключения (void — метод ничего не возвращает)
    public static void Initialize(string connectionString)
    {
        _Instance = new DAO(connectionString);
    }

    // Приватный конструктор: слово private запрещает вызывать 'new DAO(...)' извне, создать объект может только метод Initialize внутри класса
    private DAO(string connectionString)
    {
        connection = new SqliteConnection(connectionString);
        connectionMutex = new Mutex();
    }

    // Защищённое свойство (protected — видно внутри этого класса и в его наследниках). '=>' — короткая запись get, возвращающая DAO.Instance
    protected DAO Dao => DAO.Instance;

    // Публичная точка доступа к единственному экземпляру DAO (свойство только с get — чтение без возможности перезаписи извне)
    public static DAO Instance
    {
        get
        {
            // Если инициализация уже выполнена, возвращаем сохранённый экземпляр
            if (_Instance != null)
            {
                return _Instance;
            }
            else
            {
                // Иначе останавливаем выполнение с понятной ошибкой: сначала нужно вызвать DAO.Initialize(...)
                throw new Exception("Must be initialize first!");
            }
        }
    }

    // Вспомогательный метод для сборки SQL-команды из текста запроса (query) и необязательного списка параметров (parameters = null)
    private SqliteCommand GetCommand(string query, List<SqliteParameter>? parameters = null)
    {
        SqliteCommand cmd = connection.CreateCommand();
        cmd.CommandText = query;
        // Если параметры переданы, прикрепляем каждый к команде (это защищает от SQL-инъекций и корректно передаёт значения)
        if (parameters != null)
        {
            foreach (SqliteParameter p in parameters)
            {
                cmd.Parameters.Add(p);
            }
        }
        return cmd;
    }

    // Выполняет SQL-запрос SELECT и возвращает список объектов типа T (обобщённый тип <T> подставляется при вызове, например Materials)
    // mapper — переданная функция, которая берёт строку из SqliteDataReader и превращает её в готовый C#-объект типа T
    public List<T> ExecuteReader<T>(string query, Func<SqliteDataReader, T> mapper, List<SqliteParameter>? parameters = null)
    {
        // var — компилятор сам определяет тип переменной (здесь это List<T>)
        var result = new List<T>();
        SqliteCommand cmd = GetCommand(query, parameters);

        // Занимаем мьютекс: если другой поток уже выполняет запрос, текущий поток будет ждать своей очереди
        connectionMutex.WaitOne();
        try
        {
            connection.Open();
            // using автоматически закроет reader после выхода из блока и освободит ресурсы БД
            using (var reader = cmd.ExecuteReader())
            {
                // Читаем результат построчно, пока в ответе от БД есть записи
                while (reader.Read())
                {
                    result.Add(mapper(reader));
                }
            }
        }
        finally
        {
            // Блок finally выполняется всегда (даже при ошибке в try), чтобы соединение закрылось и мьютекс не остался заблокированным
            connection.Close();
            connectionMutex.ReleaseMutex();
        }

        return result;
    }

    // Выполняет SELECT и возвращает одну запись в виде объекта класса T или null, если ничего не найдено
    // Ограничение 'where T : class' требует, чтобы T был ссылочным типом (классом), иначе нельзя было бы вернуть null как 'T?'
    public T? ReadSingle<T>(string query, Func<SqliteDataReader, T> mapper, List<SqliteParameter>? parameters = null) where T : class
    {
        SqliteCommand cmd = GetCommand(query, parameters);

        connectionMutex.WaitOne();
        try
        {
            connection.Open();
            using (var reader = cmd.ExecuteReader())
            {
                // Берём только первую найденную строку (if вместо while) и сразу преобразуем её через mapper
                if (reader.Read())
                {
                    return mapper(reader);
                }
            }
        }
        finally
        {
            connection.Close();
            connectionMutex.ReleaseMutex();
        }

        // Если строк не найдено, возвращаем null
        return null;
    }

    // Перегрузка ReadSingle для скалярных запросов (например COUNT(*), SUM(...) и т.п.), возвращающих одно простое значение (число, дату и др.)
    // Ограничение 'where T : struct' — только значимые типы (int, decimal, DateTime); Nullable<T> (или T?) позволяет вернуть null, если БД вернула пустоту
    public Nullable<T> ReadSingle<T>(string query, List<SqliteParameter>? parameters = null) where T : struct
    {
        T? result = null;
        object? dbValue = null;
        SqliteCommand cmd = GetCommand(query, parameters);

        connectionMutex.WaitOne();
        try
        {
            connection.Open();
            // ExecuteScalar возвращает одно значение — первую колонку первой строки результата
            dbValue = cmd.ExecuteScalar();
        }
        finally
        {
            connection.Close();
            connectionMutex.ReleaseMutex();
        }

        // Проверяем, что вернулось реальное значение: не null в C# и не SQL-значение NULL (в ADO.NET оно представляется как DBNull.Value)
        if (dbValue != null && dbValue != DBNull.Value)
        {
            // Приводим полученное значение к нужному типу T (например, из Int64 в int или decimal)
            result = (T)Convert.ChangeType(dbValue, typeof(T));
        }
        return result;
    }

    // Выполняет SQL-команду, которая не возвращает строки данных (INSERT, UPDATE, DELETE, CREATE TABLE и т.д.)
    public void ExecuteNonQuery(string query, List<SqliteParameter>? parameters = null)
    {
        SqliteCommand cmd = GetCommand(query, parameters);
        connectionMutex.WaitOne();
        try
        {
            connection.Open();
            cmd.ExecuteNonQuery();
        }
        finally
        {
            connection.Close();
            connectionMutex.ReleaseMutex();
        }
    }
}

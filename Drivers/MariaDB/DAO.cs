// Подключение библиотеки MySqlConnector для работы с MariaDB/MySQL (классы подключения, команд, параметров и чтения данных)
using MySqlConnector;

// Пространство имён (логическая группа кода), разделяющее драйверы MariaDB и SQLite, чтобы классы с одинаковым именем DAO не конфликтовали
namespace MyAPP.Drivers.MariaDB;

// DAO (Data Access Object — «объект доступа к данным»): обёртка для централизованного подключения к MariaDB и выполнения SQL-запросов.
// Реализует паттерн «Одиночка» (Singleton) — в программе хранится один общий экземпляр через DAO.Instance.
// Примечание: в текущей версии проекта таблицы используют MariaDbExecutor<T>, а этот класс пока не подключён и служит заготовкой/альтернативой.
public class DAO
{
    // Единственный экземпляр DAO на всё приложение (static — общий для всего класса; знак '?' означает, что до инициализации здесь может быть null)
    private static DAO? _Instance;
    // Объект подключения к серверу MariaDB (хранит строку подключения и состояние соединения)
    private MySqlConnection connection;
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
        connection = new MySqlConnection(connectionString);
        connectionMutex = new Mutex();
    }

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

    // GetCommand («получить команду») — вспомогательный метод: собирает объект SQL-команды из строки запроса и параметров.
    // query («запрос») — текст SQL; parameters («параметры») — список значений вроде @id (знак '?' и '= null' делают его необязательным).
    private MySqlCommand GetCommand(string query, List<MySqlParameter>? parameters = null)
    {
        // CreateCommand («создать команду») — создаёт пустую команду, привязанную к текущему подключению
        MySqlCommand cmd = connection.CreateCommand();
        // CommandText («текст команды») — записываем сам SQL-запрос внутрь команды
        cmd.CommandText = query;
        // Если параметры переданы, прикрепляем каждый к команде (это защищает от SQL-инъекций и корректно передаёт значения)
        if (parameters != null)
        {
            foreach (MySqlParameter p in parameters)
            {
                cmd.Parameters.Add(p);
            }
        }
        return cmd;
    }

    // ExecuteReader («выполнить чтение таблицы») — название метода класса DAO (перекликается со встроенным cmd.ExecuteReader()).
    // Используется для SQL-запросов SELECT, когда в ответ приходит 0, 1 или много строк.
    // Что написано после <T>:
    //   1) string query — строка с SQL-запросом;
    //   2) Func<MySqlDataReader, T> mapper — «функция-маппер» (принимает строку из БД и возвращает готовый объект типа T, например Materials);
    //   3) List<MySqlParameter>? parameters = null — необязательный список параметров для SQL (по умолчанию равен null).
    public List<T> ExecuteReader<T>(string query, Func<MySqlDataReader, T> mapper, List<MySqlParameter>? parameters = null)
    {
        // var — компилятор сам определяет тип переменной (здесь это List<T>)
        var result = new List<T>();
        MySqlCommand cmd = GetCommand(query, parameters);

        // WaitOne («подождать один [сигнал]») — занимает мьютекс: если другой поток уже работает с БД, текущий поток ждёт своей очереди
        connectionMutex.WaitOne();
        try
        {
            connection.Open();
            // cmd.ExecuteReader() — встроенный метод драйвера БД: отправляет SELECT и возвращает «читателя» (MySqlDataReader) для построчного чтения.
            // using автоматически закроет reader после выхода из блока и освободит ресурсы БД.
            using (var reader = cmd.ExecuteReader())
            {
                // reader.Read() сдвигает курсор на следующую строку; возвращает true, пока строки ещё есть
                while (reader.Read())
                {
                    // Вызываем переданную функцию mapper, превращаем строку БД в объект T и добавляем в итоговый список
                    result.Add(mapper(reader));
                }
            }
        }
        finally
        {
            // Блок finally выполняется всегда (даже при ошибке в try), чтобы соединение закрылось и мьютекс не остался заблокированным.
            // ReleaseMutex («отпустить мьютекс») — освобождает очередь для следующего потока.
            connection.Close();
            connectionMutex.ReleaseMutex();
        }

        return result;
    }

    // ReadSingle («прочитать одну запись») — вариант для SELECT, когда нужна только ОДНА строка (например, поиск по ID), или null, если ничего нет.
    // В отличие от ExecuteReader возвращает не List<T>, а один объект 'T?'.
    // Ограничение 'where T : class' требует, чтобы T был классом (ссылочным типом), иначе нельзя было бы вернуть null как 'T?'.
    public T? ReadSingle<T>(string query, Func<MySqlDataReader, T> mapper, List<MySqlParameter>? parameters = null) where T : class
    {
        MySqlCommand cmd = GetCommand(query, parameters);

        connectionMutex.WaitOne();
        try
        {
            connection.Open();
            // Встроенный cmd.ExecuteReader() открывает поток строк ответа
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

    // ReadSingle (вторая перегрузка — с теми же именем, но другим набором параметров) для скалярных запросов.
    // «Скалярный» (Scalar) = одно одиночное значение (число, дата, сумма): например COUNT(*), SUM(income), MAX(id).
    // Ограничение 'where T : struct' — только значимые типы (int, decimal, DateTime); Nullable<T> (или T?) позволяет вернуть null, если БД вернула пустоту.
    public Nullable<T> ReadSingle<T>(string query, List<MySqlParameter>? parameters = null) where T : struct
    {
        T? result = null;
        object? dbValue = null;
        MySqlCommand cmd = GetCommand(query, parameters);

        connectionMutex.WaitOne();
        try
        {
            connection.Open();
            // cmd.ExecuteScalar() — встроенный метод драйвера БД: возвращает только ОДНО значение (первую ячейку первой строки результата), игнорируя остальное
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
            // Convert.ChangeType принудительно переводит полученное значение к ожидаемому типу T (например, из Int64 в int или decimal)
            result = (T)Convert.ChangeType(dbValue, typeof(T));
        }
        return result;
    }

    // ExecuteNonQuery («выполнить НЕ-выборку») — для SQL-команд, которые изменяют данные или структуру, а не возвращают таблицу строк:
    // INSERT (добавление), UPDATE (изменение), DELETE (удаление), CREATE TABLE (создание таблицы).
    public void ExecuteNonQuery(string query, List<MySqlParameter>? parameters = null)
    {
        MySqlCommand cmd = GetCommand(query, parameters);
        connectionMutex.WaitOne();
        try
        {
            connection.Open();
            // cmd.ExecuteNonQuery() — встроенный метод драйвера БД: просто выполняет SQL-команду без чтения строк ответа
            cmd.ExecuteNonQuery();
        }
        finally
        {
            connection.Close();
            connectionMutex.ReleaseMutex();
        }
    }
}

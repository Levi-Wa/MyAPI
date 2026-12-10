using MySqlConnector;
using MyAPP.Common.DB.Entity;
using MyAPP.Common.DB.IDBUnits;

namespace MyAPP.Drivers.MariaDB.Tables;

// Реализация работы с таблицей контрагентов (counterparties) для MariaDB через интерфейс ICounterparties
public class CounterpartiesTable : ICounterparties
{
    // SQL-скрипт создания таблицы (internal const — константа видна только внутри сборки MariaDB; """...""" — многострочная строка)
    internal const string CreateSql = """
        CREATE TABLE IF NOT EXISTS counterparties (
            counterparty_id INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
            name VARCHAR(100) NOT NULL,
            type VARCHAR(50) NOT NULL
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
        """;

    // Преобразует строку ответа БД в объект Counterparties ('private static' — вспомогательный маппер для ExecuteReader / ReadSingle)
    private static Counterparties MapRow(MySqlDataReader reader)
    {
        return new Counterparties
        {
            CounterpartyId = reader.GetUInt32("counterparty_id"),
            Name = reader.GetString("name"),
            Type = reader.GetString("type")
        };
    }

    // Добавляет нового контрагента (counterparty_id генерируется автоматически)
    public bool Add(Counterparties counterparty)
    {
        // Защитная проверка: если передали null, метод сразу остановится с ArgumentNullException
        ArgumentNullException.ThrowIfNull(counterparty);

        const string sql = """
            INSERT INTO counterparties (name, type)
            VALUES (@name, @type);
            """;

        var parameters = new List<MySqlParameter>
        {
            new("@name", counterparty.Name),
            new("@type", counterparty.Type)
        };

        DAO.Instance.ExecuteNonQuery(sql, parameters);
        return true;
    }

    // Ищет одного контрагента по ID или возвращает null
    public Counterparties? GetById(int counterpartyId)
    {
        const string sql = """
            SELECT counterparty_id, name, type
            FROM counterparties
            WHERE counterparty_id = @counterparty_id;
            """;

        var parameters = new List<MySqlParameter>
        {
            new("@counterparty_id", counterpartyId)
        };

        return DAO.Instance.ReadSingle(sql, MapRow, parameters);
    }

    // Возвращает всех контрагентов
    public List<Counterparties> GetAll()
    {
        const string sql = """
            SELECT counterparty_id, name, type
            FROM counterparties
            ORDER BY counterparty_id;
            """;

        return DAO.Instance.ExecuteReader(sql, MapRow);
    }

    // Обновляет контрагента; возвращает false, если запись с таким CounterpartyId не найдена
    public bool Update(Counterparties counterparty)
    {
        // ArgumentNullException.ThrowIfNull(...) — встроенная проверка C#: если вместо объекта передали null («пустоту»), сразу выбрасывает ошибку с именем параметра и прерывает метод
        ArgumentNullException.ThrowIfNull(counterparty);

        // Вызываем GetById(...), чтобы проверить, есть ли запись в БД; '(int)' — явное приведение из uint в int (так как GetById принимает int).
        // 'is null' — проверка на отсутствие результата: если строка не найдена, сразу выходим и возвращаем false (обновлять нечего).
        if (GetById((int)counterparty.CounterpartyId) is null)
            return false;

        const string sql = """
            UPDATE counterparties
            SET name = @name,
                type = @type
            WHERE counterparty_id = @counterparty_id;
            """;

        var parameters = new List<MySqlParameter>
        {
            new("@counterparty_id", counterparty.CounterpartyId),
            new("@name", counterparty.Name),
            new("@type", counterparty.Type)
        };

        DAO.Instance.ExecuteNonQuery(sql, parameters);
        return true;
    }

    // Удаляет контрагента по ID; возвращает false, если запись не найдена
    public bool Delete(int counterpartyId)
    {
        // Вызываем GetById(...), чтобы убедиться, что запись существует; 'is null' значит «не найдено» — тогда сразу возвращаем false
        if (GetById(counterpartyId) is null)
            return false;

        const string sql = """
            DELETE FROM counterparties
            WHERE counterparty_id = @counterparty_id;
            """;

        var parameters = new List<MySqlParameter>
        {
            new("@counterparty_id", counterpartyId)
        };

        DAO.Instance.ExecuteNonQuery(sql, parameters);
        return true;
    }

    // Кастомная выборка контрагентов по точному типу
    public List<Counterparties> GetByType(string type)
    {
        // Если передали пустую строку или пробелы, сразу возвращаем пустой список ('[]' = new List<Counterparties>())
        if (string.IsNullOrWhiteSpace(type))
            return [];

        const string sql = """
            SELECT counterparty_id, name, type
            FROM counterparties
            WHERE type = @type
            ORDER BY counterparty_id;
            """;

        var parameters = new List<MySqlParameter>
        {
            new("@type", type)
        };

        return DAO.Instance.ExecuteReader(sql, MapRow, parameters);
    }

    // Кастомный поиск контрагентов по названию (частичное совпадение через LIKE)
    public List<Counterparties> GetByName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return [];

        const string sql = """
            SELECT counterparty_id, name, type
            FROM counterparties
            WHERE name LIKE @name
            ORDER BY counterparty_id;
            """;

        var parameters = new List<MySqlParameter>
        {
            new("@name", $"%{name}%")
        };

        return DAO.Instance.ExecuteReader(sql, MapRow, parameters);
    }
}

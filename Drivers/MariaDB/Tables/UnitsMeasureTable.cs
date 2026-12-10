using MySqlConnector;
using MyAPP.Common.DB.Entity;
using MyAPP.Common.DB.IDBUnits;

namespace MyAPP.Drivers.MariaDB.Tables;

// Реализация работы со справочником единиц измерения (units_measure) для MariaDB через интерфейс IUnitsMeasure
public class UnitsMeasureTable : IUnitsMeasure
{
    // SQL-скрипт создания таблицы единиц измерения (кг, шт, м и т.д.)
    internal const string CreateSql = """
        CREATE TABLE IF NOT EXISTS units_measure (
            unit_id INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
            name VARCHAR(50) NOT NULL,
            symbol VARCHAR(10) NOT NULL
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
        """;

    // Преобразует одну строку результата из MariaDB в объект UnitsMeasure.
    // Помечен 'private static': вызывается только внутри этого класса и не зависит от полей объекта;
    // передаётся в DAO.Instance.ExecuteReader / ReadSingle как функция-маппер (Func<MySqlDataReader, UnitsMeasure>).
    private static UnitsMeasure MapRow(MySqlDataReader reader)
    {
        return new UnitsMeasure
        {
            // GetUInt32 читает беззнаковое целое число (INT UNSIGNED) из колонки по её имени
            UnitId = reader.GetUInt32("unit_id"),
            Name = reader.GetString("name"),
            Symbol = reader.GetString("symbol")
        };
    }

    // Добавляет новую единицу измерения (unit_id генерируется автоматически через AUTO_INCREMENT)
    public bool Add(UnitsMeasure unit)
    {
        // Защитная проверка: если вместо объекта передали null, сразу выбрасывает ArgumentNullException
        ArgumentNullException.ThrowIfNull(unit);

        const string sql = """
            INSERT INTO units_measure (name, symbol)
            VALUES (@name, @symbol);
            """;

        // new("@name", ...) — сокращённая запись: компилятор сам понимает, что создаётся MySqlParameter по типу списка
        var parameters = new List<MySqlParameter>
        {
            new("@name", unit.Name),
            new("@symbol", unit.Symbol)
        };

        DAO.Instance.ExecuteNonQuery(sql, parameters);
        return true;
    }

    // Возвращает единицу измерения по ID или null, если запись не найдена
    public UnitsMeasure? GetById(int unitId)
    {
        const string sql = """
            SELECT unit_id, name, symbol
            FROM units_measure
            WHERE unit_id = @unit_id;
            """;

        var parameters = new List<MySqlParameter>
        {
            new("@unit_id", unitId)
        };

        return DAO.Instance.ReadSingle(sql, MapRow, parameters);
    }

    // Возвращает список всех единиц измерения
    public List<UnitsMeasure> GetAll()
    {
        const string sql = """
            SELECT unit_id, name, symbol
            FROM units_measure
            ORDER BY unit_id;
            """;

        return DAO.Instance.ExecuteReader(sql, MapRow);
    }

    // Обновляет единицу измерения; возвращает false, если записи с таким UnitId нет
    public bool Update(UnitsMeasure unit)
    {
        // ArgumentNullException.ThrowIfNull(...) — встроенная проверка C#: если вместо объекта передали null («пустоту»), сразу выбрасывает ошибку с именем параметра и прерывает метод
        ArgumentNullException.ThrowIfNull(unit);

        // Вызываем GetById(...), чтобы проверить, есть ли запись в БД; '(int)' — явное приведение из uint в int (так как GetById принимает int).
        // 'is null' — проверка на отсутствие результата: если строка не найдена, сразу выходим и возвращаем false (обновлять нечего).
        if (GetById((int)unit.UnitId) is null)
            return false;

        const string sql = """
            UPDATE units_measure
            SET name = @name,
                symbol = @symbol
            WHERE unit_id = @unit_id;
            """;

        var parameters = new List<MySqlParameter>
        {
            new("@unit_id", unit.UnitId),
            new("@name", unit.Name),
            new("@symbol", unit.Symbol)
        };

        DAO.Instance.ExecuteNonQuery(sql, parameters);
        return true;
    }

    // Удаляет единицу измерения по ID; возвращает false, если запись не найдена
    public bool Delete(int unitId)
    {
        // Вызываем GetById(...), чтобы убедиться, что запись существует; 'is null' значит «не найдено» — тогда сразу возвращаем false
        if (GetById(unitId) is null)
            return false;

        const string sql = """
            DELETE FROM units_measure
            WHERE unit_id = @unit_id;
            """;

        var parameters = new List<MySqlParameter>
        {
            new("@unit_id", unitId)
        };

        DAO.Instance.ExecuteNonQuery(sql, parameters);
        return true;
    }

    // Кастомный поиск одной единицы измерения по названию
    public UnitsMeasure? GetByName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return null;

        const string sql = """
            SELECT unit_id, name, symbol
            FROM units_measure
            WHERE name = @name;
            """;

        var parameters = new List<MySqlParameter>
        {
            new("@name", name)
        };

        return DAO.Instance.ReadSingle(sql, MapRow, parameters);
    }
}

using System.Data;
using Microsoft.Data.Sqlite;
using MyAPP.Common.DB.Entity;
using MyAPP.Common.DB.IDBUnits;

namespace MyAPP.Drivers.SQLite.Tables;

// Реализация работы со справочником единиц измерения (units_measure) для SQLite через интерфейс IUnitsMeasure
public class UnitsMeasureTable : IUnitsMeasure
{
    // SQL-скрипт создания таблицы единиц измерения (кг, шт, м и т.д.)
    internal const string CreateSql = """
        CREATE TABLE IF NOT EXISTS units_measure (
            unit_id INTEGER PRIMARY KEY AUTOINCREMENT,
            name TEXT NOT NULL,
            symbol TEXT NOT NULL
        );
        """;

    // Преобразует одну строку результата из БД в готовый C#-объект UnitsMeasure.
    // Помечен 'private static': вызывается только внутри этого класса и не зависит от полей объекта;
    // передаётся в DAO.Instance.ExecuteReader / ReadSingle как функция-маппер (Func<SqliteDataReader, UnitsMeasure>).
    private static UnitsMeasure MapRow(SqliteDataReader reader)
    {
        return new UnitsMeasure
        {
            // GetInt64("unit_id") читает число из колонки SQLite по имени, а (uint) приводит его к беззнаковому int
            UnitId = (uint)reader.GetInt64("unit_id"),
            Name = reader.GetString("name"),
            Symbol = reader.GetString("symbol")
        };
    }

    // Добавляет новую единицу измерения (unit_id генерируется базой автоматически через AUTOINCREMENT)
    public bool Add(UnitsMeasure unit)
    {
        // Защитная проверка: если вместо объекта передали null, сразу выбрасывает ArgumentNullException
        ArgumentNullException.ThrowIfNull(unit);

        const string sql = """
            INSERT INTO units_measure (name, symbol)
            VALUES (@name, @symbol);
            """;

        // new("@name", ...) — сокращённая запись: компилятор сам понимает, что создаётся SqliteParameter по типу списка
        var parameters = new List<SqliteParameter>
        {
            new("@name", unit.Name),
            new("@symbol", unit.Symbol)
        };

        DAO.Instance.ExecuteNonQuery(sql, parameters);
        return true;
    }

    // Возвращает единицу измерения по её ID или null, если запись не найдена
    public UnitsMeasure? GetById(int unitId)
    {
        const string sql = """
            SELECT unit_id, name, symbol
            FROM units_measure
            WHERE unit_id = @unit_id;
            """;

        var parameters = new List<SqliteParameter>
        {
            new("@unit_id", unitId)
        };

        return DAO.Instance.ReadSingle(sql, MapRow, parameters);
    }

    // Возвращает список всех единиц измерения из таблицы
    public List<UnitsMeasure> GetAll()
    {
        const string sql = """
            SELECT unit_id, name, symbol
            FROM units_measure
            ORDER BY unit_id;
            """;

        return DAO.Instance.ExecuteReader(sql, MapRow);
    }

    // Обновляет существующую единицу измерения; возвращает false, если записи с таким UnitId нет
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

        var parameters = new List<SqliteParameter>
        {
            new("@unit_id", (int)unit.UnitId),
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

        var parameters = new List<SqliteParameter>
        {
            new("@unit_id", unitId)
        };

        DAO.Instance.ExecuteNonQuery(sql, parameters);
        return true;
    }

    // Кастомный поиск одной единицы измерения по точному названию
    public UnitsMeasure? GetByName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return null;

        const string sql = """
            SELECT unit_id, name, symbol
            FROM units_measure
            WHERE name = @name;
            """;

        var parameters = new List<SqliteParameter>
        {
            new("@name", name)
        };

        return DAO.Instance.ReadSingle(sql, MapRow, parameters);
    }
}

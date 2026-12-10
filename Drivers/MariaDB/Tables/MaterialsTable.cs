using MySqlConnector;
using MyAPP.Common.DB.Entity;
using MyAPP.Common.DB.IDBUnits;

namespace MyAPP.Drivers.MariaDB.Tables;

// Реализация работы со справочником материалов (materials) для MariaDB через интерфейс IMaterials
public class MaterialsTable : IMaterials
{
    // SQL-скрипт создания таблицы материалов (связана внешним ключом unit_id с таблицей units_measure)
    internal const string CreateSql = """
        CREATE TABLE IF NOT EXISTS materials (
            catalog_id INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
            catalog_number VARCHAR(20) NOT NULL,
            name VARCHAR(100) NOT NULL,
            grade VARCHAR(50) NOT NULL,
            profile_size VARCHAR(50) NOT NULL,
            unit_id INT UNSIGNED NOT NULL,
            stock_norm DECIMAL(14, 4) NOT NULL DEFAULT 0.0000,
            FOREIGN KEY (unit_id) REFERENCES units_measure (unit_id)
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
        """;

    // Преобразует строку ответа БД в объект Materials ('private static' — вспомогательный маппер для ExecuteReader / ReadSingle)
    private static Materials MapRow(MySqlDataReader reader)
    {
        return new Materials
        {
            CatalogId = reader.GetUInt32("catalog_id"),
            CatalogNumber = reader.GetString("catalog_number"),
            Name = reader.GetString("name"),
            Grade = reader.GetString("grade"),
            ProfileSize = reader.GetString("profile_size"),
            UnitId = reader.GetInt32("unit_id"),
            StockNorm = reader.GetDecimal("stock_norm")
        };
    }

    // Добавляет новый материал (catalog_id генерируется автоматически)
    public bool Add(Materials material)
    {
        // Проверка на null: если передали null, метод сразу остановится с ArgumentNullException
        ArgumentNullException.ThrowIfNull(material);

        const string sql = """
            INSERT INTO materials (catalog_number, name, grade, profile_size, unit_id, stock_norm)
            VALUES (@catalog_number, @name, @grade, @profile_size, @unit_id, @stock_norm);
            """;

        var parameters = new List<MySqlParameter>
        {
            new("@catalog_number", material.CatalogNumber),
            new("@name", material.Name),
            new("@grade", material.Grade),
            new("@profile_size", material.ProfileSize),
            new("@unit_id", material.UnitId),
            new("@stock_norm", material.StockNorm)
        };

        DAO.Instance.ExecuteNonQuery(sql, parameters);
        return true;
    }

    // Ищет материал по catalog_id или возвращает null
    public Materials? GetById(int catalogId)
    {
        const string sql = """
            SELECT catalog_id, catalog_number, name, grade, profile_size, unit_id, stock_norm
            FROM materials
            WHERE catalog_id = @catalog_id;
            """;

        var parameters = new List<MySqlParameter>
        {
            new("@catalog_id", catalogId)
        };

        return DAO.Instance.ReadSingle(sql, MapRow, parameters);
    }

    // Возвращает весь список материалов
    public List<Materials> GetAll()
    {
        const string sql = """
            SELECT catalog_id, catalog_number, name, grade, profile_size, unit_id, stock_norm
            FROM materials
            ORDER BY catalog_id;
            """;

        return DAO.Instance.ExecuteReader(sql, MapRow);
    }

    // Обновляет материал; возвращает false, если запись с таким CatalogId не найдена
    public bool Update(Materials material)
    {
        // ArgumentNullException.ThrowIfNull(...) — встроенная проверка C#: если вместо объекта передали null («пустоту»), сразу выбрасывает ошибку с именем параметра и прерывает метод
        ArgumentNullException.ThrowIfNull(material);

        // Вызываем GetById(...), чтобы проверить, есть ли запись в БД; '(int)' — явное приведение из uint в int (так как GetById принимает int).
        // 'is null' — проверка на отсутствие результата: если строка не найдена, сразу выходим и возвращаем false (обновлять нечего).
        if (GetById((int)material.CatalogId) is null)
            return false;

        const string sql = """
            UPDATE materials
            SET catalog_number = @catalog_number,
                name = @name,
                grade = @grade,
                profile_size = @profile_size,
                unit_id = @unit_id,
                stock_norm = @stock_norm
            WHERE catalog_id = @catalog_id;
            """;

        var parameters = new List<MySqlParameter>
        {
            new("@catalog_id", material.CatalogId),
            new("@catalog_number", material.CatalogNumber),
            new("@name", material.Name),
            new("@grade", material.Grade),
            new("@profile_size", material.ProfileSize),
            new("@unit_id", material.UnitId),
            new("@stock_norm", material.StockNorm)
        };

        DAO.Instance.ExecuteNonQuery(sql, parameters);
        return true;
    }

    // Удаляет материал по catalog_id; возвращает false, если запись не найдена
    public bool Delete(int catalogId)
    {
        // Вызываем GetById(...), чтобы убедиться, что запись существует; 'is null' значит «не найдено» — тогда сразу возвращаем false
        if (GetById(catalogId) is null)
            return false;

        const string sql = """
            DELETE FROM materials
            WHERE catalog_id = @catalog_id;
            """;

        var parameters = new List<MySqlParameter>
        {
            new("@catalog_id", catalogId)
        };

        DAO.Instance.ExecuteNonQuery(sql, parameters);
        return true;
    }

    // Кастомный поиск материалов по названию (частичное совпадение через LIKE)
    public List<Materials> GetByName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return [];

        const string sql = """
            SELECT catalog_id, catalog_number, name, grade, profile_size, unit_id, stock_norm
            FROM materials
            WHERE name LIKE @name
            ORDER BY catalog_id;
            """;

        var parameters = new List<MySqlParameter>
        {
            new("@name", $"%{name}%")
        };

        return DAO.Instance.ExecuteReader(sql, MapRow, parameters);
    }

    // Кастомная выборка материалов с указанной единицей измерения
    public List<Materials> GetByUnitId(int unitId)
    {
        const string sql = """
            SELECT catalog_id, catalog_number, name, grade, profile_size, unit_id, stock_norm
            FROM materials
            WHERE unit_id = @unit_id
            ORDER BY catalog_id;
            """;

        var parameters = new List<MySqlParameter>
        {
            new("@unit_id", unitId)
        };

        return DAO.Instance.ExecuteReader(sql, MapRow, parameters);
    }

    // Кастомный метод получения нормы запаса (если материал не найден, вернёт 0)
    public decimal GetStockNorm(int catalogId)
    {
        // Запрашиваем из таблицы materials только одну колонку stock_norm по catalog_id
        const string sql = """
            SELECT stock_norm
            FROM materials
            WHERE catalog_id = @catalog_id;
            """;

        // Передаём параметр @catalog_id для безопасной фильтрации
        var parameters = new List<MySqlParameter>
        {
            new("@catalog_id", catalogId)
        };

        // Читаем одно число типа decimal через ExecuteReader<decimal>:
        //   1) sql — текст запроса;
        //   2) reader => reader.IsDBNull(0) ? 0m : reader.GetDecimal(0) — мини-функция (лямбда), которая смотрит 0-ю (первую) колонку:
        //      если там SQL NULL, подставляет 0m (буква 'm' = тип decimal), иначе читает значение decimal;
        //   3) parameters — список параметров;
        //   4) .FirstOrDefault() — берёт первый элемент вернувшегося List<decimal> или 0m, если материал не найден (список пуст).
        return DAO.Instance.ExecuteReader(
            sql,
            reader => reader.IsDBNull(0) ? 0m : reader.GetDecimal(0),
            parameters
        ).FirstOrDefault();
    }
}

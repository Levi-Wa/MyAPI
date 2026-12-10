using System.Data;
using Microsoft.Data.Sqlite;
using MyAPP.Common.DB.Entity;
using MyAPP.Common.DB.IDBUnits;

namespace MyAPP.Drivers.SQLite.Tables;

// Реализация работы с таблицей движения материалов (material_movements) для SQLite через интерфейс IMaterialMovements
public class MaterialMovementsTable : IMaterialMovements
{
    // SQL-скрипт создания таблицы движений: ON DELETE CASCADE удалит строки при удалении документа, ON DELETE RESTRICT запретит удалять используемый материал
    internal const string CreateSql = """
        CREATE TABLE IF NOT EXISTS material_movements (
            record_id INTEGER PRIMARY KEY AUTOINCREMENT,
            document_id INTEGER NOT NULL,
            catalog_id INTEGER NOT NULL,
            document_price NUMERIC NOT NULL DEFAULT 0,
            income NUMERIC NOT NULL DEFAULT 0,
            expense NUMERIC NOT NULL DEFAULT 0,
            FOREIGN KEY (document_id) REFERENCES documents (document_id) ON DELETE CASCADE,
            FOREIGN KEY (catalog_id) REFERENCES materials (catalog_id) ON DELETE RESTRICT
        );
        """;

    // Преобразует строку ответа БД в объект MaterialMovements ('private static' — вспомогательный маппер для ExecuteReader / ReadSingle)
    private static MaterialMovements MapRow(SqliteDataReader reader)
    {
        // Создаём новый C#-объект MaterialMovements и сразу заполняем все его свойства (синтаксис инициализатора '{ ... }')
        return new MaterialMovements
        {
            // GetInt64("record_id") читает целое число из SQLite по имени колонки, а (uint) приводит его к беззнаковому типу
            RecordId = (uint)reader.GetInt64("record_id"),
            // Читаем ID связанного документа из колонки "document_id"
            DocumentId = (uint)reader.GetInt64("document_id"),
            // Читаем ID связанного материала из колонки "catalog_id"
            CatalogId = (uint)reader.GetInt64("catalog_id"),
            // GetDecimal читает точное десятичное число из колонки "document_price"
            DocumentPrice = reader.GetDecimal("document_price"),
            // Читаем количество прихода из колонки "income"
            Income = reader.GetDecimal("income"),
            // Читаем количество расхода из колонки "expense"
            Expense = reader.GetDecimal("expense")
        };
    }

    // Добавляет запись о движении материала (приход/расход по документу)
    public bool Add(MaterialMovements movement)
    {
        // Проверка на null: сразу остановит выполнение с ошибкой ArgumentNullException, если передали null
        ArgumentNullException.ThrowIfNull(movement);

        const string sql = """
            INSERT INTO material_movements (document_id, catalog_id, document_price, income, expense)
            VALUES (@document_id, @catalog_id, @document_price, @income, @expense);
            """;

        var parameters = new List<SqliteParameter>
        {
            new("@document_id", (int)movement.DocumentId),
            new("@catalog_id", (int)movement.CatalogId),
            new("@document_price", movement.DocumentPrice),
            new("@income", movement.Income),
            new("@expense", movement.Expense)
        };

        DAO.Instance.ExecuteNonQuery(sql, parameters);
        return true;
    }

    // Возвращает запись движения по её ID или null
    public MaterialMovements? GetById(int recordId)
    {
        const string sql = """
            SELECT record_id, document_id, catalog_id, document_price, income, expense
            FROM material_movements
            WHERE record_id = @record_id;
            """;

        var parameters = new List<SqliteParameter>
        {
            new("@record_id", recordId)
        };

        return DAO.Instance.ReadSingle(sql, MapRow, parameters);
    }

    // Возвращает все записи движения материалов
    public List<MaterialMovements> GetAll()
    {
        const string sql = """
            SELECT record_id, document_id, catalog_id, document_price, income, expense
            FROM material_movements
            ORDER BY record_id;
            """;

        return DAO.Instance.ExecuteReader(sql, MapRow);
    }

    // Обновляет строку движения материала; возвращает false, если запись с таким RecordId не найдена
    public bool Update(MaterialMovements movement)
    {
        // ArgumentNullException.ThrowIfNull(...) — встроенная проверка C#: если вместо объекта передали null («пустоту»), сразу выбрасывает ошибку с именем параметра и прерывает метод
        ArgumentNullException.ThrowIfNull(movement);

        // Вызываем GetById(...), чтобы проверить, есть ли запись в БД; '(int)' — явное приведение из uint в int (так как GetById принимает int).
        // 'is null' — проверка на отсутствие результата: если строка не найдена, сразу выходим и возвращаем false (обновлять нечего).
        if (GetById((int)movement.RecordId) is null)
            return false;

        const string sql = """
            UPDATE material_movements
            SET document_id = @document_id,
                catalog_id = @catalog_id,
                document_price = @document_price,
                income = @income,
                expense = @expense
            WHERE record_id = @record_id;
            """;

        var parameters = new List<SqliteParameter>
        {
            new("@record_id", (int)movement.RecordId),
            new("@document_id", (int)movement.DocumentId),
            new("@catalog_id", (int)movement.CatalogId),
            new("@document_price", movement.DocumentPrice),
            new("@income", movement.Income),
            new("@expense", movement.Expense)
        };

        DAO.Instance.ExecuteNonQuery(sql, parameters);
        return true;
    }

    // Удаляет строку движения по record_id; возвращает false, если запись не найдена
    public bool Delete(int recordId)
    {
        // Вызываем GetById(...), чтобы убедиться, что запись существует; 'is null' значит «не найдено» — тогда сразу возвращаем false
        if (GetById(recordId) is null)
            return false;

        const string sql = """
            DELETE FROM material_movements
            WHERE record_id = @record_id;
            """;

        var parameters = new List<SqliteParameter>
        {
            new("@record_id", recordId)
        };

        DAO.Instance.ExecuteNonQuery(sql, parameters);
        return true;
    }

    // Кастомная выборка всех движений по конкретному документу
    public List<MaterialMovements> GetByDocument(int documentId)
    {
        // const string — неизменяемый SQL-запрос с фильтром WHERE по внешнему ключу document_id и сортировкой по record_id
        const string sql = """
            SELECT record_id, document_id, catalog_id, document_price, income, expense
            FROM material_movements
            WHERE document_id = @document_id
            ORDER BY record_id;
            """;

        // Создаём список параметров: вместо '@document_id' в SQL безопасно подставится число documentId
        var parameters = new List<SqliteParameter>
        {
            new("@document_id", documentId)
        };

        // Запускаем SELECT через DAO, передавая MapRow для превращения каждой строки ответа в объект MaterialMovements
        return DAO.Instance.ExecuteReader(sql, MapRow, parameters);
    }

    // Кастомная выборка движений по материалу (поддерживает передачу числового catalog_id строкой или каталожного номера catalog_number)
    public List<MaterialMovements> GetByCatalog(string catalogId)
    {
        // Если передали null, пустую строку "" или одни пробелы — незачем идти в БД, сразу возвращаем пустой список ('[]')
        if (string.IsNullOrWhiteSpace(catalogId))
            return [];

        // int.TryParse пытается распарсить строку catalogId как целое число:
        // если получилось, вернёт true и положит число в новую переменную numericCatalogId (слово 'out' = выходной параметр)
        if (int.TryParse(catalogId, out int numericCatalogId))
        {
            // Запрос для случая, когда передали числовой ID (например, "5"): фильтруем напрямую по колонке catalog_id
            const string sqlById = """
                SELECT record_id, document_id, catalog_id, document_price, income, expense
                FROM material_movements
                WHERE catalog_id = @catalog_id
                ORDER BY record_id;
                """;

            // '[new("@catalog_id", numericCatalogId)]' — компактное создание List<SqliteParameter> из одного параметра и вызов ExecuteReader
            return DAO.Instance.ExecuteReader(sqlById, MapRow, [new("@catalog_id", numericCatalogId)]);
        }

        // Если int.TryParse вернул false (значит передали текстовый артикул вроде "СТ-001", а не число):
        // INNER JOIN соединяет движения (псевдоним mm) со справочником материалов (псевдоним m) по catalog_id,
        // чтобы отфильтровать строки по m.catalog_number
        const string sqlByNumber = """
            SELECT mm.record_id, mm.document_id, mm.catalog_id, mm.document_price, mm.income, mm.expense
            FROM material_movements mm
            INNER JOIN materials m ON m.catalog_id = mm.catalog_id
            WHERE m.catalog_number = @catalog_number
            ORDER BY mm.record_id;
            """;

        // Передаём строковый артикул в @catalog_number и преобразуем найденные строки через MapRow
        return DAO.Instance.ExecuteReader(sqlByNumber, MapRow, [new("@catalog_number", catalogId)]);
    }

    // Кастомный расчёт текущего остатка материала: сумма(приход - расход)
    public decimal GetBalance(string catalogId)
    {
        // При пустой строке возвращаем 0m (буква 'm' указывает компилятору, что 0 имеет точный денежно-количественный тип decimal)
        if (string.IsNullOrWhiteSpace(catalogId))
            return 0m;

        // Проверяем, можно ли превратить строку catalogId в числовой ID материала
        if (int.TryParse(catalogId, out int numericCatalogId))
        {
            // SUM(income - expense) считает итоговый остаток по всем операциям;
            // COALESCE(..., 0) заменяет SQL NULL на 0, если движений по этому материалу ещё не было
            const string sqlById = """
                SELECT COALESCE(SUM(income - expense), 0)
                FROM material_movements
                WHERE catalog_id = @catalog_id;
                """;

            // Вызываем ExecuteReader<decimal>, где вместо MapRow передаём встроенную лямбду чтения одной 0-й (первой) колонки:
            //   reader.IsDBNull(0) — проверка, не вернула ли БД NULL в 0-й колонке;
            //   ? 0m : reader.GetDecimal(0) — тернарный оператор: если NULL -> 0m, иначе читаем decimal из 0-й колонки;
            //   .FirstOrDefault() — забирает первое число из вернувшегося List<decimal> (или 0m, если список пуст)
            return DAO.Instance.ExecuteReader(
                sqlById,
                reader => reader.IsDBNull(0) ? 0m : reader.GetDecimal(0),
                [new("@catalog_id", numericCatalogId)]
            ).FirstOrDefault();
        }

        // Вариант поиска остатка по текстовому артикулу (через INNER JOIN с таблицей materials)
        const string sqlByNumber = """
            SELECT COALESCE(SUM(mm.income - mm.expense), 0)
            FROM material_movements mm
            INNER JOIN materials m ON m.catalog_id = mm.catalog_id
            WHERE m.catalog_number = @catalog_number;
            """;

        // Так же читаем 0-ю колонку как decimal и берём первый результат (или 0m)
        return DAO.Instance.ExecuteReader(
            sqlByNumber,
            reader => reader.IsDBNull(0) ? 0m : reader.GetDecimal(0),
            [new("@catalog_number", catalogId)]
        ).FirstOrDefault();
    }

    // Кастомный расчёт суммарного прихода материала за период (дата берётся из связанной таблицы documents)
    public decimal GetTotalIncome(string catalogId, DateTime from, DateTime to)
    {
        // Делегируем работу в общий метод, передавая имя колонки "income", чтобы не дублировать SQL-запросы
        return GetTotalColumnForPeriod("income", catalogId, from, to);
    }

    // Кастомный расчёт суммарного расхода материала за период (дата берётся из связанной таблицы documents)
    public decimal GetTotalExpense(string catalogId, DateTime from, DateTime to)
    {
        // Делегируем работу в тот же общий метод, но с именем колонки "expense"
        return GetTotalColumnForPeriod("expense", catalogId, from, to);
    }

    // Общий вспомогательный метод для суммирования income или expense за период дат
    private static decimal GetTotalColumnForPeriod(string columnName, string catalogId, DateTime from, DateTime to)
    {
        // Если строка catalogId пустая или состоит из пробелов — возвращаем 0m
        if (string.IsNullOrWhiteSpace(catalogId))
            return 0m;

        // switch-выражение проверяет допустимость имени колонки перед подстановкой в SQL (белый список):
        //   "income" -> вернёт "income";
        //   "expense" -> вернёт "expense";
        //   '_' (любое другое значение) -> выбросит ArgumentOutOfRangeException (защита от некорректного имени и SQL-инъекции)
        string safeColumn = columnName switch
        {
            "income" => "income",
            "expense" => "expense",
            _ => throw new ArgumentOutOfRangeException(nameof(columnName))
        };

        // Переводим даты границ периода в единый строковый формат SQLite для функции datetime(...)
        string fromStr = from.ToString("yyyy-MM-dd HH:mm:ss");
        string toStr = to.ToString("yyyy-MM-dd HH:mm:ss");

        // Если catalogId удалось распознать как число, ищем напрямую по mm.catalog_id
        if (int.TryParse(catalogId, out int numericCatalogId))
        {
            // '$"""..."""' — интерполированная многострочная строка: позволяет вставить {safeColumn} внутрь SQL;
            // INNER JOIN documents d ON d.document_id = mm.document_id подтягивает таблицу documents ради даты d.record_date;
            // datetime(...) BETWEEN datetime(@from) AND datetime(@to) сравнивает даты как календарное время
            string sqlById = $"""
                SELECT COALESCE(SUM(mm.{safeColumn}), 0)
                FROM material_movements mm
                INNER JOIN documents d ON d.document_id = mm.document_id
                WHERE mm.catalog_id = @catalog_id
                  AND datetime(d.record_date) BETWEEN datetime(@from) AND datetime(@to);
                """;

            // Формируем список из 3 параметров (числовой ID материала и строковые даты периода)
            var parameters = new List<SqliteParameter>
            {
                new("@catalog_id", numericCatalogId),
                new("@from", fromStr),
                new("@to", toStr)
            };

            // Выполняем запрос, читаем одно итоговое число из 0-й колонки (подставляя 0m при NULL) и возвращаем первый элемент
            return DAO.Instance.ExecuteReader(
                sqlById,
                reader => reader.IsDBNull(0) ? 0m : reader.GetDecimal(0),
                parameters
            ).FirstOrDefault();
        }

        // Если catalogId — это текстовый артикул, дополнительно связываем materials m для поиска по m.catalog_number
        string sqlByNumber = $"""
            SELECT COALESCE(SUM(mm.{safeColumn}), 0)
            FROM material_movements mm
            INNER JOIN documents d ON d.document_id = mm.document_id
            INNER JOIN materials m ON m.catalog_id = mm.catalog_id
            WHERE m.catalog_number = @catalog_number
              AND datetime(d.record_date) BETWEEN datetime(@from) AND datetime(@to);
            """;

        // Список параметров для поиска по строковому артикулу и периоду дат
        var byNumberParameters = new List<SqliteParameter>
        {
            new("@catalog_number", catalogId),
            new("@from", fromStr),
            new("@to", toStr)
        };

        // Читаем результат как decimal (0m при NULL или отсутствии строк)
        return DAO.Instance.ExecuteReader(
            sqlByNumber,
            reader => reader.IsDBNull(0) ? 0m : reader.GetDecimal(0),
            byNumberParameters
        ).FirstOrDefault();
    }
}

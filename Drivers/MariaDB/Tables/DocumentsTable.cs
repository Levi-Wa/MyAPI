using MySqlConnector;
using MyAPP.Common.DB.Entity;
using MyAPP.Common.DB.IDBUnits;

namespace MyAPP.Drivers.MariaDB.Tables;

// Реализация работы с таблицей документов (documents) для MariaDB через интерфейс IDocuments
public class DocumentsTable : IDocuments
{
    // SQL-скрипт создания таблицы документов (связана внешним ключом FOREIGN KEY с таблицей counterparties)
    internal const string CreateSql = """
        CREATE TABLE IF NOT EXISTS documents (
            document_id INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
            document_number VARCHAR(50) NOT NULL,
            record_date DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
            counterparty_id INT UNSIGNED NOT NULL,
            document_type INT NOT NULL,
            FOREIGN KEY (counterparty_id) REFERENCES counterparties (counterparty_id)
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
        """;

    // Преобразует строку ответа БД в объект Documents ('private static' — вспомогательный маппер для ExecuteReader / ReadSingle)
    private static Documents MapRow(MySqlDataReader reader)
    {
        // Создаём и сразу заполняем объект Documents значениями из текущей строки результата БД
        return new Documents
        {
            // GetUInt32 читает беззнаковый идентификатор документа из колонки "document_id"
            DocumentId = reader.GetUInt32("document_id"),
            // GetString читает строковый номер документа (например, "ПРХ.") из колонки "document_number"
            DocumentNumber = reader.GetString("document_number"),
            // GetDateTime читает дату и время из колонки "record_date"
            RecordDate = reader.GetDateTime("record_date"),
            // GetInt32 читает числовой ID контрагента из колонки "counterparty_id"
            CounterpartyId = reader.GetInt32("counterparty_id"),
            // GetInt32 читает числовой код типа документа из колонки "document_type"
            DocumentType = reader.GetInt32("document_type")
        };
    }

    // Добавляет новый документ (если RecordDate не задан, используется DEFAULT CURRENT_TIMESTAMP в MariaDB)
    public bool Add(Documents document)
    {
        // Защитная проверка: если вместо объекта передали null, сразу выбрасывает ArgumentNullException с именем параметра
        ArgumentNullException.ThrowIfNull(document);

        // 'default' для DateTime — это пустая минимальная дата (01.01.0001 00:00:00).
        // Если дату при создании объекта не указали, идём по ветке без колонки record_date,
        // чтобы MariaDB сама подставила текущее время через DEFAULT CURRENT_TIMESTAMP.
        if (document.RecordDate == default)
        {
            // INSERT только для 3 заполненных полей (document_id и record_date заполнит сама БД)
            const string sqlDefaultDate = """
                INSERT INTO documents (document_number, counterparty_id, document_type)
                VALUES (@document_number, @counterparty_id, @document_type);
                """;

            // Параметры для подстановки значений из объекта document в SQL
            var defaultParams = new List<MySqlParameter>
            {
                new("@document_number", document.DocumentNumber),
                new("@counterparty_id", document.CounterpartyId),
                new("@document_type", document.DocumentType)
            };

            // Выполняем INSERT через DAO и возвращаем true (успешно добавлено)
            DAO.Instance.ExecuteNonQuery(sqlDefaultDate, defaultParams);
            return true;
        }

        // Ветка, когда дата document.RecordDate указана явно — записываем её в колонку record_date
        const string sql = """
            INSERT INTO documents (document_number, record_date, counterparty_id, document_type)
            VALUES (@document_number, @record_date, @counterparty_id, @document_type);
            """;

        // В MariaDB объект DateTime можно передать в MySqlParameter напрямую без перевода в строку
        var parameters = new List<MySqlParameter>
        {
            new("@document_number", document.DocumentNumber),
            new("@record_date", document.RecordDate),
            new("@counterparty_id", document.CounterpartyId),
            new("@document_type", document.DocumentType)
        };

        // Выполняем запрос вставки и сообщаем об успехе
        DAO.Instance.ExecuteNonQuery(sql, parameters);
        return true;
    }

    // Возвращает документ по ID или null
    public Documents? GetById(int documentId)
    {
        const string sql = """
            SELECT document_id, document_number, record_date, counterparty_id, document_type
            FROM documents
            WHERE document_id = @document_id;
            """;

        var parameters = new List<MySqlParameter>
        {
            new("@document_id", documentId)
        };

        return DAO.Instance.ReadSingle(sql, MapRow, parameters);
    }

    // Возвращает все документы
    public List<Documents> GetAll()
    {
        const string sql = """
            SELECT document_id, document_number, record_date, counterparty_id, document_type
            FROM documents
            ORDER BY document_id;
            """;

        return DAO.Instance.ExecuteReader(sql, MapRow);
    }

    // Обновляет документ; возвращает false, если записи с таким DocumentId нет
    public bool Update(Documents document)
    {
        // ArgumentNullException.ThrowIfNull(...) — встроенная проверка C#: если вместо объекта передали null («пустоту»), сразу выбрасывает ошибку с именем параметра и прерывает метод
        ArgumentNullException.ThrowIfNull(document);

        // Вызываем GetById(...), чтобы проверить, есть ли запись в БД; '(int)' — явное приведение из uint в int (так как GetById принимает int).
        // 'is null' — проверка на отсутствие результата: если строка не найдена, сразу выходим и возвращаем false (обновлять нечего).
        if (GetById((int)document.DocumentId) is null)
            return false;

        // Запрос на изменение всех полей документа по его первичному ключу document_id
        const string sql = """
            UPDATE documents
            SET document_number = @document_number,
                record_date = @record_date,
                counterparty_id = @counterparty_id,
                document_type = @document_type
            WHERE document_id = @document_id;
            """;

        // Тернарный оператор 'условие ? если_да : если_нет':
        // если RecordDate не задан (равен default 01.01.0001), подставляем текущее время DateTime.Now, иначе оставляем дату из объекта
        var dateToSave = document.RecordDate == default ? DateTime.Now : document.RecordDate;
        // Собираем параметры для команды UPDATE
        var parameters = new List<MySqlParameter>
        {
            new("@document_id", document.DocumentId),
            new("@document_number", document.DocumentNumber),
            new("@record_date", dateToSave),
            new("@counterparty_id", document.CounterpartyId),
            new("@document_type", document.DocumentType)
        };

        // Отправляем UPDATE в базу и возвращаем true
        DAO.Instance.ExecuteNonQuery(sql, parameters);
        return true;
    }

    // Удаляет документ по ID; возвращает false, если документ не найден
    public bool Delete(int documentId)
    {
        // Вызываем GetById(...), чтобы убедиться, что запись существует; 'is null' значит «не найдено» — тогда сразу возвращаем false
        if (GetById(documentId) is null)
            return false;

        const string sql = """
            DELETE FROM documents
            WHERE document_id = @document_id;
            """;

        var parameters = new List<MySqlParameter>
        {
            new("@document_id", documentId)
        };

        DAO.Instance.ExecuteNonQuery(sql, parameters);
        return true;
    }

    // Кастомная выборка документов за диапазон дат
    public List<Documents> GetByDateRange(DateTime from, DateTime to)
    {
        const string sql = """
            SELECT document_id, document_number, record_date, counterparty_id, document_type
            FROM documents
            WHERE record_date BETWEEN @from AND @to
            ORDER BY record_date, document_id;
            """;

        var parameters = new List<MySqlParameter>
        {
            new("@from", from),
            new("@to", to)
        };

        return DAO.Instance.ExecuteReader(sql, MapRow, parameters);
    }

    // Кастомная выборка документов по ID контрагента
    public List<Documents> GetByCounterparty(int counterpartyId)
    {
        const string sql = """
            SELECT document_id, document_number, record_date, counterparty_id, document_type
            FROM documents
            WHERE counterparty_id = @counterparty_id
            ORDER BY document_id;
            """;

        var parameters = new List<MySqlParameter>
        {
            new("@counterparty_id", counterpartyId)
        };

        return DAO.Instance.ExecuteReader(sql, MapRow, parameters);
    }

    // Кастомная выборка документов по числовому типу
    public List<Documents> GetByType(int documentType)
    {
        const string sql = """
            SELECT document_id, document_number, record_date, counterparty_id, document_type
            FROM documents
            WHERE document_type = @document_type
            ORDER BY document_id;
            """;

        var parameters = new List<MySqlParameter>
        {
            new("@document_type", documentType)
        };

        return DAO.Instance.ExecuteReader(sql, MapRow, parameters);
    }
}

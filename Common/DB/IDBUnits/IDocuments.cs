using MyAPP.Common.DB.Entity;

namespace MyAPP.Common.DB.IDBUnits;

// Интерфейс (контракт без реализации) для операций с таблицей документов.
// Реализуется классами DocumentsTable в драйверах MariaDB и SQLite.
public interface IDocuments
{
    // Базовые CRUD-операции: добавление, поиск по ID (может вернуть null — '?'), получение всех записей, обновление, удаление
    public bool Add(Documents document); // Добавить новый документ
    public Documents? GetById(int documentId);
    public List<Documents> GetAll();
    public bool Update(Documents document);
    public bool Delete(int documentId);

    // Специализированные выборки документов
    public List<Documents> GetByDateRange(DateTime from, DateTime to); // Найти документы за период дат (от from до to)
    public List<Documents> GetByCounterparty(int counterpartyId); // Найти документы по ID контрагента
    public List<Documents> GetByType(int documentType); // Найти документы по числовому типу документа

}

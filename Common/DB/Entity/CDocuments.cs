
// Пространство имён для регулярных выражений (класс Regex проверяет строки по шаблону)
using System.Text.RegularExpressions;

namespace MyAPP.Common.DB.Entity;

// Сущность «Документ» — C#-модель одной строки из таблицы documents (приходные/расходные накладные и т.п.)
public class Documents
{
    // Идентификатор документа (uint — целое число >= 0; required — обязательно заполнить при создании объекта; {get; set;} — автосвойство чтения/записи)
    public required uint DocumentId {get; set;}

    // Приватные поля хранения данных (инкапсуляция): внешний код работает с ними только через публичные свойства ниже
    private string documentNumber = string.Empty;
    // Регулярное выражение для проверки номера документа (от 1 до 4 русских букв с точкой в конце)
    private const string document_numberPattern = "^[А-Яа-я]{1,4}[.]$";

    private DateTime recordDate;

    private int counterpartyId;
    // Шаблон для ID контрагента: положительное целое число от 1 до 9 цифр без ведущего нуля
    private const string counterparty_idPattern = @"^[1-9]\d{0,8}$";


    // Полное свойство с логикой проверки при записи (set): value — передаваемое справа значение
    public string DocumentNumber
    {
        get
        {
            return documentNumber;
        }
        set
        {
            // Проверяем новое значение по шаблону; если не подходит — выбрасываем ArgumentException
            Regex regex = new Regex(document_numberPattern);
            if (regex.IsMatch(value))
            {
                documentNumber = value;
            }
            else
            {
                throw new ArgumentException("Not valid document number!");
            }
        }
    }

    // Дата и время документа (без дополнительной проверки — напрямую читает и записывает поле recordDate)
    public DateTime RecordDate
    {
        get
        {
            return recordDate;
        }
        set
        {
            recordDate = value;
        }
    }

    // Внешний ключ на контрагента (проверяется на положительное число через Regex)
    public int CounterpartyId
    {
        get
        {
            return counterpartyId;
        }
        set
        {
            Regex regex = new Regex(counterparty_idPattern);
            if (regex.IsMatch(value.ToString()))
            {
                counterpartyId = value;
            }
            else
            {
                throw new ArgumentException("Not valid counterparty id!");
            }
        }
    }

    // Тип документа (например, приход или расход, задаётся числовым кодом)
    public int DocumentType { get; set; }
}

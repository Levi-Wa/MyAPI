using System.Text.RegularExpressions;

namespace MyAPP.Common.DB.Entity;

// Сущность «Контрагент» — C#-модель строки из таблицы counterparties (поставщики, покупатели, подразделения и т.п.)
// Примечание: в имени файла две первые буквы ('СС') набраны кириллицей, а сам класс внутри называется латиницей Counterparties.
public class Counterparties
{
    // Обязательный идентификатор контрагента
    public required uint CounterpartyId {get; set;}

    // Название контрагента (3–100 символов: буквы, цифры, пробел, дефис, точка)
    private string name = string.Empty;
    private const string namePattern = @"^[А-Яа-яA-Za-z0-9\s\-\.]{3,100}$";

    // Тип контрагента (3–50 символов: только буквы и пробелы)
    private string type = string.Empty;
    private const string typePattern = @"^[А-Яа-яA-Za-z\s]{3,50}$";


    // Наименование контрагента с проверкой формата в блоке set
    public string Name
    {
        get
        {
            return name;
        }
        set
        {
            Regex regex = new Regex(namePattern);
            if (regex.IsMatch(value))
            {
                name = value;
            }
            else
            {
                throw new ArgumentException("Not valid counterparty name!");
            }
        }
    }

    // Тип контрагента с проверкой формата в блоке set
    public string Type
    {
        get
        {
            return type;
        }
        set
        {
            Regex regex = new Regex(typePattern);
            if (regex.IsMatch(value))
            {
                type = value;
            }
            else
            {
                throw new ArgumentException("Not valid counterparty type!");
            }
        }
    }
}
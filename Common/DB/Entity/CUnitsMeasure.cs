using System.Text.RegularExpressions;
namespace MyAPP.Common.DB.Entity;

// Сущность «Единица измерения» — C#-модель строки из справочника units_measure (например, «Килограмм» / «кг»)
public class UnitsMeasure
{
    // Обязательный идентификатор единицы измерения
    public required uint UnitId {get; set;}

    // Поле хранения и шаблон проверки полного названия (3–50 русских букв и пробелов)
    private string name = string.Empty;
    private const string namePattern = "^[А-Яа-я ]{3,50}$";

    // Поле хранения и шаблон проверки короткого обозначения (1–10 русских букв и пробелов)
    private string symbol = string.Empty;
    private const string symbolPattern = "^[А-Яа-я ]{1,10}$";

    // Полное название единицы измерения (с проверкой через Regex при записи)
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
                throw new ArgumentException("Not valid unit name!");
            }
        }
    }

    // Сокращённое обозначение (символ) единицы измерения
    public string Symbol
    {
        get
        {
            return symbol;
        }
        set
        {
            Regex regex = new Regex(symbolPattern);
            if (regex.IsMatch(value))
            {
                symbol = value;
            }
            else
            {
                throw new ArgumentException("Not valid unit symbol!");
            }
        }
    }
}

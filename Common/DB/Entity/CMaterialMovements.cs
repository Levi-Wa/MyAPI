using System.Text.RegularExpressions;

namespace MyAPP.Common.DB.Entity;

// Сущность «Движение материала» — C#-модель строки из таблицы material_movements (приход/расход материала по документу)
public class MaterialMovements
{
    // Обязательные идентификаторы (required uint): ID записи, ID документа и ID материала в каталоге
    public required uint RecordId {get; set;}

    public required uint DocumentId {get; set;}

    public required uint CatalogId {get; set;}

    // decimal — точный тип для цен и количеств (в отличие от double не даёт погрешностей округления; до 10 цифр до запятой и 4 после)
    private decimal documentPrice;
    private const string document_pricePattern = @"^\d{1,10}([.,]\d{1,4})?$";

    private decimal income;
    private const string incomePattern = @"^\d{1,10}([.,]\d{1,4})?$";

    private decimal expense;
    private const string expensePattern = @"^\d{1,10}([.,]\d{1,4})?$";

    // Цена в документе (при записи проверяется регулярным выражением: неотрицательное число, до 4 знаков после точки/запятой)
    public decimal DocumentPrice
    {
        get
        {
            return documentPrice;
        }
        set
        {
            Regex regex = new Regex(document_pricePattern);
            if (regex.IsMatch(value.ToString()))
            {
                documentPrice = value;
            }
            else
            {
                throw new ArgumentException("Not valid document price!");
            }
        }
    }

    // Приход (количество поступившего материала)
    public decimal Income
    {
        get
        {
            return income;
        }
        set
        {
            Regex regex = new Regex(incomePattern);
            if (regex.IsMatch(value.ToString()))
            {
                income = value;
            }
            else
            {
                throw new ArgumentException("Not valid income value!");
            }
        }
    }

    // Расход (количество списанного/отгруженного материала)
    public decimal Expense
    {
        get
        {
            return expense;
        }
        set
        {
            Regex regex = new Regex(expensePattern);
            if (regex.IsMatch(value.ToString()))
            {
                expense = value;
            }
            else
            {
                throw new ArgumentException("Not valid expense value!");
            }
        }
    }
}

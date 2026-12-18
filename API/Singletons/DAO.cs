// Подключаем общий интерфейс БД (IDatabase) и обе реализации драйверов (SQLite и MariaDB)
using MyAPP.Common.DB.IDBUnits;
using MyAPP.Drivers.MariaDB;
using MyAPP.Drivers.SQLite;

// Пространство имён для одиночных глобальных объектов (Singletons) внутри проекта API
namespace MyAPP.API.Singletons;

// Потокобезопасный синглтон для инициализации и хранения единого экземпляра БД (IDatabase).
// 'sealed' запрещает наследование от этого класса.
public sealed class DAO
{
    // Ленивая инициализация: метод CreateDatabase вызывается ровно один раз при первом обращении к DAO.Instance
    private static readonly Lazy<IDatabase> _instance = new(CreateDatabase);

    // Точка доступа к активной БД для Program.cs и остальных частей API
    public static IDatabase Instance => _instance.Value;

    // Закрытый конструктор запрещает создавать экземпляры 'new DAO()' снаружи
    private DAO() { }

    // Читает config/config.json из папки со сборкой и создаёт нужный драйвер БД
    private static IDatabase CreateDatabase()
    {
        // IConfiguration — «словарь» настроек из JSON, где к вложенным полям обращаются через двоеточие ':'.
        // new ConfigurationBuilder() создаёт пустого «сборщика» конфигурации; методы ниже вызываются цепочкой через точку:
        IConfiguration config = new ConfigurationBuilder()
            // .SetBasePath(...) задаёт папку для поиска файла (AppContext.BaseDirectory — папка, где лежит собранный API.exe / API.dll)
            .SetBasePath(AppContext.BaseDirectory)
            // .AddJsonFile(...) подключает config/config.json:
            //   optional: false — файл обязательный (если его нет, программа сразу упадёт с понятной ошибкой);
            //   reloadOnChange: false — не следить за изменениями файла на лету во время работы сервера
            .AddJsonFile("config/config.json", optional: false, reloadOnChange: false)
            // .Build() реально читает JSON-файл с диска и возвращает готовый объект IConfiguration
            .Build();

        // config.GetValue<int?>("DBType") ищет ключ "DBType" и пытается прочитать его как число (int? допускает null, если ключа нет).
        // Оператор '??' означает «если слева null — выполни то, что справа» (здесь: выброси ошибку InvalidOperationException).
        int dbType = config.GetValue<int?>("DBType")
            ?? throw new InvalidOperationException("В конфигурации (config/config.json) не указан параметр DBType.");

        // IConfigurationSection — это отдельная «ветка» (подсекция) внутри JSON.
        // Знак '$' позволяет подставить {dbType} в строку; в IConfiguration доступ к элементу массива пишется через ':' ("DBDriver:0" = DBDriver[0]).
        IConfigurationSection driverSection = config.GetSection($"DBDriver:{dbType}");
        // '!' означает «НЕ»: Exists() проверяет, есть ли вообще такой элемент в массиве DBDriver (защита от неверного индекса вроде DBType: 99)
        if (!driverSection.Exists())
        {
            throw new InvalidOperationException($"В config/config.json не найден элемент DBDriver[{dbType}].");
        }

        // driverSection["LIB"] читает строковое значение поля "LIB" (например, "SQLite.dll").
        // '?? string.Empty' подставляет пустую строку "", если поле "LIB" отсутствует (null).
        // Path.GetFileNameWithoutExtension(...) отрезает расширение файла: из "SQLite.dll" получается "SQLite".
        string libName = Path.GetFileNameWithoutExtension(driverSection["LIB"] ?? string.Empty);
        // Спускаемся ещё глубже — в объект "DBConfig" внутри выбранного элемента DBDriver[dbType]
        IConfigurationSection dbConfig = driverSection.GetSection("DBConfig");

        // ToLowerInvariant() переводит строку в нижний регистр ("SQLite" -> "sqlite") независимо от региональных настроек Windows.
        // switch-выражение выбирает, какой драйвер создать; '_' означает «любое другое значение» (неподдерживаемое имя -> ошибка).
        return libName.ToLowerInvariant() switch
        {
            "sqlite" => CreateSqliteDatabase(dbConfig),
            "mariadb" => CreateMariaDbDatabase(dbConfig),
            _ => throw new InvalidOperationException($"Неподдерживаемый драйвер в LIB: {driverSection["LIB"]}")
        };
    }

    // Проверяет путь к файлу БД в DBConfig:Location и создаёт драйвер SQLite
    private static SqliteDatabase CreateSqliteDatabase(IConfigurationSection dbConfig)
    {
        // Читаем поле "Location" из блока DBConfig ('string?' означает, что значение может быть null, если ключа нет в JSON)
        string? location = dbConfig["Location"];
        // IsNullOrWhiteSpace проверяет, что строка не null, не пустая "" и не состоит из одних пробелов
        if (string.IsNullOrWhiteSpace(location))
        {
            throw new InvalidOperationException("В config/config.json не указан путь к файлу SQLite (DBConfig:Location).");
        }

        // Создаём SqliteDatabase, передавая строку подключения вида "Data Source=Base.db"
        return new SqliteDatabase($"Data Source={location}");
    }

    // Проверяет параметры подключения к серверу и создаёт драйвер MariaDB
    private static MariaDbDatabase CreateMariaDbDatabase(IConfigurationSection dbConfig)
    {
        // Читаем адрес сервера из DBConfig:Server
        string? server = dbConfig["Server"];
        if (string.IsNullOrWhiteSpace(server))
        {
            throw new InvalidOperationException("В config/config.json не указан адрес сервера MariaDB (DBConfig:Server).");
        }

        // Читаем имя базы данных из DBConfig:Database
        string? database = dbConfig["Database"];
        if (string.IsNullOrWhiteSpace(database))
        {
            throw new InvalidOperationException("В config/config.json не указано имя базы MariaDB (DBConfig:Database).");
        }

        // Тернарный оператор 'условие ? если_да : если_нет': если Port не задан, берём стандартный "3306";
        // восклицательный знак '!' в конце dbConfig["Port"]! говорит компилятору: «мы уже проверили выше, здесь точно не null».
        string port = string.IsNullOrWhiteSpace(dbConfig["Port"]) ? "3306" : dbConfig["Port"]!;
        // Если User или Password не указаны в JSON (null), оператор '??' подставит пустую строку ""
        string user = dbConfig["User"] ?? string.Empty;
        string password = dbConfig["Password"] ?? string.Empty;

        // Собираем итоговую строку подключения и создаём MariaDbDatabase
        return new MariaDbDatabase($"Server={server};Port={port};Database={database};User ID={user};Password={password};");
    }
}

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
        // Загружаем config/config.json из папки, где лежит собранный API (AppContext.BaseDirectory)
        IConfiguration config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("config/config.json", optional: false, reloadOnChange: false)
            .Build();

        // Читаем числовой индекс выбранной БД из параметра DBType (0, 1, ...)
        int dbType = config.GetValue<int?>("DBType")
            ?? throw new InvalidOperationException("В конфигурации (config/config.json) не указан параметр DBType.");

        // Берём нужный элемент массива DBDriver по индексу (например, "DBDriver:0" или "DBDriver:1")
        IConfigurationSection driverSection = config.GetSection($"DBDriver:{dbType}");
        if (!driverSection.Exists())
        {
            throw new InvalidOperationException($"В config/config.json не найден элемент DBDriver[{dbType}].");
        }

        // Определяем имя драйвера по полю LIB (отбрасываем расширение .dll: "SQLite.dll" -> "sqlite")
        string libName = Path.GetFileNameWithoutExtension(driverSection["LIB"] ?? string.Empty);
        // Берём вложенную секцию с настройками подключения DBConfig
        IConfigurationSection dbConfig = driverSection.GetSection("DBConfig");

        // В зависимости от драйвера создаём и возвращаем конкретный класс базы данных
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
        string? location = dbConfig["Location"];
        if (string.IsNullOrWhiteSpace(location))
        {
            throw new InvalidOperationException("В config/config.json не указан путь к файлу SQLite (DBConfig:Location).");
        }

        return new SqliteDatabase($"Data Source={location}");
    }

    // Проверяет параметры подключения к серверу и создаёт драйвер MariaDB
    private static MariaDbDatabase CreateMariaDbDatabase(IConfigurationSection dbConfig)
    {
        string? server = dbConfig["Server"];
        if (string.IsNullOrWhiteSpace(server))
        {
            throw new InvalidOperationException("В config/config.json не указан адрес сервера MariaDB (DBConfig:Server).");
        }

        string? database = dbConfig["Database"];
        if (string.IsNullOrWhiteSpace(database))
        {
            throw new InvalidOperationException("В config/config.json не указано имя базы MariaDB (DBConfig:Database).");
        }

        // Если порт, пользователь или пароль не указаны — подставляем стандартные значения
        string port = string.IsNullOrWhiteSpace(dbConfig["Port"]) ? "3306" : dbConfig["Port"]!;
        string user = dbConfig["User"] ?? string.Empty;
        string password = dbConfig["Password"] ?? string.Empty;

        return new MariaDbDatabase($"Server={server};Port={port};Database={database};User ID={user};Password={password};");
    }
}

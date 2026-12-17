// Подключаем Singleton DAO из папки Singletons и общий интерфейс БД (IDatabase)
using MyAPP.API.Singletons;
using MyAPP.Common.DB.IDBUnits;

// Создаём строитель веб-приложения ASP.NET Core (читает appsettings.json, аргументы args и настраивает сервисы)
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
// Подключаем генерацию OpenAPI-документации (описание маршрутов API)
builder.Services.AddOpenApi();
// Регистрируем контроллеры из папки Controllers в контейнере сервисов
builder.Services.AddControllers();

// Получаем выбранную БД через Singleton DAO (он сам читает config/config.json, загружает нужную DLL и создаёт IDatabase)
IDatabase database = DAO.Instance;

// Регистрируем выбранную БД в контейнере зависимостей (DI) как Singleton — один общий экземпляр IDatabase на всё время работы сервера
builder.Services.AddSingleton<IDatabase>(database);

// Собираем готовое веб-приложение из настроенного builder
var app = builder.Build();

// Освобождение ресурсов БД при остановке приложения (подписываемся на событие ApplicationStopping через лямбду '() => { ... }')
app.Lifetime.ApplicationStopping.Register(() =>
{
    database.Release();
});

// Configure the HTTP request pipeline.
// В режиме разработки (Development) открываем маршрут для просмотра OpenAPI-схемы
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Автоматически перенаправляем HTTP-запросы на защищённый HTTPS
app.UseHttpsRedirection();

// Тестовый массив и маршрут /weatherforecast, оставшиеся от стандартного шаблона ASP.NET Core Web API
var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

// Регистрация GET-эндпоинта Minimal API: при запросе на /weatherforecast выполняется переданная лямбда-функция
app.MapGet("/weatherforecast", () =>
{
    var forecast = Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

// Инициализация структуры таблиц БД до приёма HTTP-запросов
database.Initialize();

// Подключаем маршруты всех контроллеров из папки Controllers (атрибуты [Route], [HttpGet], [HttpPost] и др.)
app.MapControllers();

// Запускаем веб-сервер и начинаем слушать входящие HTTP-запросы (блокирует поток до завершения программы)
app.Run();

// Короткое объявление типа-записи (record) для тестового прогноза погоды; '=>' вычисляет температуру в Фаренгейтах при каждом чтении
record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}

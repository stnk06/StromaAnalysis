using Microsoft.Extensions.Configuration;
using System.Configuration;
using System.IO;

namespace StromaAnalysis;
/// <summary>
/// Статический класс для доступа к конфигурации из appsettings.json.
/// </summary>
public static class AppConfig
{
    /// <summary>
    /// Экземпляр конфигурации, который читает appsettings.json.
    /// </summary>
    public static IConfiguration Configuration { get; }

    static AppConfig()
    {
        // Построение конфигурации
        Configuration = new ConfigurationBuilder()
            // Указываем, что базовый путь - это папка, где лежит .exe
            .SetBasePath(Directory.GetCurrentDirectory())
            // Указываем, какой файл читать
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .Build();
    }

    /// <summary>
    /// Вспомогательный метод для быстрого получения строки подключения к БД.
    /// </summary>
    public static string GetConnectionString()
    {
        return Configuration.GetConnectionString("DefaultConnection")!;
    }

    /// <summary>
    /// Вспомогательный метод для получения настроек приложения.
    /// </summary>
    public static string GetAppName()
    {
        return Configuration["AppSettings:AppName"] ?? "Default App Name";
    }
}
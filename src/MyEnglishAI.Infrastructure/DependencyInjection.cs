using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MyEnglishAI.Application.Abstractions;
using MyEnglishAI.Infrastructure.Ai;
using MyEnglishAI.Infrastructure.Persistence;

namespace MyEnglishAI.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default");
        services.AddDbContextFactory<AppDbContext>(o =>
            o.UseSqlite(string.IsNullOrWhiteSpace(connectionString) ? DefaultConnectionString() : connectionString));

        services.AddOptions<ClaudeOptions>().BindConfiguration(ClaudeOptions.SectionName);

        return services
            .AddSingleton<IEnglishCoach, ClaudeEnglishCoach>()
            .AddSingleton<DatabaseInitializer>()
            .AddScoped<IVocabularyRepository, VocabularyRepository>()
            .AddScoped<IPronunciationRepository, PronunciationRepository>()
            .AddScoped<IReviewRepository, ReviewRepository>()
            .AddScoped<IStudyLogRepository, StudyLogRepository>()
            .AddScoped<IWritingRepository, WritingRepository>()
            .AddScoped<IConversationRepository, ConversationRepository>();
    }

    /// <summary>Learning data lives outside the source folder so cleaning the repository cannot delete it.</summary>
    private static string DefaultConnectionString()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create),
            "MyEnglishAI");
        Directory.CreateDirectory(folder);
        return new SqliteConnectionStringBuilder { DataSource = Path.Combine(folder, "myenglish.db") }.ToString();
    }
}

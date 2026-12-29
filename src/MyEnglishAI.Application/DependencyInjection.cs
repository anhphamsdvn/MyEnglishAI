using Microsoft.Extensions.DependencyInjection;
using MyEnglishAI.Application.Conversations;
using MyEnglishAI.Application.Dashboard;
using MyEnglishAI.Application.Pronunciation;
using MyEnglishAI.Application.Quizzes;
using MyEnglishAI.Application.Reviews;
using MyEnglishAI.Application.Vocabulary;
using MyEnglishAI.Application.Writing;

namespace MyEnglishAI.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) => services
        .AddSingleton(TimeProvider.System)
        .AddScoped<VocabularyService>()
        .AddScoped<ReviewService>()
        .AddScoped<QuizService>()
        .AddScoped<SpellingService>()
        .AddScoped<WordFamilyService>()
        .AddScoped<WordPartService>()
        .AddScoped<DrillService>()
        .AddScoped<WritingService>()
        .AddScoped<ConversationService>()
        .AddScoped<DashboardService>();
}

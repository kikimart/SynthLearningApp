using SynthLearningApp.Audio;
namespace SynthLearningApp;
public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
#if ANDROID
        builder.Services.AddSingleton<ISynthEngine, AndroidSynthEngine>();
#elif WINDOWS
        builder.Services.AddSingleton<ISynthEngine, WindowsSynthEngine>();
#else
#error Unsupported target platform. Add an ISynthEngine implementation.
#endif
        builder.Services.AddSingleton<MainPage>();
        builder.Services.AddSingleton<Lesson2Page>();
        builder.Services.AddSingleton<LessonCatalogPage>();
        builder.Services.AddSingleton<SynthStudioPage>();
        return builder.Build();
    }
}

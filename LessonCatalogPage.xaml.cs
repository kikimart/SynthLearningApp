using SynthLearningApp.Core;
using SynthLearningApp.Audio;

namespace SynthLearningApp;

public partial class LessonCatalogPage : ContentPage
{
    private readonly ISynthEngine _synth;

    public LessonCatalogPage(ISynthEngine synth)
    {
        _synth = synth;
        InitializeComponent();
        LessonCollection.ItemsSource = LessonCatalog.All;
    }

    private async void OnLessonSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not LessonDefinition lesson) return;
        LessonCollection.SelectedItem = null;

        if (lesson.Number == 1)
        {
            await Navigation.PopToRootAsync();
            return;
        }

        await Navigation.PushAsync(new LessonDetailPage(lesson, _synth));
    }
}

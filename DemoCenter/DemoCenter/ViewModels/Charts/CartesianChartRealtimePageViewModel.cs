using System.Collections.ObjectModel;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using DemoCenter.ViewModels.DataAdapters;

namespace DemoCenter.ViewModels;

public partial class CartesianChartRealtimePageViewModel : ChartsPageViewModel
{
    static readonly Color[] colors = new[]
    {
        Color.FromArgb(255, 255, 90, 95),
        Color.FromArgb(255, 255, 176, 32),
        Color.FromArgb(255, 79, 195, 247),
        Color.FromArgb(255, 179, 136, 255),
        Color.FromArgb(255, 52, 211, 153),
        Color.FromArgb(255, 244, 114, 182)
    };
    
    readonly DispatcherTimer timer = new(DispatcherPriority.Background);
    readonly RealtimeDataGenerator generator = new(6, 500, 35);

    [ObservableProperty] ObservableCollection<SeriesViewModel> series = new();
    
    public CartesianChartRealtimePageViewModel()
    {
        generator.GenerateInitialData();
        timer.Tick += (_, _) => generator.UpdateAdapters(); 
        timer.Interval = TimeSpan.FromMilliseconds(2);

        for (int i = 0; i < generator.Adapters.Length; i++)
            series.Add(new SeriesViewModel { Color = colors[i], DataAdapter = generator.Adapters[i] });
    }
    public void Start()
    {
        generator.Start();
        timer.Start();
    }
    public void Stop()
    {
        generator.Stop();
        timer.Stop();
    }
}

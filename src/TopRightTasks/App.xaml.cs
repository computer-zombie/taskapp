using Microsoft.UI.Xaml;
using TopRightTasks.Services;
using TopRightTasks.ViewModels;

namespace TopRightTasks;

public partial class App : Application
{
    private MainWindow? _window;

    public static DatabaseService Db { get; private set; } = null!;
    public static SchedulerService Scheduler { get; private set; } = null!;
    public static SoundService Sound { get; private set; } = null!;
    public static MainViewModel ViewModel { get; private set; } = null!;

    public App() => InitializeComponent();

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var queue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();

        Db = new DatabaseService();
        Sound = new SoundService(Db.GetSetting("sound_path"));
        Scheduler = new SchedulerService(queue);
        ViewModel = new MainViewModel(Db, Scheduler, Sound, queue);

        _window = new MainWindow();
        _window.Activate();
    }
}
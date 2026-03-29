using Microsoft.UI.Xaml;

namespace CommandCenter.App;

public partial class App : Application
{
    private readonly AppBootstrapper _bootstrapper;
    private MainWindow? _window;

    public App()
    {
        InitializeComponent();
        _bootstrapper = new AppBootstrapper();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _window = new MainWindow();
        _window.Initialize(_bootstrapper);
        _window.Activate();
    }
}

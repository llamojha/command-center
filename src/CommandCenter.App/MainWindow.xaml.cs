using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace CommandCenter.App;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    public ViewModels.MainWindowViewModel? ViewModel { get; private set; }

    public void Initialize(AppBootstrapper bootstrapper)
    {
        ViewModel = bootstrapper.CreateMainWindowViewModel();

        if (Content is FrameworkElement root)
        {
            root.DataContext = ViewModel;
        }

        Activated += OnActivated;
        Closed += OnClosed;
    }

    private async void OnActivated(object sender, WindowActivatedEventArgs args)
    {
        Activated -= OnActivated;
        try
        {
            if (ViewModel is not null)
            {
                await ViewModel.InitializeAsync();
            }
        }
        catch
        {
        }
    }

    private async void OnClosed(object sender, WindowEventArgs args)
    {
        try
        {
            if (ViewModel is not null)
            {
                await ViewModel.DisposeAsync();
            }
        }
        catch
        {
        }
    }

    private async void SpeechButton_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        try
        {
            if (sender is UIElement element)
            {
                element.CapturePointer(e.Pointer);
            }

            if (ViewModel is not null)
            {
                await ViewModel.StartPushToTalkAsync();
            }
        }
        catch
        {
        }
    }

    private async void SpeechButton_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        try
        {
            if (sender is UIElement element)
            {
                element.ReleasePointerCaptures();
            }

            if (ViewModel is not null)
            {
                await ViewModel.StopPushToTalkAsync();
            }
        }
        catch
        {
        }
    }

    private async void PickWorkspaceButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var folderPicker = new FolderPicker();
            folderPicker.FileTypeFilter.Add("*");
            InitializeWithWindow.Initialize(folderPicker, WindowNative.GetWindowHandle(this));

            var folder = await folderPicker.PickSingleFolderAsync();
            if (folder is not null && ViewModel is not null)
            {
                await ViewModel.AddWorkspaceAsync(folder.Path);
            }
        }
        catch
        {
        }
    }
}

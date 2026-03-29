using CommandCenter.App.ViewModels;
using CommandCenter.Core.Abstractions;
using CommandCenter.Infrastructure.Integrations;
using CommandCenter.Infrastructure.Security;
using CommandCenter.Infrastructure.Speech;
using CommandCenter.Infrastructure.Storage;
using CommandCenter.Infrastructure.Terminal;

namespace CommandCenter.App;

public sealed class AppBootstrapper
{
    private readonly AppDataPaths _paths = new();
    private readonly IStorageService _storageService;
    private readonly ISettingsService _settingsService;
    private readonly ISpeechService _speechService;
    private readonly ITerminalService _terminalService;
    private readonly IWorkspaceService _workspaceService;
    private readonly ISessionService _sessionService;
    private readonly IRuntimeHistoryService _runtimeHistoryService;
    private readonly IOneNoteService _oneNoteService;
    private readonly IGitProviderService _gitProviderService;
    private readonly ISecureTokenStore _secureTokenStore;
    private readonly IAgentRunnerService _agentRunnerService;
    private readonly IToolProviderCatalog _toolProviderCatalog;

    public AppBootstrapper()
    {
        _storageService = new SqliteStorageService(_paths);
        _settingsService = new SettingsService(_storageService);
        _speechService = new WindowsSpeechService();
        _terminalService = new ProcessTerminalService();
        _workspaceService = new WorkspaceService(_paths, _settingsService);
        _sessionService = new SqliteSessionService(_storageService);
        _runtimeHistoryService = new SqliteRuntimeHistoryService(_storageService);
        _oneNoteService = new OneNoteGraphService();
        _gitProviderService = new GitHubProviderService();
        _secureTokenStore = new WindowsCredentialLockerTokenStore();
        _agentRunnerService = new ExternalCliAgentRunnerService();
        _toolProviderCatalog = new ToolProviderCatalog(_speechService, _oneNoteService, _gitProviderService);
    }

    public MainWindowViewModel CreateMainWindowViewModel()
    {
        return new MainWindowViewModel(
            _paths,
            _storageService,
            _settingsService,
            _speechService,
            _terminalService,
            _workspaceService,
            _sessionService,
            _runtimeHistoryService,
            _oneNoteService,
            _gitProviderService,
            _secureTokenStore,
            _agentRunnerService,
            _toolProviderCatalog);
    }
}

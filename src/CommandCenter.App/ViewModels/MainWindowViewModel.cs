using System.Collections.ObjectModel;
using System.Text;
using CommandCenter.App.ViewModels.Support;
using CommandCenter.Core.Abstractions;
using CommandCenter.Core.Models;
using CommandCenter.Infrastructure.Storage;

namespace CommandCenter.App.ViewModels;

public sealed class MainWindowViewModel : ObservableObject, IAsyncDisposable
{
    private readonly AppDataPaths _paths;
    private readonly IStorageService _storageService;
    private readonly ISettingsService _settingsService;
    private readonly ISpeechService _speechService;
    private readonly ITerminalService _terminalService;
    private readonly IWorkspaceService _workspaceService;
    private readonly ISessionService _sessionService;
    private readonly IRuntimeHistoryService _runtimeHistoryService;
    private readonly IAgentRunnerService _agentRunnerService;
    private readonly IToolProviderCatalog _toolProviderCatalog;
    private readonly SynchronizationContext? _syncContext;
    private readonly StringBuilder _terminalTranscriptBuilder = new();

    private AppSettings _settings = new();
    private bool _initialized;
    private AgentProviderAvailability? _selectedAgent;
    private WorkspaceDefinition? _selectedWorkspace;
    private ConversationSession? _selectedSession;
    private TerminalProfile? _selectedTerminalProfile;
    private string _draftPrompt = string.Empty;
    private string _terminalInput = string.Empty;
    private string _terminalTranscript = "No active terminal session.";
    private string _statusText = "Starting...";
    private string _storageText = string.Empty;
    private string _workspaceText = string.Empty;
    private string _headerText = "Native shell, speech, and provider seams are ready for expansion.";
    private string _agentContextText = "Agent: none selected";
    private string _sessionActivityText = "No persisted session activity yet.";
    private string _sessionTitleDraft = string.Empty;
    private string _speechStatusText = "Speech: checking";
    private string _speechActionText = "Hold to talk";
    private bool _speechRecognitionAvailable;
    private string _terminalStatusText = "Terminal host idle.";
    private bool _isListening;
    private IAgentRunSession? _activeAgentRunSession;
    private string? _activeAgentRunConversationSessionId;
    private string? _activeAgentRunRecordId;
    private ITerminalSession? _activeTerminalSession;
    private string? _activeTerminalConversationSessionId;
    private string? _activeTerminalRunRecordId;

    public MainWindowViewModel(
        AppDataPaths paths,
        IStorageService storageService,
        ISettingsService settingsService,
        ISpeechService speechService,
        ITerminalService terminalService,
        IWorkspaceService workspaceService,
        ISessionService sessionService,
        IRuntimeHistoryService runtimeHistoryService,
        IOneNoteService oneNoteService,
        IGitProviderService gitProviderService,
        ISecureTokenStore secureTokenStore,
        IAgentRunnerService agentRunnerService,
        IToolProviderCatalog toolProviderCatalog)
    {
        _paths = paths;
        _storageService = storageService;
        _settingsService = settingsService;
        _speechService = speechService;
        _terminalService = terminalService;
        _workspaceService = workspaceService;
        _sessionService = sessionService;
        _runtimeHistoryService = runtimeHistoryService;
        _agentRunnerService = agentRunnerService;
        _toolProviderCatalog = toolProviderCatalog;
        _syncContext = SynchronizationContext.Current;

        _ = oneNoteService;
        _ = gitProviderService;
        _ = secureTokenStore;

        SendPromptCommand = new AsyncRelayCommand(
            SendPromptAsync,
            () => !string.IsNullOrWhiteSpace(DraftPrompt),
            HandleCommandException);
        SpeakDraftCommand = new AsyncRelayCommand(
            SpeakDraftAsync,
            () => !string.IsNullOrWhiteSpace(DraftPrompt),
            HandleCommandException);
        SpeakLatestAssistantMessageCommand = new AsyncRelayCommand(
            SpeakLatestAssistantMessageAsync,
            () => Messages.LastOrDefault(x => x.IsFromAssistant) is not null,
            HandleCommandException);
        NewSessionCommand = new AsyncRelayCommand(
            CreateSessionAsync,
            () => SelectedWorkspace is not null,
            HandleCommandException);
        RenameSessionCommand = new AsyncRelayCommand(
            RenameSelectedSessionAsync,
            () => CanRenameSelectedSession(),
            HandleCommandException);
        DeleteSessionCommand = new AsyncRelayCommand(
            DeleteSelectedSessionAsync,
            () => SelectedSession is not null && Sessions.Count > 1 && SelectedSession.Id != _activeAgentRunConversationSessionId,
            HandleCommandException);
        CancelAgentRunCommand = new AsyncRelayCommand(
            CancelAgentRunAsync,
            () => _activeAgentRunSession is not null,
            HandleCommandException);
        StartTerminalCommand = new AsyncRelayCommand(
            StartTerminalAsync,
            () => SelectedTerminalProfile is not null,
            HandleCommandException);
        SendTerminalInputCommand = new AsyncRelayCommand(
            SendTerminalInputAsync,
            () => _activeTerminalSession is not null && !string.IsNullOrWhiteSpace(TerminalInput),
            HandleCommandException);
    }

    public ObservableCollection<AgentProviderAvailability> AgentProviders { get; } = [];

    public ObservableCollection<WorkspaceDefinition> Workspaces { get; } = [];

    public ObservableCollection<ConversationSession> Sessions { get; } = [];

    public ObservableCollection<ToolProviderDescriptor> ToolProviders { get; } = [];

    public ObservableCollection<ConversationMessage> Messages { get; } = [];

    public ObservableCollection<TerminalProfile> TerminalProfiles { get; } = [];

    public AsyncRelayCommand SendPromptCommand { get; }

    public AsyncRelayCommand SpeakDraftCommand { get; }

    public AsyncRelayCommand SpeakLatestAssistantMessageCommand { get; }

    public AsyncRelayCommand NewSessionCommand { get; }

    public AsyncRelayCommand RenameSessionCommand { get; }

    public AsyncRelayCommand DeleteSessionCommand { get; }

    public AsyncRelayCommand CancelAgentRunCommand { get; }

    public AsyncRelayCommand StartTerminalCommand { get; }

    public AsyncRelayCommand SendTerminalInputCommand { get; }

    public AgentProviderAvailability? SelectedAgent
    {
        get => _selectedAgent;
        set
        {
            if (SetProperty(ref _selectedAgent, value))
            {
                _settings.PreferredAgentId = value?.Provider.Id;
                UpdateHeaderText();
                SendPromptCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public WorkspaceDefinition? SelectedWorkspace
    {
        get => _selectedWorkspace;
        set
        {
            if (SetProperty(ref _selectedWorkspace, value))
            {
                _settings.ActiveWorkspaceId = value?.Id;
                NewSessionCommand.RaiseCanExecuteChanged();
                DeleteSessionCommand.RaiseCanExecuteChanged();
                RenameSessionCommand.RaiseCanExecuteChanged();
                UpdateHeaderText();
                _ = LoadSessionsForWorkspaceAsync(value);
                _ = PersistSettingsAsync();
            }
        }
    }

    public ConversationSession? SelectedSession
    {
        get => _selectedSession;
        set
        {
            if (SetProperty(ref _selectedSession, value))
            {
                SessionTitleDraft = value?.Title ?? string.Empty;
                if (_selectedWorkspace is not null)
                {
                    if (value is null)
                    {
                        _settings.ActiveSessionIdsByWorkspace.Remove(_selectedWorkspace.Id);
                    }
                    else
                    {
                        _settings.ActiveSessionIdsByWorkspace[_selectedWorkspace.Id] = value.Id;
                    }
                }

                DeleteSessionCommand.RaiseCanExecuteChanged();
                RenameSessionCommand.RaiseCanExecuteChanged();
                UpdateHeaderText();
                _ = LoadMessagesForSessionAsync(value);
                _ = PersistSettingsAsync();
            }
        }
    }

    public TerminalProfile? SelectedTerminalProfile
    {
        get => _selectedTerminalProfile;
        set
        {
            if (SetProperty(ref _selectedTerminalProfile, value))
            {
                _settings.PreferredTerminalProfileId = value?.Id;
                StartTerminalCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string DraftPrompt
    {
        get => _draftPrompt;
        set
        {
            if (SetProperty(ref _draftPrompt, value))
            {
                SendPromptCommand.RaiseCanExecuteChanged();
                SpeakDraftCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string TerminalInput
    {
        get => _terminalInput;
        set
        {
            if (SetProperty(ref _terminalInput, value))
            {
                SendTerminalInputCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string TerminalTranscript
    {
        get => _terminalTranscript;
        private set => SetProperty(ref _terminalTranscript, value);
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public string StorageText
    {
        get => _storageText;
        private set => SetProperty(ref _storageText, value);
    }

    public string HeaderText
    {
        get => _headerText;
        private set => SetProperty(ref _headerText, value);
    }

    public string AgentContextText
    {
        get => _agentContextText;
        private set => SetProperty(ref _agentContextText, value);
    }

    public string SessionActivityText
    {
        get => _sessionActivityText;
        private set => SetProperty(ref _sessionActivityText, value);
    }

    public string WorkspaceText
    {
        get => _workspaceText;
        private set => SetProperty(ref _workspaceText, value);
    }

    public string SessionTitleDraft
    {
        get => _sessionTitleDraft;
        set
        {
            if (SetProperty(ref _sessionTitleDraft, value))
            {
                RenameSessionCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string SpeechStatusText
    {
        get => _speechStatusText;
        private set => SetProperty(ref _speechStatusText, value);
    }

    public string SpeechActionText
    {
        get => _speechActionText;
        private set => SetProperty(ref _speechActionText, value);
    }

    public bool AutoSpeakResponses
    {
        get => _settings.AutoSpeakResponses;
        set
        {
            if (_settings.AutoSpeakResponses == value)
            {
                return;
            }

            _settings.AutoSpeakResponses = value;
            RaisePropertyChanged();
            _ = PersistSettingsAsync();
        }
    }

    public bool IsListening
    {
        get => _isListening;
        private set => SetProperty(ref _isListening, value);
    }

    public bool SpeechRecognitionAvailable
    {
        get => _speechRecognitionAvailable;
        private set => SetProperty(ref _speechRecognitionAvailable, value);
    }

    public string TerminalStatusText
    {
        get => _terminalStatusText;
        private set => SetProperty(ref _terminalStatusText, value);
    }

    public async Task InitializeAsync()
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        StatusText = "Initializing storage, providers, and shell profiles...";

        await _storageService.InitializeAsync();
        _settings = await _settingsService.LoadAsync();

        var speechCapabilities = await _speechService.GetCapabilitiesAsync();
        SpeechRecognitionAvailable = speechCapabilities.SpeechRecognitionAvailable;
        SpeechStatusText = speechCapabilities.SpeechRecognitionAvailable ? "Speech ready" : "TTS ready / STT limited";
        SpeechActionText = speechCapabilities.SpeechRecognitionAvailable ? "Hold to talk" : "Speech input unavailable";
        RaisePropertyChanged(nameof(AutoSpeakResponses));

        await _workspaceService.EnsureDefaultWorkspaceAsync();
        var workspaces = await _workspaceService.GetWorkspacesAsync();
        ResetCollection(Workspaces, workspaces);
        SelectedWorkspace = Workspaces.FirstOrDefault(x => x.Id == _settings.ActiveWorkspaceId)
            ?? Workspaces.FirstOrDefault();

        var agentProviders = await _agentRunnerService.GetProvidersAsync();
        ResetCollection(AgentProviders, agentProviders);
        SelectedAgent = AgentProviders.FirstOrDefault(x => x.Provider.Id == _settings.PreferredAgentId)
            ?? AgentProviders.FirstOrDefault(x => x.IsAvailable)
            ?? AgentProviders.FirstOrDefault();

        var toolProviders = await _toolProviderCatalog.GetToolsAsync();
        ResetCollection(ToolProviders, toolProviders);

        var terminalProfiles = await _terminalService.GetProfilesAsync();
        ResetCollection(TerminalProfiles, terminalProfiles);
        SelectedTerminalProfile = TerminalProfiles.FirstOrDefault(x => x.Id == _settings.PreferredTerminalProfileId)
            ?? TerminalProfiles.FirstOrDefault(x => x.IsAvailable)
            ?? TerminalProfiles.FirstOrDefault();

        StorageText = $"SQLite: {_paths.DatabasePath}";
        StatusText = "Ready. Graceful fallback paths are active for missing integrations.";
        SpeakLatestAssistantMessageCommand.RaiseCanExecuteChanged();
        UpdateHeaderText();
    }

    public async ValueTask DisposeAsync()
    {
        await PersistSettingsAsync();
        await DisposeActiveAgentRunAsync();
        await DisposeActiveSessionAsync();
    }

    private async Task SendPromptAsync()
    {
        var session = await EnsureSelectedSessionAsync();
        if (session is null)
        {
            StatusText = "Select a workspace session before sending a prompt.";
            return;
        }

        var prompt = DraftPrompt.Trim();
        if (string.IsNullOrWhiteSpace(prompt))
        {
            return;
        }

        await AddMessageAsync(new ConversationMessage
        {
            Author = "You",
            Body = prompt,
            IsFromAssistant = false
        }, session);

        if (SelectedAgent is null)
        {
            await AddMessageAsync(new ConversationMessage
            {
                Author = "Assistant",
                Body = "No agent provider is selected. The adapter model is in place, but no provider can be used until one is chosen.",
                IsFromAssistant = true
            }, session);
            DraftPrompt = string.Empty;
            return;
        }

        if (!SelectedAgent.IsAvailable)
        {
            await AddMessageAsync(new ConversationMessage
            {
                Author = "Assistant",
                Body = SelectedAgent.StatusMessage,
                IsFromAssistant = true
            }, session);
            StatusText = $"Agent unavailable: {SelectedAgent.Provider.DisplayName}";
            DraftPrompt = string.Empty;
            return;
        }

        await DisposeActiveAgentRunAsync();

        var runSession = await _agentRunnerService.CreateRunAsync(
            SelectedAgent.Provider,
            prompt,
            SelectedWorkspace?.RootPath);

        var runRecord = await _runtimeHistoryService.StartAgentRunAsync(
            session.Id,
            SelectedAgent.Provider,
            prompt,
            SelectedWorkspace?.RootPath);

        _activeAgentRunSession = runSession;
        _activeAgentRunConversationSessionId = session.Id;
        _activeAgentRunRecordId = runRecord.Id;
        _activeAgentRunSession.OutputReceived += OnAgentRunOutputReceived;
        _activeAgentRunSession.StateChanged += OnAgentRunStateChanged;
        CancelAgentRunCommand.RaiseCanExecuteChanged();
        DeleteSessionCommand.RaiseCanExecuteChanged();

        DraftPrompt = string.Empty;
        StatusText = $"Agent run started: {SelectedAgent.Provider.DisplayName}";

        try
        {
            await runSession.StartAsync();
            await runSession.Completion;
        }
        catch (Exception ex)
        {
            if (!string.IsNullOrWhiteSpace(_activeAgentRunRecordId))
            {
                await _runtimeHistoryService.CompleteAgentRunAsync(_activeAgentRunRecordId, "Failed", null);
            }

            await PersistAgentRunMessageAsync(new ConversationMessage
            {
                Author = $"{SelectedAgent.Provider.DisplayName} Error",
                Body = ex.Message,
                IsFromAssistant = true
            }, session.Id);
            await _runtimeHistoryService.RecordLogAsync(session.Id, "agent", "error", ex.Message);
            StatusText = $"Agent run failed: {ex.Message}";
        }
        finally
        {
            await RefreshSelectedSessionActivityAsync(session.Id);
            await DisposeActiveAgentRunAsync();
        }

        await PersistSettingsAsync();
    }

    private async Task SpeakDraftAsync()
    {
        await SpeakTextAsync(DraftPrompt, "Draft spoken.");
    }

    private async Task SpeakLatestAssistantMessageAsync()
    {
        var latestMessage = Messages.LastOrDefault(x => x.IsFromAssistant);
        if (latestMessage is null)
        {
            return;
        }

        await SpeakTextAsync(latestMessage.Body, "Latest assistant reply spoken.");
    }

    private async Task CancelAgentRunAsync()
    {
        if (_activeAgentRunSession is null)
        {
            return;
        }

        await _activeAgentRunSession.CancelAsync();
    }

    private async Task StartTerminalAsync()
    {
        var session = await EnsureSelectedSessionAsync();
        if (session is null)
        {
            StatusText = "Select a workspace session before starting a terminal.";
            return;
        }

        if (SelectedTerminalProfile is null)
        {
            return;
        }

        if (!SelectedTerminalProfile.IsAvailable)
        {
            TerminalStatusText = SelectedTerminalProfile.StatusMessage;
            return;
        }

        await DisposeActiveSessionAsync();

        _terminalTranscriptBuilder.Clear();
        AppendTerminalLine($"[{DateTimeOffset.Now:HH:mm:ss}] Starting {SelectedTerminalProfile.DisplayName} ({SelectedTerminalProfile.PreferredHostingMode})...");

        try
        {
            _activeTerminalSession = await _terminalService.CreateSessionAsync(
                SelectedTerminalProfile,
                SelectedWorkspace?.RootPath);
            var terminalRun = await _runtimeHistoryService.StartTerminalRunAsync(
                session.Id,
                _activeTerminalSession.Id,
                SelectedTerminalProfile,
                SelectedWorkspace?.RootPath);
            _activeTerminalConversationSessionId = session.Id;
            _activeTerminalRunRecordId = terminalRun.Id;
            _activeTerminalSession.OutputReceived += OnTerminalOutputReceived;
            _activeTerminalSession.StateChanged += OnTerminalStateChanged;
            await _activeTerminalSession.StartAsync();

            TerminalStatusText = $"Active session: {SelectedTerminalProfile.DisplayName}";
            StatusText = $"Terminal session started: {SelectedTerminalProfile.DisplayName}";
            await _runtimeHistoryService.RecordLogAsync(session.Id, "terminal", "info", TerminalStatusText);
            await PersistSettingsAsync();
            SendTerminalInputCommand.RaiseCanExecuteChanged();
        }
        catch (Exception ex)
        {
            AppendTerminalLine($"[Failed] {ex.Message}");
            TerminalStatusText = $"Failed to start {SelectedTerminalProfile.DisplayName}.";
            StatusText = $"Terminal start failed: {ex.Message}";
            await _runtimeHistoryService.RecordLogAsync(session.Id, "terminal", "error", ex.Message);
            if (!string.IsNullOrWhiteSpace(_activeTerminalRunRecordId))
            {
                await _runtimeHistoryService.CompleteTerminalRunAsync(_activeTerminalRunRecordId, "Failed", null);
            }
            await RefreshSelectedSessionActivityAsync(session.Id);
            await DisposeActiveSessionAsync();
        }
    }

    private async Task SendTerminalInputAsync()
    {
        if (_activeTerminalSession is null || string.IsNullOrWhiteSpace(TerminalInput))
        {
            return;
        }

        var input = TerminalInput;
        AppendTerminalLine($"> {input}");
        TerminalInput = string.Empty;
        if (!string.IsNullOrWhiteSpace(_activeTerminalRunRecordId))
        {
            await _runtimeHistoryService.AppendTerminalOutputAsync(_activeTerminalRunRecordId, $"> {input}", isError: false);
        }
        await _activeTerminalSession.WriteInputAsync(input);
        SendTerminalInputCommand.RaiseCanExecuteChanged();
    }

    private void OnTerminalOutputReceived(object? sender, TerminalOutputReceivedEventArgs args)
    {
        PostToUi(() => _ = HandleTerminalOutputAsync(args));
    }

    private void OnAgentRunOutputReceived(object? sender, AgentRunOutputReceivedEventArgs args)
    {
        PostToUi(() => _ = HandleAgentRunOutputAsync(args));
    }

    private void OnAgentRunStateChanged(object? sender, AgentRunStateChangedEventArgs args)
    {
        PostToUi(() => _ = HandleAgentRunStateChangedAsync(args));
    }

    private async Task HandleTerminalOutputAsync(TerminalOutputReceivedEventArgs args)
    {
        AppendTerminalLine(args.IsError ? $"! {args.Text}" : args.Text);

        if (!string.IsNullOrWhiteSpace(_activeTerminalRunRecordId))
        {
            await _runtimeHistoryService.AppendTerminalOutputAsync(_activeTerminalRunRecordId, args.Text, args.IsError);
        }
    }

    private void OnTerminalStateChanged(object? sender, TerminalSessionStateChangedEventArgs args)
    {
        PostToUi(() => _ = HandleTerminalStateChangedAsync(sender, args));
    }

    private void AppendTerminalLine(string text)
    {
        _terminalTranscriptBuilder.AppendLine(text);
        TerminalTranscript = _terminalTranscriptBuilder.ToString();
    }

    private void PostToUi(Action action)
    {
        if (_syncContext is null)
        {
            action();
            return;
        }

        _syncContext.Post(_ => action(), null);
    }

    private async Task PersistSettingsAsync()
    {
        _settings.PreferredAgentId = SelectedAgent?.Provider.Id;
        _settings.PreferredTerminalProfileId = SelectedTerminalProfile?.Id;
        await _settingsService.SaveAsync(_settings);
    }

    private async Task DisposeActiveSessionAsync()
    {
        if (_activeTerminalSession is null)
        {
            return;
        }

        _activeTerminalSession.OutputReceived -= OnTerminalOutputReceived;
        _activeTerminalSession.StateChanged -= OnTerminalStateChanged;
        await _activeTerminalSession.DisposeAsync();
        _activeTerminalSession = null;
        _activeTerminalConversationSessionId = null;
        _activeTerminalRunRecordId = null;
        SendTerminalInputCommand.RaiseCanExecuteChanged();
    }

    private async Task DisposeActiveAgentRunAsync()
    {
        if (_activeAgentRunSession is null)
        {
            return;
        }

        _activeAgentRunSession.OutputReceived -= OnAgentRunOutputReceived;
        _activeAgentRunSession.StateChanged -= OnAgentRunStateChanged;
        await _activeAgentRunSession.DisposeAsync();
        _activeAgentRunSession = null;
        _activeAgentRunConversationSessionId = null;
        _activeAgentRunRecordId = null;
        CancelAgentRunCommand.RaiseCanExecuteChanged();
        DeleteSessionCommand.RaiseCanExecuteChanged();
    }

    private void HandleCommandException(Exception ex)
    {
        StatusText = $"Command failed: {ex.Message}";
        _ = _runtimeHistoryService.RecordLogAsync(SelectedSession?.Id, "app", "error", ex.Message);
    }

    public async Task StartPushToTalkAsync()
    {
        if (IsListening)
        {
            return;
        }

        await _speechService.StartPushToTalkAsync();
        IsListening = true;
        SpeechActionText = "Listening...";
        StatusText = "Speech recognition active. Release to append text.";
    }

    public async Task StopPushToTalkAsync()
    {
        if (!IsListening)
        {
            return;
        }

        try
        {
            var recognizedText = await _speechService.StopPushToTalkAsync();
            if (!string.IsNullOrWhiteSpace(recognizedText))
            {
                DraftPrompt = string.IsNullOrWhiteSpace(DraftPrompt)
                    ? recognizedText
                    : $"{DraftPrompt.TrimEnd()} {recognizedText}";

                StatusText = "Speech appended to prompt.";
            }
            else
            {
                StatusText = "No speech detected.";
            }
        }
        finally
        {
            IsListening = false;
            SpeechActionText = "Hold to talk";
        }
    }

    public async Task AddWorkspaceAsync(string folderPath)
    {
        var workspace = await _workspaceService.AddWorkspaceAsync(folderPath);
        var workspaces = await _workspaceService.GetWorkspacesAsync();
        ResetCollection(Workspaces, workspaces);
        SelectedWorkspace = Workspaces.FirstOrDefault(x => x.Id == workspace.Id) ?? workspace;
        StatusText = $"Workspace ready: {SelectedWorkspace.DisplayName}";
    }

    private async Task CreateSessionAsync()
    {
        if (SelectedWorkspace is null)
        {
            return;
        }

        var session = await _sessionService.CreateSessionAsync(
            SelectedWorkspace.Id,
            SelectedWorkspace.DisplayName,
            $"{SelectedWorkspace.DisplayName} Session {Sessions.Count + 1}");

        await LoadSessionsForWorkspaceAsync(SelectedWorkspace, session.Id);
        StatusText = $"Session ready: {session.Title}";
    }

    private async Task RenameSelectedSessionAsync()
    {
        if (SelectedSession is null)
        {
            return;
        }

        var title = SessionTitleDraft.Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            StatusText = "Session title cannot be empty.";
            return;
        }

        await _sessionService.RenameSessionAsync(SelectedSession.Id, title);
        await LoadSessionsForWorkspaceAsync(SelectedWorkspace, SelectedSession.Id);
        StatusText = $"Session renamed: {title}";
    }

    private async Task DeleteSelectedSessionAsync()
    {
        if (SelectedWorkspace is null || SelectedSession is null)
        {
            return;
        }

        if (Sessions.Count <= 1)
        {
            StatusText = "Keep at least one session in each workspace.";
            return;
        }

        if (SelectedSession.Id == _activeAgentRunConversationSessionId)
        {
            StatusText = "Cancel the active run before deleting this session.";
            return;
        }

        var deletedSessionTitle = SelectedSession.Title;
        var nextSessionId = Sessions.FirstOrDefault(x => x.Id != SelectedSession.Id)?.Id;

        await _sessionService.DeleteSessionAsync(SelectedSession.Id);
        _settings.ActiveSessionIdsByWorkspace.Remove(SelectedWorkspace.Id);

        await LoadSessionsForWorkspaceAsync(SelectedWorkspace, nextSessionId);
        StatusText = $"Session deleted: {deletedSessionTitle}";
    }

    private async Task HandleAgentRunOutputAsync(AgentRunOutputReceivedEventArgs args)
    {
        var targetSessionId = _activeAgentRunConversationSessionId;
        if (string.IsNullOrWhiteSpace(targetSessionId))
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(_activeAgentRunRecordId))
        {
            await _runtimeHistoryService.AppendAgentRunOutputAsync(_activeAgentRunRecordId, args.Kind, args.Text);
        }

        var message = new ConversationMessage
        {
            Author = GetAgentOutputAuthor(args.Kind),
            Body = args.Text,
            IsFromAssistant = true
        };

        await PersistAgentRunMessageAsync(message, targetSessionId);
    }

    private async Task HandleAgentRunStateChangedAsync(AgentRunStateChangedEventArgs args)
    {
        StatusText = args.Message ?? $"Agent {args.State.ToLowerInvariant()}";
        await _runtimeHistoryService.RecordLogAsync(_activeAgentRunConversationSessionId, "agent", "info", StatusText);

        if (!string.IsNullOrWhiteSpace(_activeAgentRunRecordId)
            && args.State is "Completed" or "Failed" or "Cancelled")
        {
            await _runtimeHistoryService.CompleteAgentRunAsync(_activeAgentRunRecordId, args.State, args.ExitCode);
        }

        if (string.IsNullOrWhiteSpace(args.Message) || args.State is "Running" or "Starting")
        {
            if (!string.IsNullOrWhiteSpace(_activeAgentRunConversationSessionId))
            {
                await RefreshSelectedSessionActivityAsync(_activeAgentRunConversationSessionId);
            }
            return;
        }

        var targetSessionId = _activeAgentRunConversationSessionId;
        if (string.IsNullOrWhiteSpace(targetSessionId))
        {
            return;
        }

        await PersistAgentRunMessageAsync(new ConversationMessage
        {
            Author = "Run Status",
            Body = args.Message,
            IsFromAssistant = true
        }, targetSessionId);
        await RefreshSelectedSessionActivityAsync(targetSessionId);
    }

    private async Task HandleTerminalStateChangedAsync(object? sender, TerminalSessionStateChangedEventArgs args)
    {
        TerminalStatusText = args.Message ?? $"Session {args.State.ToLowerInvariant()}";
        await _runtimeHistoryService.RecordLogAsync(_activeTerminalConversationSessionId, "terminal", "info", TerminalStatusText);

        if (!string.IsNullOrWhiteSpace(args.Message))
        {
            AppendTerminalLine($"[{args.State}] {args.Message}");
            if (!string.IsNullOrWhiteSpace(_activeTerminalRunRecordId))
            {
                await _runtimeHistoryService.AppendTerminalOutputAsync(_activeTerminalRunRecordId, $"[{args.State}] {args.Message}", isError: args.State == "Failed");
            }
        }

        if (!string.IsNullOrWhiteSpace(_activeTerminalRunRecordId)
            && args.State is "Exited" or "Failed")
        {
            await _runtimeHistoryService.CompleteTerminalRunAsync(_activeTerminalRunRecordId, args.State, args.ExitCode);
        }

        if (!string.IsNullOrWhiteSpace(_activeTerminalConversationSessionId))
        {
            await RefreshSelectedSessionActivityAsync(_activeTerminalConversationSessionId);
        }

        if (args.State is "Exited" or "Failed")
        {
            if (sender is ITerminalSession session)
            {
                session.OutputReceived -= OnTerminalOutputReceived;
                session.StateChanged -= OnTerminalStateChanged;
            }

            _activeTerminalSession = null;
            _activeTerminalConversationSessionId = null;
            _activeTerminalRunRecordId = null;
            SendTerminalInputCommand.RaiseCanExecuteChanged();
        }
    }

    private async Task SpeakTextAsync(string text, string successStatus)
    {
        try
        {
            var speechText = SpeechTextFormatter.ToSpeechText(text);
            await _speechService.SpeakAsync(speechText);
            StatusText = successStatus;
        }
        catch (Exception ex)
        {
            StatusText = $"Speech synthesis failed: {ex.Message}";
        }
    }

    private void UpdateHeaderText()
    {
        var workspaceName = SelectedWorkspace?.DisplayName ?? "No workspace";
        var sessionTitle = SelectedSession?.Title ?? "No session";
        var agentName = SelectedAgent?.Provider.DisplayName ?? "none";
        WorkspaceText = SelectedWorkspace is null
            ? "Workspace: none"
            : $"Workspace: {SelectedWorkspace.RootPath}";
        HeaderText = $"{workspaceName} > {sessionTitle}";
        AgentContextText = $"Agent: {agentName}";
    }

    private async Task RefreshSelectedSessionActivityAsync(string sessionId)
    {
        var summary = await _runtimeHistoryService.GetSessionActivitySummaryAsync(sessionId);
        SessionActivityText = summary.SummaryLine;
        if (SelectedSession?.Id == sessionId)
        {
            UpdateHeaderText();
        }
    }

    private static void ResetCollection<T>(ObservableCollection<T> target, IEnumerable<T> values)
    {
        target.Clear();
        foreach (var value in values)
        {
            target.Add(value);
        }
    }

    private async Task LoadSessionsForWorkspaceAsync(WorkspaceDefinition? workspace, string? preferredSessionId = null)
    {
        ResetCollection(Sessions, []);
        ResetCollection(Messages, []);
        SelectedSession = null;

        if (workspace is null)
        {
            SpeakLatestAssistantMessageCommand.RaiseCanExecuteChanged();
            DeleteSessionCommand.RaiseCanExecuteChanged();
            RenameSessionCommand.RaiseCanExecuteChanged();
            return;
        }

        var activeWorkspaceId = workspace.Id;
        var defaultSession = await _sessionService.EnsureDefaultSessionAsync(workspace.Id, workspace.DisplayName);
        var sessions = await _sessionService.GetSessionsAsync(workspace.Id);
        if (SelectedWorkspace?.Id != activeWorkspaceId)
        {
            return;
        }

        ResetCollection(Sessions, sessions);
        var targetSessionId = preferredSessionId;
        if (string.IsNullOrWhiteSpace(targetSessionId))
        {
            _settings.ActiveSessionIdsByWorkspace.TryGetValue(workspace.Id, out targetSessionId);
        }

        SelectedSession = Sessions.FirstOrDefault(x => x.Id == targetSessionId)
            ?? Sessions.FirstOrDefault(x => x.Id == defaultSession.Id)
            ?? Sessions.FirstOrDefault();
        DeleteSessionCommand.RaiseCanExecuteChanged();
        RenameSessionCommand.RaiseCanExecuteChanged();
    }

    private async Task LoadMessagesForSessionAsync(ConversationSession? session)
    {
        ResetCollection(Messages, []);
        if (session is null)
        {
            SpeakLatestAssistantMessageCommand.RaiseCanExecuteChanged();
            SessionActivityText = "No persisted session activity yet.";
            return;
        }

        var selectedSessionId = session.Id;
        var messages = await _sessionService.GetMessagesAsync(session.Id);
        if (SelectedSession?.Id != selectedSessionId)
        {
            return;
        }

        if (messages.Count == 0)
        {
            var defaults = CreateDefaultMessages();
            foreach (var message in defaults)
            {
                await _sessionService.AddMessageAsync(session.Id, message);
            }

            messages = defaults;
        }

        if (SelectedSession?.Id != selectedSessionId)
        {
            return;
        }

        ResetCollection(Messages, messages);
        SpeakLatestAssistantMessageCommand.RaiseCanExecuteChanged();
        await RefreshSelectedSessionActivityAsync(session.Id);
        UpdateHeaderText();
    }

    private bool CanRenameSelectedSession()
    {
        return SelectedSession is not null
            && !string.IsNullOrWhiteSpace(SessionTitleDraft)
            && !string.Equals(SessionTitleDraft.Trim(), SelectedSession.Title, StringComparison.Ordinal);
    }

    private async Task<ConversationSession?> EnsureSelectedSessionAsync()
    {
        if (SelectedSession is not null)
        {
            return SelectedSession;
        }

        if (SelectedWorkspace is null)
        {
            return null;
        }

        await LoadSessionsForWorkspaceAsync(SelectedWorkspace);
        return SelectedSession;
    }

    private async Task AddMessageAsync(ConversationMessage message, ConversationSession? session = null)
    {
        var targetSession = session ?? SelectedSession;
        if (targetSession is null)
        {
            Messages.Add(message);
            SpeakLatestAssistantMessageCommand.RaiseCanExecuteChanged();
            return;
        }

        if (SelectedSession?.Id == targetSession.Id)
        {
            Messages.Add(message);
            SpeakLatestAssistantMessageCommand.RaiseCanExecuteChanged();
        }

        await _sessionService.AddMessageAsync(targetSession.Id, message);
        _settings.ActiveSessionIdsByWorkspace[targetSession.WorkspaceId] = targetSession.Id;
        await RefreshSelectedSessionActivityAsync(targetSession.Id);
    }

    private async Task PersistAgentRunMessageAsync(ConversationMessage message, string sessionId)
    {
        if (SelectedSession?.Id == sessionId)
        {
            Messages.Add(message);
            SpeakLatestAssistantMessageCommand.RaiseCanExecuteChanged();
        }

        await _sessionService.AddMessageAsync(sessionId, message);
    }

    private string GetAgentOutputAuthor(CommandCenter.Core.Enums.AgentRunOutputKind kind)
    {
        var providerName = _activeAgentRunSession?.Provider.DisplayName
            ?? SelectedAgent?.Provider.DisplayName
            ?? "Agent";

        return kind switch
        {
            CommandCenter.Core.Enums.AgentRunOutputKind.Tool => "Tool",
            CommandCenter.Core.Enums.AgentRunOutputKind.Result => "Result",
            CommandCenter.Core.Enums.AgentRunOutputKind.Status => "Run Status",
            CommandCenter.Core.Enums.AgentRunOutputKind.Error => $"{providerName} Error",
            _ => providerName
        };
    }

    private static List<ConversationMessage> CreateDefaultMessages()
    {
        return
        [
            new ConversationMessage
            {
                Author = "System",
                Body = "Native WinUI shell loaded. Select an agent provider, type a prompt, or start a shell session below.",
                IsFromAssistant = true
            },
            new ConversationMessage
            {
                Author = "System",
                Body = "Speech, terminal profiles, storage bootstrap, and provider seams are active. OneNote and GitHub remain placeholder integrations until auth is added.",
                IsFromAssistant = true
            }
        ];
    }
}

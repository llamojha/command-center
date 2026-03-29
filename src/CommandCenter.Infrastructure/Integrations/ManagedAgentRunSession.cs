using System.Diagnostics;
using CommandCenter.Core.Abstractions;
using CommandCenter.Core.Models;

namespace CommandCenter.Infrastructure.Integrations;

internal sealed class ManagedAgentRunSession : IAgentRunSession
{
    private readonly AgentCliInvocation _invocation;
    private readonly TaskCompletionSource _completionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Process? _process;
    private bool _started;
    private bool _cancelRequested;

    public ManagedAgentRunSession(
        AgentProviderDefinition provider,
        string prompt,
        string? workingDirectory,
        AgentCliInvocation invocation)
    {
        Id = Guid.NewGuid().ToString("N");
        Provider = provider;
        Prompt = prompt;
        WorkingDirectory = string.IsNullOrWhiteSpace(workingDirectory) ? null : workingDirectory;
        _invocation = invocation;
    }

    public string Id { get; }

    public AgentProviderDefinition Provider { get; }

    public string Prompt { get; }

    public string? WorkingDirectory { get; }

    public Task Completion => _completionSource.Task;

    public event EventHandler<AgentRunOutputReceivedEventArgs>? OutputReceived;

    public event EventHandler<AgentRunStateChangedEventArgs>? StateChanged;

    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (_started)
        {
            return Task.CompletedTask;
        }

        cancellationToken.ThrowIfCancellationRequested();
        _started = true;

        var startInfo = new ProcessStartInfo
        {
            FileName = _invocation.FileName,
            Arguments = _invocation.Arguments,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            WorkingDirectory = ResolveWorkingDirectory()
        };

        _process = new Process
        {
            StartInfo = startInfo,
            EnableRaisingEvents = true
        };

        _process.OutputDataReceived += (_, args) => PublishLine(args.Data, isError: false);
        _process.ErrorDataReceived += (_, args) => PublishLine(args.Data, isError: true);

        try
        {
            OnStateChanged("Starting", $"Starting {Provider.DisplayName}: {_invocation.DisplayCommand}");

            if (!_process.Start())
            {
                throw new InvalidOperationException($"Failed to start {Provider.DisplayName}.");
            }

            _process.BeginOutputReadLine();
            _process.BeginErrorReadLine();
            OnStateChanged("Running", $"{Provider.DisplayName} is running.");
            _ = WaitForExitAsync(_process);
        }
        catch (Exception ex)
        {
            OnStateChanged("Failed", ex.Message);
            _completionSource.TrySetException(ex);
        }

        return Task.CompletedTask;
    }

    public async Task CancelAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_process is null || _process.HasExited)
        {
            return;
        }

        _cancelRequested = true;
        OnStateChanged("Cancelling", $"{Provider.DisplayName} cancellation requested.");

        try
        {
            _process.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
        }
        catch (Exception ex)
        {
            OnStateChanged("Failed", ex.Message);
        }

        await Completion;
    }

    public async ValueTask DisposeAsync()
    {
        if (_process is not null)
        {
            if (!_process.HasExited)
            {
                try
                {
                    _process.Kill(entireProcessTree: true);
                }
                catch (InvalidOperationException)
                {
                }
            }

            _process.Dispose();
            _process = null;
        }

        await Task.CompletedTask;
    }

    private async Task WaitForExitAsync(Process process)
    {
        try
        {
            await process.WaitForExitAsync();

            if (_cancelRequested)
            {
                OnStateChanged("Cancelled", $"{Provider.DisplayName} run cancelled.");
            }
            else if (process.ExitCode == 0)
            {
                OnStateChanged("Completed", $"{Provider.DisplayName} completed successfully.", process.ExitCode);
            }
            else
            {
                OnStateChanged("Failed", $"{Provider.DisplayName} exited with code {process.ExitCode}.", process.ExitCode);
            }

            _completionSource.TrySetResult();
        }
        catch (Exception ex)
        {
            OnStateChanged("Failed", ex.Message);
            _completionSource.TrySetException(ex);
        }
    }

    private void PublishLine(string? text, bool isError)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        OutputReceived?.Invoke(this, new AgentRunOutputReceivedEventArgs
        {
            Text = text,
            Kind = AgentOutputClassifier.Classify(text, isError)
        });
    }

    private void OnStateChanged(string state, string message, int? exitCode = null)
    {
        StateChanged?.Invoke(this, new AgentRunStateChangedEventArgs
        {
            State = state,
            ExitCode = exitCode,
            Message = message
        });
    }

    private string ResolveWorkingDirectory()
    {
        if (!string.IsNullOrWhiteSpace(WorkingDirectory) && Directory.Exists(WorkingDirectory))
        {
            return WorkingDirectory;
        }

        return Environment.CurrentDirectory;
    }
}

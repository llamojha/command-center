using System.Diagnostics;
using CommandCenter.Core.Abstractions;
using CommandCenter.Core.Enums;
using CommandCenter.Core.Models;

namespace CommandCenter.Infrastructure.Terminal;

public sealed class ManagedProcessTerminalSession : ITerminalSession
{
    private readonly string _workingDirectory;
    private Process? _process;

    public ManagedProcessTerminalSession(TerminalProfile profile, string? workingDirectory)
    {
        Profile = profile;
        Id = Guid.NewGuid().ToString("N");
        _workingDirectory = string.IsNullOrWhiteSpace(workingDirectory)
            ? Environment.CurrentDirectory
            : workingDirectory;
    }

    public string Id { get; }

    public TerminalProfile Profile { get; }

    public TerminalHostingMode HostingMode => Profile.PreferredHostingMode;

    public event EventHandler<TerminalOutputReceivedEventArgs>? OutputReceived;

    public event EventHandler<TerminalSessionStateChangedEventArgs>? StateChanged;

    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (_process is not null)
        {
            return Task.CompletedTask;
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = Profile.ExecutablePath,
            Arguments = Profile.Arguments,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            WorkingDirectory = _workingDirectory
        };

        _process = new Process
        {
            StartInfo = startInfo,
            EnableRaisingEvents = true
        };

        _process.OutputDataReceived += (_, args) =>
        {
            if (!string.IsNullOrEmpty(args.Data))
            {
                OutputReceived?.Invoke(this, new TerminalOutputReceivedEventArgs { Text = args.Data, IsError = false });
            }
        };

        _process.ErrorDataReceived += (_, args) =>
        {
            if (!string.IsNullOrEmpty(args.Data))
            {
                OutputReceived?.Invoke(this, new TerminalOutputReceivedEventArgs { Text = args.Data, IsError = true });
            }
        };

        _process.Exited += (_, _) =>
        {
            StateChanged?.Invoke(this, new TerminalSessionStateChangedEventArgs
            {
                State = "Exited",
                ExitCode = _process?.ExitCode
            });
        };

        try
        {
            _process.Start();
            _process.BeginOutputReadLine();
            _process.BeginErrorReadLine();

            StateChanged?.Invoke(this, new TerminalSessionStateChangedEventArgs
            {
                State = "Started",
                Message = $"Session started with {Profile.DisplayName}."
            });
        }
        catch (Exception ex)
        {
            StateChanged?.Invoke(this, new TerminalSessionStateChangedEventArgs
            {
                State = "Failed",
                Message = ex.Message
            });

            throw;
        }

        return Task.CompletedTask;
    }

    public async Task WriteInputAsync(string input, CancellationToken cancellationToken = default)
    {
        if (_process is null || _process.HasExited)
        {
            return;
        }

        await _process.StandardInput.WriteLineAsync(input.AsMemory(), cancellationToken);
        await _process.StandardInput.FlushAsync(cancellationToken);
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (_process is null)
        {
            return;
        }

        try
        {
            if (!_process.HasExited)
            {
                _process.Kill(entireProcessTree: true);
                await _process.WaitForExitAsync(cancellationToken);
            }
        }
        catch
        {
        }
        finally
        {
            _process.Dispose();
            _process = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
    }
}

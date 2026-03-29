using CommandCenter.Core.Abstractions;
using CommandCenter.Core.Enums;
using CommandCenter.Core.Models;

namespace CommandCenter.Infrastructure.Terminal;

public sealed class ProcessTerminalService : ITerminalService
{
    public async Task<IReadOnlyList<TerminalProfile>> GetProfilesAsync(CancellationToken cancellationToken = default)
    {
        var systemRoot = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var powerShellPath = Path.Combine(systemRoot, "System32", "WindowsPowerShell", "v1.0", "powershell.exe");
        var cmdPath = Path.Combine(systemRoot, "System32", "cmd.exe");
        var wslPath = Path.Combine(systemRoot, "System32", "wsl.exe");

        var profiles = new List<TerminalProfile>
        {
            new(
                "powershell",
                "PowerShell",
                "Windows PowerShell managed session.",
                ShellKind.PowerShell,
                powerShellPath,
                "-NoLogo",
                TerminalHostingMode.PseudoConsolePreferred,
                File.Exists(powerShellPath),
                File.Exists(powerShellPath) ? "Available." : "powershell.exe not found."),
            new(
                "cmd",
                "Command Prompt",
                "cmd.exe managed session.",
                ShellKind.Cmd,
                cmdPath,
                string.Empty,
                TerminalHostingMode.PseudoConsolePreferred,
                File.Exists(cmdPath),
                File.Exists(cmdPath) ? "Available." : "cmd.exe not found.")
        };

        if (File.Exists(wslPath))
        {
            var (available, message) = await ProcessProbe.CheckExecutableAsync(wslPath, "--status", cancellationToken);
            profiles.Add(new TerminalProfile(
                "wsl",
                "WSL / Linux",
                "wsl.exe managed session.",
                ShellKind.Wsl,
                wslPath,
                string.Empty,
                TerminalHostingMode.PseudoConsolePreferred,
                available,
                available ? "Available." : $"WSL unavailable: {message}"));
        }
        else
        {
            profiles.Add(new TerminalProfile(
                "wsl",
                "WSL / Linux",
                "wsl.exe managed session.",
                ShellKind.Wsl,
                wslPath,
                string.Empty,
                TerminalHostingMode.PseudoConsolePreferred,
                false,
                "wsl.exe not found."));
        }

        return profiles;
    }

    public Task<ITerminalSession> CreateSessionAsync(
        TerminalProfile profile,
        string? workingDirectory = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ITerminalSession session = new ManagedProcessTerminalSession(profile, workingDirectory);
        return Task.FromResult(session);
    }
}

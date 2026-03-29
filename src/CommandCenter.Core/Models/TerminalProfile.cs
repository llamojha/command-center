using CommandCenter.Core.Enums;

namespace CommandCenter.Core.Models;

public sealed record TerminalProfile(
    string Id,
    string DisplayName,
    string Description,
    ShellKind ShellKind,
    string ExecutablePath,
    string Arguments,
    TerminalHostingMode PreferredHostingMode,
    bool IsAvailable,
    string StatusMessage);


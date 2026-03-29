# Command Center

Command Center is a native Windows desktop assistant console built with C#, .NET 8, WinUI 3, and the Windows App SDK.

The project is intentionally Windows-first:
- native UI, not Electron
- Windows speech APIs for TTS and STT
- terminal integration for PowerShell, `cmd`, and WSL
- provider-based agent runners for external CLIs
- local-first persistence with SQLite

## Status

This repository is an active MVP.

Implemented today:
- WinUI 3 shell with workspace, session, conversation, terminal, and status regions
- MVVM-oriented architecture split across app, core, and infrastructure projects
- native Windows TTS and push-to-talk STT plumbing
- managed shell sessions for PowerShell, `cmd`, and WSL detection
- adapter-based external CLI runner pipeline with streamed output and cancellation
- local persistence for settings, sessions, conversation messages, agent runs, terminal runs, transcripts, and logs

Not finished yet:
- true ConPTY terminal rendering
- delegated Microsoft Graph auth and OneNote operations
- GitHub auth and workflow actions
- dedicated history panes for persisted runs and logs
- full production hardening and packaging verification

## Repository Layout

```text
src/
  CommandCenter.App/            WinUI 3 desktop shell and view models
  CommandCenter.Core/           contracts, models, and enums
  CommandCenter.Infrastructure/ Windows-native services, persistence, adapters
```

## Architecture

`CommandCenter.App`
- WinUI shell
- view models
- bootstrapper and composition root

`CommandCenter.Core`
- service abstractions
- agent, speech, terminal, and session models
- shared enums and event payloads

`CommandCenter.Infrastructure`
- Windows speech implementation
- process-based terminal sessions
- SQLite-backed persistence
- secure token storage seam
- external CLI agent adapters
- placeholder OneNote and GitHub integrations

The UI is intentionally thin. Integrations and tools are modeled as services and adapters so the shell does not hardcode provider-specific behavior.

## Requirements

To build and run locally on Windows 10 or Windows 11:

1. Install `.NET SDK 8.x`
2. Install `Visual Studio 2022` with:
   - `.NET desktop development`
   - `Windows application development`
3. Ensure a compatible `Windows App SDK` runtime is available
4. Restore NuGet packages

Optional local tools:
- `kiro` for KiroCLI detection
- `gh` with Copilot extension support for Copilot CLI workflows
- `wsl.exe` with a configured distribution for Linux shell sessions

## Build

```powershell
dotnet restore .\CommandCenter.sln
dotnet build .\CommandCenter.sln -c Debug -p:Platform=x64
dotnet run --project .\src\CommandCenter.App\CommandCenter.App.csproj -c Debug -p:Platform=x64
```

If WinUI packaging tasks are missing on the machine, install the Visual Studio workloads above and rerun the build.

## Current Capabilities

### Workspaces and Sessions
- folder-backed workspaces
- default temporary sandbox workspace
- per-workspace sessions
- session rename/delete
- persisted conversation history and session activity summaries

### Speech
- native TTS via `Windows.Media.SpeechSynthesis.SpeechSynthesizer`
- native STT availability checks and push-to-talk plumbing via `Windows.Media.SpeechRecognition.SpeechRecognizer`

### Terminal
- managed sessions for PowerShell, `cmd`, and WSL
- persisted terminal runs and transcript entries
- current host uses redirected processes and is structured for later ConPTY replacement

### Agent Runners
- provider abstractions for external CLIs
- streamed process execution
- cancellation support
- persisted agent runs and output events
- current built-in adapters target KiroCLI and Copilot CLI patterns

### Persistence
- SQLite for settings, sessions, messages, agent runs, terminal runs, transcripts, and logs
- Windows Credential Locker seam for local token storage

## Limitations

- The current terminal surface is not yet a full terminal emulator
- CLI adapters are real process runners, but not yet a polished multi-provider agent manager
- OneNote and GitHub integrations are still scaffolds
- The sandbox used during development may not fully validate WinUI app builds; local Windows toolchain validation is still required

## Roadmap

1. Replace the redirected terminal host with real ConPTY rendering and resize handling
2. Add a dedicated history UI for agent runs, terminal runs, and logs
3. Implement delegated Microsoft Graph auth and OneNote operations
4. Implement GitHub auth and first-class repository workflows
5. Add more configurable agent adapters, including user-defined custom CLI providers

## Contributing

Issues and pull requests are welcome.

If you contribute, prefer:
- small, focused changes
- Windows-first behavior
- service abstractions over UI hardcoding
- graceful degradation when optional integrations are unavailable

## License

This project is licensed under the MIT License. See [LICENSE](LICENSE).

# Remaining Steps

This document tracks the major remaining work to turn the current repository into a usable Windows-native assistant app.

## 1. Unblock Local App Build

The app project still needs a fully working local WinUI / Windows App SDK toolchain.

Checklist:
- install `.NET SDK 8.x`
- install `Visual Studio 2022`
- enable:
  - `.NET desktop development`
  - `Windows application development`
- ensure Windows 10/11 SDK `10.0.19041+` is present
- ensure MSIX / PRI build tooling is installed

Validation commands:

```powershell
dotnet restore .\CommandCenter.sln
dotnet build .\CommandCenter.sln -c Debug -p:Platform=x64
dotnet run --project .\src\CommandCenter.App\CommandCenter.App.csproj -c Debug -p:Platform=x64
```

Done when:
- the WinUI app builds locally without packaging task failures
- the main window launches successfully

## 2. Finish Terminal Hosting

Current state:
- terminal sessions run as managed processes
- transcript lines are persisted
- UI is still a text transcript box, not a real terminal surface

Remaining work:
- replace redirected process hosting with real ConPTY / pseudoconsole support
- add resize handling
- support shell color/control sequences properly
- improve terminal lifecycle UI:
  - active shell indicator
  - restart/stop controls
  - clear transcript action

Done when:
- PowerShell, `cmd`, and WSL run in a proper terminal surface
- terminal sessions behave like real shells instead of simple redirected output

## 3. Mature Agent Runners

Current state:
- provider abstraction exists
- KiroCLI and Copilot CLI adapters can start real processes
- output streams into the conversation
- runs are persisted

Remaining work:
- support structured output protocols where available
- add better parsing for:
  - tool invocations
  - intermediate reasoning/status
  - final answer/result payloads
- support multiple concurrent or recent runs in the UI
- add user-configurable custom CLI providers
- add timeout/retry policy and better failure surfacing

Done when:
- agent runs feel reliable and inspectable
- CLI-specific behaviors are not guessed from plain text alone

## 4. Add History UI

Current state:
- agent runs, terminal runs, output events, and logs are persisted
- session summaries expose counts and latest state

Remaining work:
- add a history pane or tab for the selected session
- show:
  - recent agent runs
  - recent terminal runs
  - logs
  - transcript excerpts
- allow selecting a historical run to inspect details

Done when:
- persisted history is browseable in the app
- session summaries link to useful drill-down views

## 5. Expand Session Metadata

Current state:
- sessions have title, workspace, counts, and recent summaries

Remaining work:
- add explicit session creation source and tags
- add pinned/favorite sessions
- add archive/close session behavior
- add session search and filtering

Done when:
- users can manage more than a handful of sessions without friction

## 6. Complete Speech UX

Current state:
- native TTS is wired
- push-to-talk STT is wired
- auto-speak and manual speak are available

Remaining work:
- add speech settings:
  - voice
  - rate
  - volume
- add a markdown file reader flow for TTS
- add better STT error and permission states
- add cancel/stop speaking control

Done when:
- speech is configurable and dependable
- markdown-to-speech is a first-class user workflow

## 7. Implement OneNote Integration

Current state:
- service seam exists only

Remaining work:
- delegated Microsoft Graph auth
- secure token acquisition and refresh
- notebook / section / page listing
- create or append notes from sessions
- handle unavailable auth or Graph errors gracefully

Done when:
- a signed-in user can send assistant output to OneNote from the app

## 8. Implement GitHub Integration

Current state:
- provider seam exists only

Remaining work:
- GitHub auth flow
- secure token storage
- repository and issue selection
- actions like:
  - create issue
  - inspect repo status
  - open PR links
- graceful unavailable/auth-missing handling

Done when:
- GitHub is a usable built-in integration, not just a placeholder

## 9. Improve Persistence Model

Current state:
- SQLite now stores sessions, messages, agent runs, run events, terminal runs, terminal output, logs, and settings

Remaining work:
- add indexes where needed for larger histories
- add repository/query classes instead of direct service-level SQL only
- add schema versioning and migration strategy
- decide retention strategy for large transcripts and run output

Done when:
- schema changes are manageable
- runtime history remains fast as data grows

## 10. Harden UX States

Current state:
- some graceful fallback behavior exists

Remaining work:
- make missing dependency states explicit for:
  - WSL unavailable
  - speech unavailable
  - CLI missing
  - auth missing
- improve empty states and recovery guidance
- add confirmation for destructive actions where needed

Done when:
- users can always tell what is available, missing, active, or failing

## 11. Packaging and Distribution

Remaining work:
- validate packaged app behavior
- decide unpackaged vs packaged distribution strategy
- add release build steps
- add signing / publishing guidance
- test on both Windows 10 and Windows 11

Done when:
- another user can clone, build, and run the app with clear documented steps

## 12. Open Source Readiness

Already done:
- `.gitignore`
- `README.md`
- `LICENSE`

Still useful:
- add `CONTRIBUTING.md`
- add issue templates
- add GitHub Actions Windows build validation
- add screenshots or short demo GIFs

## Suggested Order

1. Unblock local WinUI build and run
2. Add history UI over the persisted runtime data
3. Replace terminal transcript hosting with ConPTY
4. Improve agent runner parsing and custom provider support
5. Add markdown-to-TTS workflow
6. Add OneNote auth and note creation
7. Add GitHub auth and first useful actions
8. Add packaging/release automation

## Definition of "Working MVP"

The project is in a good MVP state when all of these are true:

- the WinUI app builds and launches on a clean Windows machine
- workspaces and sessions are usable end-to-end
- agent runs stream output and can be cancelled
- terminal sessions use a real terminal host
- session history is inspectable
- speech works with clear fallback states
- OneNote and GitHub either work or fail cleanly with actionable guidance

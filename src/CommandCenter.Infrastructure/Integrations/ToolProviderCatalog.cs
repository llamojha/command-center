using CommandCenter.Core.Abstractions;
using CommandCenter.Core.Models;

namespace CommandCenter.Infrastructure.Integrations;

public sealed class ToolProviderCatalog : IToolProviderCatalog
{
    private readonly ISpeechService _speechService;
    private readonly IOneNoteService _oneNoteService;
    private readonly IGitProviderService _gitProviderService;

    public ToolProviderCatalog(
        ISpeechService speechService,
        IOneNoteService oneNoteService,
        IGitProviderService gitProviderService)
    {
        _speechService = speechService;
        _oneNoteService = oneNoteService;
        _gitProviderService = gitProviderService;
    }

    public async Task<IReadOnlyList<ToolProviderDescriptor>> GetToolsAsync(CancellationToken cancellationToken = default)
    {
        var speech = await _speechService.GetCapabilitiesAsync(cancellationToken);
        var oneNote = await _oneNoteService.GetStatusAsync(cancellationToken);
        var github = await _gitProviderService.GetStatusAsync(cancellationToken);

        return
        [
            new ToolProviderDescriptor(
                "speech",
                "Windows Speech",
                "Native Windows TTS/STT adapter.",
                speech.TextToSpeechAvailable,
                speech.StatusMessage),
            new ToolProviderDescriptor(
                "onenote",
                "OneNote / Graph",
                "Delegated Microsoft Graph notebook integration.",
                oneNote.IsAvailable,
                oneNote.StatusMessage),
            new ToolProviderDescriptor(
                "github",
                "GitHub",
                "Provider seam for GitHub workflows.",
                github.IsAvailable,
                github.StatusMessage)
        ];
    }
}

namespace CommandCenter.Core.Models;

public sealed record SpeechCapabilities(
    bool TextToSpeechAvailable,
    bool SpeechRecognitionAvailable,
    string StatusMessage);

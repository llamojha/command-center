using CommandCenter.Core.Abstractions;
using CommandCenter.Core.Models;
using System.Text;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Media.SpeechRecognition;
using Windows.Media.SpeechSynthesis;

namespace CommandCenter.Infrastructure.Speech;

public sealed class WindowsSpeechService : ISpeechService
{
    private readonly SemaphoreSlim _recognitionGate = new(1, 1);
    private SpeechRecognizer? _activeRecognizer;
    private StringBuilder? _recognitionBuffer;

    public async Task<SpeechCapabilities> GetCapabilitiesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var recognizer = new SpeechRecognizer();
            var compileResult = await recognizer.CompileConstraintsAsync().AsTask(cancellationToken);
            var sttAvailable = compileResult.Status == SpeechRecognitionResultStatus.Success;

            var status = sttAvailable
                ? "Windows TTS ready. Speech recognition runtime is available."
                : $"Windows TTS ready. Speech recognition unavailable: {compileResult.Status}.";

            return new SpeechCapabilities(
                TextToSpeechAvailable: true,
                SpeechRecognitionAvailable: sttAvailable,
                StatusMessage: status);
        }
        catch (Exception ex)
        {
            return new SpeechCapabilities(
                TextToSpeechAvailable: true,
                SpeechRecognitionAvailable: false,
                StatusMessage: $"Windows TTS ready. Speech recognition unavailable: {ex.Message}");
        }
    }

    public async Task SpeakAsync(string text, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        using var synthesizer = new SpeechSynthesizer();
        using var stream = await synthesizer.SynthesizeTextToStreamAsync(text).AsTask(cancellationToken);
        using var player = new MediaPlayer { AutoPlay = false };

        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        player.Source = MediaSource.CreateFromStream(stream, stream.ContentType);
        player.MediaEnded += (_, _) => completion.TrySetResult();
        player.MediaFailed += (_, args) => completion.TrySetException(new InvalidOperationException(args.ErrorMessage));

        using var registration = cancellationToken.Register(() =>
        {
            player.Pause();
            completion.TrySetCanceled(cancellationToken);
        });

        player.Play();
        await completion.Task;
    }

    public async Task StartPushToTalkAsync(CancellationToken cancellationToken = default)
    {
        await _recognitionGate.WaitAsync(cancellationToken);

        try
        {
            if (_activeRecognizer is not null)
            {
                return;
            }

            var recognizer = new SpeechRecognizer();
            recognizer.Constraints.Add(new SpeechRecognitionTopicConstraint(SpeechRecognitionScenario.Dictation, "dictation"));

            var compileResult = await recognizer.CompileConstraintsAsync().AsTask(cancellationToken);
            if (compileResult.Status != SpeechRecognitionResultStatus.Success)
            {
                recognizer.Dispose();
                throw new InvalidOperationException($"Speech recognition unavailable: {compileResult.Status}.");
            }

            _recognitionBuffer = new StringBuilder();
            recognizer.ContinuousRecognitionSession.ResultGenerated += OnResultGenerated;
            recognizer.ContinuousRecognitionSession.Completed += OnRecognitionCompleted;
            await recognizer.ContinuousRecognitionSession.StartAsync().AsTask(cancellationToken);
            _activeRecognizer = recognizer;
        }
        finally
        {
            _recognitionGate.Release();
        }
    }

    public async Task<string?> StopPushToTalkAsync(CancellationToken cancellationToken = default)
    {
        await _recognitionGate.WaitAsync(cancellationToken);

        try
        {
            if (_activeRecognizer is null)
            {
                return null;
            }

            try
            {
                await _activeRecognizer.ContinuousRecognitionSession.StopAsync().AsTask(cancellationToken);
            }
            finally
            {
                _activeRecognizer.ContinuousRecognitionSession.ResultGenerated -= OnResultGenerated;
                _activeRecognizer.ContinuousRecognitionSession.Completed -= OnRecognitionCompleted;
                _activeRecognizer.Dispose();
                _activeRecognizer = null;
            }

            var text = _recognitionBuffer?.ToString().Trim();
            _recognitionBuffer = null;
            return string.IsNullOrWhiteSpace(text) ? null : text;
        }
        finally
        {
            _recognitionGate.Release();
        }
    }

    private void OnResultGenerated(SpeechContinuousRecognitionSession sender, SpeechContinuousRecognitionResultGeneratedEventArgs args)
    {
        if (args.Result.Status != SpeechRecognitionResultStatus.Success)
        {
            return;
        }

        var text = args.Result.Text?.Trim();
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        if (_recognitionBuffer is null)
        {
            _recognitionBuffer = new StringBuilder();
        }

        if (_recognitionBuffer.Length > 0)
        {
            _recognitionBuffer.Append(' ');
        }

        _recognitionBuffer.Append(text);
    }

    private void OnRecognitionCompleted(SpeechContinuousRecognitionSession sender, SpeechContinuousRecognitionCompletedEventArgs args)
    {
    }
}

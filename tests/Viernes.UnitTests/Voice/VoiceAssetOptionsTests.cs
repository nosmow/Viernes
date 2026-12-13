using Viernes.Infrastructure.Voice.Piper;
using Viernes.Infrastructure.Voice.Whisper;

namespace Viernes.UnitTests.Voice;

/// <summary>
/// Model and voice names come from a user-editable file, so they must never be able to point outside the data folders.
/// </summary>
public sealed class VoiceAssetOptionsTests
{
    [Theory]
    [InlineData(@"..\..\Windows\System32\evil.bin")]
    [InlineData(@"C:\models\ggml-small.bin")]
    [InlineData("models/ggml-small.bin")]
    [InlineData("..")]
    [InlineData("")]
    public void WhisperModel_MustBeAPlainFileName(string model) =>
        Assert.NotEmpty(new WhisperOptions { Model = model }.Validate());

    [Fact]
    public void WhisperDefaults_AreValid()
    {
        var options = new WhisperOptions();

        Assert.Empty(options.Validate());
        Assert.True(options.EffectiveThreads >= 1);
    }

    [Fact]
    public void WhisperVad_CanBeDisabled() =>
        Assert.False(new WhisperOptions { VadModel = string.Empty }.HasVad);

    [Theory]
    [InlineData(@"..\voices\other")]
    [InlineData("es/es_MX-claude-high")]
    public void PiperVoice_MustBeAPlainName(string voice) =>
        Assert.NotEmpty(new PiperOptions { Voice = voice }.Validate());

    [Theory]
    [InlineData("piper.exe")]
    [InlineData(@"C:\tools\piper.cmd")]
    public void PiperExecutable_MustBeAnAbsoluteExePath(string path) =>
        Assert.NotEmpty(new PiperOptions { ExecutablePath = path }.Validate());

    [Theory]
    [InlineData(0.2, 0.2)]
    [InlineData(1.0, 3.0)]
    public void PiperPaceAndSilence_AreLimited(double lengthScale, double silence) =>
        Assert.NotEmpty(new PiperOptions { LengthScale = lengthScale, SentenceSilenceSeconds = silence }.Validate());

    [Fact]
    public void Synthesizer_WithoutPiper_ReportsItMissing()
    {
        using var folder = new TestDoubles.TemporaryDirectory();
        var synthesizer = new PiperSpeechSynthesizer(new PiperOptions(), folder.Path, folder.Path);

        Assert.Equal(Core.Voice.VoiceFailure.SynthesizerMissing, synthesizer.CheckAvailability());
        Assert.Throws<Core.Voice.VoiceException>(synthesizer.StartSession);
    }

    [Fact]
    public void Recognizer_WithoutModel_ReportsItMissing()
    {
        using var folder = new TestDoubles.TemporaryDirectory();
        using var recognizer = new WhisperSpeechRecognizer(new WhisperOptions(), folder.Path);

        Assert.Equal(Core.Voice.VoiceFailure.RecognitionModelMissing, recognizer.CheckAvailability());
    }
}

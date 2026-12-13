namespace Viernes.VoiceBenchmark;

/// <summary>
/// One synthesized utterance with its recording condition. <see cref="ExpectedCommand"/> is null for phrases that must not activate.
/// </summary>
internal sealed record Clip(string Text, string? ExpectedCommand, string Condition, float[] Samples)
{
    public bool ShouldActivate => ExpectedCommand is not null;
}

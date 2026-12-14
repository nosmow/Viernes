using Viernes.Core.Abstractions;
using Viernes.Core.Automation;

namespace Viernes.UnitTests.TestDoubles;

/// <summary>Records typed text and pressed shortcuts and returns a chosen outcome.</summary>
internal sealed class FakeTextTyper : ITextTyper
{
    public List<(string App, string Text)> Typed { get; } = [];

    public List<(string App, KeyChord Chord)> Pressed { get; } = [];

    public TypingOutcome Outcome { get; set; } = TypingOutcome.Typed;

    public Task<TypingOutcome> TypeAsync(AllowedApplication application, string text, CancellationToken cancellationToken)
    {
        Typed.Add((application.Name, text));
        return Task.FromResult(Outcome);
    }

    public Task<TypingOutcome> PressAsync(AllowedApplication application, KeyChord chord, CancellationToken cancellationToken)
    {
        Pressed.Add((application.Name, chord));
        return Task.FromResult(Outcome);
    }
}

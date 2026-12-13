namespace Viernes.UnitTests.Setup;

/// <summary>
/// Progress that reports synchronously, so tests can assert on every value in order.
/// </summary>
internal sealed class InlineProgress<T>(Action<T> report) : IProgress<T>
{
    public void Report(T value) => report(value);
}

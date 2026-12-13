namespace Viernes.App.Composition;

/// <summary>
/// Remembers that the user asked to delete their data. The deletion runs on exit, after logs and helper
/// processes were closed, because those files are in use while VIERNES runs.
/// </summary>
public sealed class DataWipeRequest
{
    public bool IsRequested { get; private set; }

    public void Request() => IsRequested = true;
}

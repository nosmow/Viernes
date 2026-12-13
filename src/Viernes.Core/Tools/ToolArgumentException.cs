namespace Viernes.Core.Tools;

/// <summary>
/// The arguments requested by the model are not acceptable. The message is Spanish and can be shown to the user.
/// </summary>
public sealed class ToolArgumentException : Exception
{
    public ToolArgumentException(string message)
        : base(message)
    {
    }
}

namespace Viernes.App.Configuration;

/// <summary>
/// First-use state, bound from the "Setup" section. The setup window opens at start until it is completed.
/// </summary>
public sealed class SetupOptions
{
    public const string SectionName = "Setup";

    public const string CompletedKey = nameof(Completed);

    public bool Completed { get; set; }

    public static IReadOnlyList<string> Validate() => [];
}

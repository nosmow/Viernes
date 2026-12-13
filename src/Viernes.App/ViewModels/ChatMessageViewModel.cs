using CommunityToolkit.Mvvm.ComponentModel;
using Viernes.Core.Conversation;

namespace Viernes.App.ViewModels;

/// <summary>
/// One entry of the conversation history; the assistant entry grows while the answer streams in.
/// </summary>
public sealed partial class ChatMessageViewModel : ObservableObject
{
    public ChatMessageViewModel(ChatRole role, string text, DateTimeOffset timestamp)
    {
        Role = role;
        Text = text;
        Timestamp = timestamp;
    }

    public ChatRole Role { get; }

    public bool IsUser => Role == ChatRole.User;

    public DateTimeOffset Timestamp { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWaitingForFirstToken))]
    public partial string Text { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWaitingForFirstToken))]
    public partial bool IsStreaming { get; set; }

    /// <summary>Extra information about the entry, e.g. that the answer was cancelled or failed.</summary>
    [ObservableProperty]
    public partial string? Note { get; set; }

    public bool IsWaitingForFirstToken => IsStreaming && Text.Length == 0;
}

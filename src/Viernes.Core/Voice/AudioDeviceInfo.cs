namespace Viernes.Core.Voice;

/// <summary>
/// An audio endpoint the user can pick. <see cref="Id"/> is stable between sessions and is what settings store.
/// <see cref="IsMuted"/> marks a microphone muted in Windows, which would only deliver silence.
/// </summary>
public sealed record AudioDeviceInfo(string Id, string Name, bool IsDefault, bool IsMuted = false);

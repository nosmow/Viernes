using Viernes.Core.Abstractions;
using Viernes.Core.Automation;

namespace Viernes.UnitTests.TestDoubles;

/// <summary>In-memory master volume; can simulate a computer without speakers.</summary>
internal sealed class FakeVolumeControl : IVolumeControl
{
    public int Percent { get; set; } = 50;

    public bool IsMuted { get; set; }

    public bool HasSpeaker { get; set; } = true;

    public VolumeState GetVolume() => HasSpeaker ? new VolumeState(Percent, IsMuted) : throw NoSpeaker();

    public void SetVolume(int percent) => Percent = HasSpeaker ? percent : throw NoSpeaker();

    public void SetMuted(bool muted) => IsMuted = HasSpeaker ? muted : throw NoSpeaker();

    private static InvalidOperationException NoSpeaker() => new("No speaker.");
}

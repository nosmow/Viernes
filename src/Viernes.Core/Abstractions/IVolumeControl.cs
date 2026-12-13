using Viernes.Core.Automation;

namespace Viernes.Core.Abstractions;

/// <summary>
/// Reads and changes the master volume of the default speaker.
/// </summary>
public interface IVolumeControl
{
    /// <exception cref="InvalidOperationException">There is no speaker or it exposes no volume control.</exception>
    VolumeState GetVolume();

    /// <param name="percent">0 to 100.</param>
    /// <exception cref="InvalidOperationException">There is no speaker or it exposes no volume control.</exception>
    void SetVolume(int percent);

    /// <exception cref="InvalidOperationException">There is no speaker or it exposes no volume control.</exception>
    void SetMuted(bool muted);
}

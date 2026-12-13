namespace Viernes.Core.Setup;

/// <summary>
/// Progress of a download: bytes received so far out of the expected total (0 when unknown).
/// </summary>
public readonly record struct TransferProgress(long Completed, long Total)
{
    public double Fraction => Total > 0 ? Math.Clamp((double)Completed / Total, 0, 1) : 0;
}

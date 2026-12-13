using System.Net;
using System.Security.Cryptography;
using Viernes.Core.Setup;

namespace Viernes.Infrastructure.Setup;

/// <summary>
/// Downloads one asset to a file: follows redirects only to allowed hosts, hashes while writing and keeps the file
/// only when size and SHA-256 match. Anything else deletes the partial file and throws <see cref="SetupException"/>.
/// </summary>
public sealed class HttpAssetDownloader
{
    private const int MaxRedirects = 5;
    private const int BufferSize = 81_920;
    private static readonly TimeSpan HeadersTimeout = TimeSpan.FromSeconds(30);

    private readonly HttpClient httpClient;

    /// <param name="httpClient">A client whose handler does not follow redirects by itself.</param>
    public HttpAssetDownloader(HttpClient httpClient)
    {
        this.httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    /// <summary>A client suitable for this downloader: no automatic redirects, no overall timeout.</summary>
    public static HttpClient CreateClient() =>
        new(new SocketsHttpHandler { AllowAutoRedirect = false }) { Timeout = Timeout.InfiniteTimeSpan };

    public async Task DownloadAsync(
        SetupAsset asset,
        string destinationFile,
        IProgress<TransferProgress> progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(asset);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationFile);
        ArgumentNullException.ThrowIfNull(progress);
        var partialFile = destinationFile + ".partial";

        try
        {
            using var response = await GetFollowingRedirectsAsync(asset.Source, cancellationToken).ConfigureAwait(false);
            var hash = await CopyToFileAsync(response.Content, partialFile, asset.SizeBytes, progress, cancellationToken).ConfigureAwait(false);

            if (!string.Equals(hash, asset.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new SetupException(SetupFailure.HashMismatch, $"SHA-256 of {asset.Id} does not match the catalog.");
            }

            File.Move(partialFile, destinationFile, overwrite: true);
        }
        catch (HttpRequestException exception)
        {
            throw new SetupException(SetupFailure.Network, $"Download of {asset.Id} failed.", exception);
        }
        catch (IOException exception)
        {
            throw new SetupException(SetupFailure.WriteFailed, $"Could not write {asset.Id}.", exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new SetupException(SetupFailure.WriteFailed, $"Could not write {asset.Id}.", exception);
        }
        finally
        {
            File.Delete(partialFile);
        }
    }

    private async Task<HttpResponseMessage> GetFollowingRedirectsAsync(Uri source, CancellationToken cancellationToken)
    {
        var address = source;

        for (var hop = 0; hop <= MaxRedirects; hop++)
        {
            if (!DownloadHostPolicy.IsAllowed(address))
            {
                throw new SetupException(SetupFailure.HostNotAllowed, $"Host {address.Host} is not allowed.");
            }

            using var headersLimit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            headersLimit.CancelAfter(HeadersTimeout);
            var response = await httpClient
                .GetAsync(address, HttpCompletionOption.ResponseHeadersRead, headersLimit.Token)
                .ConfigureAwait(false);

            if (!IsRedirect(response.StatusCode))
            {
                if (!response.IsSuccessStatusCode)
                {
                    response.Dispose();
                    throw new HttpRequestException($"Server answered {(int)response.StatusCode}.", null, response.StatusCode);
                }

                return response;
            }

            var location = response.Headers.Location;
            response.Dispose();
            address = location is null ? throw new HttpRequestException("Redirect without a location.")
                : location.IsAbsoluteUri ? location : new Uri(address, location);
        }

        throw new HttpRequestException("Too many redirects.");
    }

    private static async Task<string> CopyToFileAsync(
        HttpContent content,
        string partialFile,
        long expectedSize,
        IProgress<TransferProgress> progress,
        CancellationToken cancellationToken)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[BufferSize];
        long received = 0;
        var source = await content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);

        await using (source.ConfigureAwait(false))
        {
            var target = new FileStream(partialFile, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize, useAsync: true);

            await using (target.ConfigureAwait(false))
            {
                int read;

                while ((read = await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
                {
                    received += read;

                    if (received > expectedSize)
                    {
                        throw new SetupException(SetupFailure.HashMismatch, "The download is larger than expected.");
                    }

                    hash.AppendData(buffer, 0, read);
                    await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                    progress.Report(new TransferProgress(received, expectedSize));
                }
            }
        }

        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    private static bool IsRedirect(HttpStatusCode status) =>
        status is HttpStatusCode.MovedPermanently or HttpStatusCode.Found or HttpStatusCode.SeeOther
            or HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect;
}

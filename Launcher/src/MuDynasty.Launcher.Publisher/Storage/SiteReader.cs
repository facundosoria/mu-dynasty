// <copyright file="SiteReader.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Storage;

using System.Net;
using MuDynasty.Launcher.Core.Configuration;

/// <summary>Reads documents from a file or an address, with the size limit of a launcher.</summary>
internal static class SiteReader
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>Whether a location is a web address.</summary>
    /// <param name="location">An address or a path.</param>
    /// <returns>Whether it starts with http or https.</returns>
    public static bool IsWebAddress(string location)
        => location.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || location.StartsWith("http://", StringComparison.OrdinalIgnoreCase);

    /// <summary>Reads a document.</summary>
    /// <param name="environment">The environment.</param>
    /// <param name="location">An https address (http only on this computer) or a file path.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The content, or null when it does not exist.</returns>
    public static async Task<byte[]?> TryReadAsync(PublisherEnvironment environment, string location, CancellationToken cancellationToken)
    {
        var limit = new LauncherLimits().MaxEnvelopeBytes;
        if (!IsWebAddress(location))
        {
            var file = new FileInfo(environment.Resolve(location));
            if (!file.Exists)
            {
                return null;
            }

            return file.Length <= limit
                ? await File.ReadAllBytesAsync(file.FullName, cancellationToken).ConfigureAwait(false)
                : throw PublisherException.Signature($"The document is larger than {limit} bytes: {location}");
        }

        var url = new Uri(location);
        if (url.Scheme != Uri.UriSchemeHttps && !url.IsLoopback)
        {
            throw PublisherException.Usage($"Only https addresses are read: {location}");
        }

        using var handler = new HttpClientHandler { AllowAutoRedirect = false };
        using var client = new HttpClient(handler) { Timeout = Timeout, MaxResponseContentBufferSize = limit };
        try
        {
            using var response = await client.GetAsync(url, cancellationToken).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            return response.StatusCode == HttpStatusCode.OK
                ? await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false)
                : throw PublisherException.Store($"{location} answered {(int)response.StatusCode}.");
        }
        catch (Exception exception) when (exception is HttpRequestException
            || (exception is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw PublisherException.Store($"{location} cannot be read: {exception.Message}");
        }
    }
}

// <copyright file="LauncherHttpClient.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.DependencyInjection;

using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Transfer;

/// <summary>The HTTP client of the engine, kept apart from clients which an application registers for itself.</summary>
internal sealed class LauncherHttpClient : IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="LauncherHttpClient"/> class.</summary>
    /// <param name="options">The transfer options.</param>
    public LauncherHttpClient(TransferOptions options)
    {
        // The engine limits every request itself, by the time without progress; a download may take long.
        this.Client = new HttpClient(LauncherHttp.CreateHandler(options)) { Timeout = Timeout.InfiniteTimeSpan };
    }

    /// <summary>Gets the client.</summary>
    public HttpClient Client { get; }

    /// <inheritdoc />
    public void Dispose() => this.Client.Dispose();
}

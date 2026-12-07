// <copyright file="RecordingHandler.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Transfer;

/// <summary>Remembers which addresses a client asked for.</summary>
internal sealed class RecordingHandler : DelegatingHandler
{
    /// <summary>Initializes a new instance of the <see cref="RecordingHandler"/> class.</summary>
    /// <param name="inner">The handler which sends.</param>
    public RecordingHandler(HttpMessageHandler inner)
        : base(inner)
    {
    }

    /// <summary>Gets the requested addresses.</summary>
    public List<Uri> Urls { get; } = [];

    /// <inheritdoc />
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        lock (this.Urls)
        {
            this.Urls.Add(request.RequestUri!);
        }

        return base.SendAsync(request, cancellationToken);
    }
}

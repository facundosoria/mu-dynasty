// <copyright file="HttpFetchException.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Sources;

using System.Net;

/// <summary>A request which did not deliver, with the reason.</summary>
internal sealed class HttpFetchException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="HttpFetchException"/> class.</summary>
    /// <param name="failure">Why it failed.</param>
    /// <param name="message">The detail.</param>
    /// <param name="innerException">The cause.</param>
    public HttpFetchException(ManifestFetchFailure failure, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        this.Failure = failure;
    }

    /// <summary>Initializes a new instance of the <see cref="HttpFetchException"/> class for an error status.</summary>
    /// <param name="status">The status of the answer.</param>
    /// <param name="message">The detail.</param>
    public HttpFetchException(HttpStatusCode status, string message)
        : this(ManifestFetchFailure.HttpStatus, message)
    {
        this.Status = status;
    }

    /// <summary>Gets why it failed.</summary>
    public ManifestFetchFailure Failure { get; }

    /// <summary>Gets the status of the answer, if the status is the problem.</summary>
    public HttpStatusCode? Status { get; }

    /// <summary>
    /// Gets a value indicating whether the same request may succeed a little later. A forbidden address and most
    /// error statuses stay as they are; a server error, a timeout and a request to slow down do not.
    /// </summary>
    public bool IsTransient => this.Failure != ManifestFetchFailure.HostNotAllowed
        && this.Status is null
            or HttpStatusCode.RequestTimeout
            or HttpStatusCode.TooManyRequests
            or >= HttpStatusCode.InternalServerError;
}

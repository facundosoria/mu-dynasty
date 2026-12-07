// <copyright file="PublisherException.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher;

/// <summary>A failure which ends the command with a known exit code.</summary>
internal sealed class PublisherException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="PublisherException"/> class.</summary>
    /// <param name="code">The exit code.</param>
    /// <param name="message">What went wrong, for the person who publishes.</param>
    public PublisherException(ExitCode code, string message)
        : base(message)
    {
        this.Code = code;
    }

    /// <summary>Gets the exit code.</summary>
    public ExitCode Code { get; }

    /// <summary>A wrong command line or setting.</summary>
    /// <param name="message">What went wrong.</param>
    /// <returns>The exception.</returns>
    public static PublisherException Usage(string message) => new(ExitCode.Usage, message);

    /// <summary>A version which the gate refuses.</summary>
    /// <param name="message">What went wrong.</param>
    /// <returns>The exception.</returns>
    public static PublisherException Rejected(string message) => new(ExitCode.Rejected, message);

    /// <summary>A failure of the store or the deployment.</summary>
    /// <param name="message">What went wrong.</param>
    /// <returns>The exception.</returns>
    public static PublisherException Store(string message) => new(ExitCode.Store, message);

    /// <summary>A failure of a key, signature or verification.</summary>
    /// <param name="message">What went wrong.</param>
    /// <returns>The exception.</returns>
    public static PublisherException Signature(string message) => new(ExitCode.Signature, message);
}

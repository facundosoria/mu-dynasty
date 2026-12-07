// <copyright file="IPublisherConsole.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher;

/// <summary>The console of the publisher.</summary>
internal interface IPublisherConsole
{
    /// <summary>Gets the standard output.</summary>
    TextWriter Out { get; }

    /// <summary>Gets the error output.</summary>
    TextWriter Error { get; }

    /// <summary>Asks for a secret, which is never echoed.</summary>
    /// <param name="prompt">The question.</param>
    /// <returns>The secret. The caller clears it after use.</returns>
    char[] ReadSecret(string prompt);

    /// <summary>Asks for a line of text.</summary>
    /// <param name="prompt">The question.</param>
    /// <returns>The answer, or null when the input ended.</returns>
    string? ReadLine(string prompt);
}

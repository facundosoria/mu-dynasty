// <copyright file="ILocalUiSessionService.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.MuControl.Services.Auth;

/// <summary>
/// Manages the short-lived, local browser session used by the MuControl UI.
/// </summary>
public interface ILocalUiSessionService
{
    /// <summary>
    /// Gets a value indicating whether local UI sessions are enabled.
    /// </summary>
    bool IsEnabled { get; }

    /// <summary>
    /// Determines whether a local UI session may be issued for the request.
    /// </summary>
    /// <param name="context">The HTTP context.</param>
    /// <returns><see langword="true"/> when the request is local and same-origin.</returns>
    bool CanIssueSession(HttpContext context);

    /// <summary>
    /// Issues the local UI session cookie.
    /// </summary>
    /// <param name="context">The HTTP context.</param>
    void IssueSession(HttpContext context);

    /// <summary>
    /// Determines whether the request contains a valid local UI session.
    /// </summary>
    /// <param name="context">The HTTP context.</param>
    /// <returns><see langword="true"/> when the session cookie is valid.</returns>
    bool IsSessionAuthorized(HttpContext context);
}

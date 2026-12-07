// <copyright file="LocalUiSessionService.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using MUnique.OpenMU.MuControl.Options;

namespace MUnique.OpenMU.MuControl.Services.Auth;

/// <summary>
/// Manages an ephemeral, HTTP-only session for the loopback MuControl UI.
/// </summary>
public sealed class LocalUiSessionService : ILocalUiSessionService
{
    private const string SessionCookieName = "MuControl.LocalSession";
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(8);
    private readonly MuControlRuntimeOptions _options;
    private readonly byte[] _sessionValue = Encoding.UTF8.GetBytes(Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalUiSessionService"/> class.
    /// </summary>
    /// <param name="options">The MuControl runtime options.</param>
    public LocalUiSessionService(IOptions<MuControlRuntimeOptions> options)
    {
        this._options = options.Value;
    }

    /// <inheritdoc/>
    public bool IsEnabled => this._options.LocalUiSessionEnabled;

    /// <inheritdoc/>
    public bool CanIssueSession(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!this.IsEnabled || !IsLoopbackHost(context.Request.Host.Host))
        {
            return false;
        }

        var fetchSite = context.Request.Headers["Sec-Fetch-Site"].ToString();
        if (!string.IsNullOrEmpty(fetchSite)
            && !fetchSite.Equals("same-origin", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var originValue = context.Request.Headers.Origin.ToString();
        if (!Uri.TryCreate(originValue, UriKind.Absolute, out var origin)
            || !origin.Scheme.Equals(context.Request.Scheme, StringComparison.OrdinalIgnoreCase)
            || !origin.Host.Equals(context.Request.Host.Host, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var requestPort = context.Request.Host.Port
            ?? (context.Request.IsHttps ? 443 : 80);
        return origin.Port == requestPort;
    }

    /// <inheritdoc/>
    public void IssueSession(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Response.Cookies.Append(
            SessionCookieName,
            Encoding.UTF8.GetString(this._sessionValue),
            new CookieOptions
            {
                HttpOnly = true,
                IsEssential = true,
                MaxAge = SessionLifetime,
                Path = "/api/v1",
                SameSite = SameSiteMode.Strict,
                Secure = context.Request.IsHttps,
            });
    }

    /// <inheritdoc/>
    public bool IsSessionAuthorized(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!this.IsEnabled
            || !context.Request.Cookies.TryGetValue(SessionCookieName, out var providedValue))
        {
            return false;
        }

        var providedBytes = Encoding.UTF8.GetBytes(providedValue);
        return providedBytes.Length == this._sessionValue.Length
               && CryptographicOperations.FixedTimeEquals(providedBytes, this._sessionValue);
    }

    private static bool IsLoopbackHost(string host)
    {
        if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address);
    }
}

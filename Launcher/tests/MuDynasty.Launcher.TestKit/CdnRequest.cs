// <copyright file="CdnRequest.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.TestKit;

/// <summary>A request which the <see cref="FakeCdnServer"/> received.</summary>
/// <param name="Method">The HTTP method.</param>
/// <param name="Path">The path without the leading '/'.</param>
/// <param name="Query">The query string, including '?', or empty.</param>
/// <param name="Range">The Range header, if sent.</param>
public sealed record CdnRequest(string Method, string Path, string Query, string? Range);

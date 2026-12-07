// <copyright file="ClientInfo.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

/// <summary>How the client is started.</summary>
/// <param name="Entry">The executable which is started.</param>
/// <param name="UserFolderName">The folder of the user settings below %APPDATA%\MuMain.</param>
/// <param name="ProtocolVersion">The protocol version which the client sends, if known.</param>
public sealed record ClientInfo(ManifestPath Entry, string UserFolderName, string? ProtocolVersion);

// <copyright file="LauncherCoreOptions.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Configuration;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;

/// <summary>The configuration of the launcher engine.</summary>
/// <param name="Endpoints">Where the launcher connects to.</param>
/// <param name="Transfer">How files are downloaded.</param>
/// <param name="Limits">The size limits.</param>
/// <param name="Channel">The channel which the launcher follows.</param>
/// <param name="InstallRoot">The installation folder, %LOCALAPPDATA%\MU Dynasty by default.</param>
/// <param name="CompiledMinimumSequence">The lowest manifest sequence which this build accepts.</param>
/// <param name="LauncherVersion">The version of the running launcher.</param>
/// <param name="KeysUrls">The keys document sources: manifests/keys.json on the CDN, then the web mirror.</param>
/// <param name="CompiledMinimumKeysVersion">The lowest keys document version which this build accepts.</param>
/// <param name="PinnedPublishers">The Authenticode publishers; while empty, Authenticode is not required.</param>
public sealed record LauncherCoreOptions(
    LauncherEndpoints Endpoints,
    TransferOptions Transfer,
    LauncherLimits Limits,
    ManifestChannel Channel,
    string InstallRoot,
    long CompiledMinimumSequence,
    Version LauncherVersion,
    IReadOnlyList<Uri> KeysUrls,
    long CompiledMinimumKeysVersion,
    IReadOnlyList<PinnedPublisher> PinnedPublishers);

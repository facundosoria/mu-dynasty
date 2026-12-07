// <copyright file="InstallLayout.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Storage;

/// <summary>The folders below the install root (plan §4.1). All on the same volume.</summary>
/// <remarks>
/// <see cref="PacksDirectory"/> and <see cref="KeysCachePath"/> were added to the contract of the architecture
/// document: pack downloads (cost-zero hosting) and the cached keys document need a fixed place.
/// </remarks>
/// <param name="Root">The install root.</param>
public sealed record InstallLayout(string Root)
{
    /// <summary>Gets Root\game, the installed client.</summary>
    public string GameDirectory => Path.Combine(this.Root, "game");

    /// <summary>Gets Root\state.</summary>
    public string StateDirectory => Path.Combine(this.Root, "state");

    /// <summary>Gets Root\cache.</summary>
    public string CacheDirectory => Path.Combine(this.Root, "cache");

    /// <summary>Gets Root\cache\objects (&lt;packedSha256&gt;.part / .obj).</summary>
    public string ObjectsDirectory => Path.Combine(this.CacheDirectory, "objects");

    /// <summary>Gets Root\cache\packs, whole pack downloads (&lt;sha256&gt;.part) for servers without range support.</summary>
    public string PacksDirectory => Path.Combine(this.CacheDirectory, "packs");

    /// <summary>Gets Root\cache\staged (&lt;sha256&gt;, verified final files).</summary>
    public string StagedDirectory => Path.Combine(this.CacheDirectory, "staged");

    /// <summary>Gets Root\state\quarantine.</summary>
    public string QuarantineDirectory => Path.Combine(this.StateDirectory, "quarantine");

    /// <summary>Gets Root\state\backup.</summary>
    public string BackupDirectory => Path.Combine(this.StateDirectory, "backup");

    /// <summary>Gets Root\logs.</summary>
    public string LogsDirectory => Path.Combine(this.Root, "logs");

    /// <summary>Gets Root\state\index.json.</summary>
    public string IndexPath => Path.Combine(this.StateDirectory, "index.json");

    /// <summary>Gets Root\state\launcher-state.json.</summary>
    public string StatePath => Path.Combine(this.StateDirectory, "launcher-state.json");

    /// <summary>Gets Root\state\keys.json, the copy of the last keys document which verified.</summary>
    public string KeysCachePath => Path.Combine(this.StateDirectory, "keys.json");

    /// <summary>Gets Root\state\apply.journal.</summary>
    public string JournalPath => Path.Combine(this.StateDirectory, "apply.journal");

    /// <summary>Creates every folder of the layout which does not exist yet.</summary>
    public void EnsureCreated()
    {
        string[] directories =
        [
            this.GameDirectory,
            this.ObjectsDirectory,
            this.PacksDirectory,
            this.StagedDirectory,
            this.QuarantineDirectory,
            this.BackupDirectory,
            this.LogsDirectory,
        ];
        foreach (var directory in directories)
        {
            Directory.CreateDirectory(directory);
        }
    }
}

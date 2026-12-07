// <copyright file="ObjectJob.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Transfer;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>One stored object to download, with the contents which come out of it.</summary>
internal sealed class ObjectJob
{
    /// <summary>Initializes a new instance of the <see cref="ObjectJob"/> class.</summary>
    /// <param name="outputs">One file for each content stored as these bytes.</param>
    public ObjectJob(IReadOnlyList<ManifestFile> outputs)
    {
        this.Outputs = outputs;
    }

    /// <summary>Gets one file for each content stored as these bytes.</summary>
    public IReadOnlyList<ManifestFile> Outputs { get; }

    /// <summary>Gets the first file, which also tells where the bytes are.</summary>
    public ManifestFile File => this.Outputs[0];

    /// <summary>Gets the stored object.</summary>
    public ManifestObject Stored => this.File.Object;

    /// <summary>Gets the position after the last byte inside the pack.</summary>
    public long End => this.Stored.Offset + this.Stored.PackedSize;

    /// <summary>Gets or sets a value indicating whether every output is staged.</summary>
    public bool IsStaged { get; set; }
}

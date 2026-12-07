// <copyright file="PublishReport.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Reporting;

using System.Text.Json;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Publisher.Objects;

/// <summary>What a publication did: <c>publish-report.json</c> and the console summary.</summary>
internal sealed record PublishReport
{
    /// <summary>The file name of the report.</summary>
    public const string FileName = "publish-report.json";

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    /// <summary>Gets the channel.</summary>
    public required string Channel { get; init; }

    /// <summary>Gets the version.</summary>
    public required string Version { get; init; }

    /// <summary>Gets the sequence.</summary>
    public required long Sequence { get; init; }

    /// <summary>Gets the files which are new or changed.</summary>
    public required IReadOnlyList<string> NewFiles { get; init; }

    /// <summary>Gets the number of files.</summary>
    public required int FileCount { get; init; }

    /// <summary>Gets the number of distinct stored objects.</summary>
    public required int ObjectCount { get; init; }

    /// <summary>Gets the size of all files.</summary>
    public required long TotalBytes { get; init; }

    /// <summary>Gets the number of packs of the manifest.</summary>
    public required int PackCount { get; init; }

    /// <summary>Gets the size of all packs of the manifest.</summary>
    public required long PackBytes { get; init; }

    /// <summary>Gets the number of packs written to the store.</summary>
    public required int UploadedPacks { get; init; }

    /// <summary>Gets the bytes written to the store.</summary>
    public required long UploadedBytes { get; init; }

    /// <summary>Gets the files which were not compressed again.</summary>
    public required int ReusedFiles { get; init; }

    /// <summary>Gets a value indicating whether everything was packed again.</summary>
    public required bool Compacted { get; init; }

    /// <summary>Gets the totals of each kind of file.</summary>
    public required IReadOnlyDictionary<string, KindTotals> Kinds { get; init; }

    /// <summary>Gets the size of the envelope.</summary>
    public required long EnvelopeBytes { get; init; }

    /// <summary>Gets the size of the full package, or null.</summary>
    public long? FullPackageSize { get; init; }

    /// <summary>Gets the hash of the full package, or null.</summary>
    public string? FullPackageSha256 { get; init; }

    /// <summary>Gets the warnings.</summary>
    public required IReadOnlyList<string> Warnings { get; init; }

    /// <summary>The totals of each kind of file.</summary>
    /// <param name="packed">The packs.</param>
    /// <returns>The totals by the name of the kind.</returns>
    public static IReadOnlyDictionary<string, KindTotals> TotalsByKind(PackResult packed)
        => Enum.GetValues<FileKind>().ToDictionary(
            kind => kind.ToString().ToLowerInvariant(),
            kind =>
            {
                var files = packed.Files.Where(file => file.File.Kind == kind).ToList();
                return new KindTotals(files.Count, files.Sum(file => file.File.Size), files.Sum(file => file.Object.PackedSize));
            },
            StringComparer.Ordinal);

    /// <summary>The report as JSON.</summary>
    /// <returns>The bytes.</returns>
    public byte[] ToJson() => JsonSerializer.SerializeToUtf8Bytes(this, Options);

    /// <summary>Prints the summary.</summary>
    /// <param name="output">Where to print.</param>
    public void Print(TextWriter output)
    {
        output.WriteLine($"Channel {this.Channel}, version {this.Version}, sequence {this.Sequence}.");
        output.WriteLine($"Files: {this.FileCount} ({this.TotalBytes} bytes), distinct objects: {this.ObjectCount}.");
        foreach (var (kind, totals) in this.Kinds)
        {
            output.WriteLine($"  {kind}: {totals.Files} files, {totals.Bytes} bytes, {totals.PackedBytes} stored.");
        }

        output.WriteLine($"Packs: {this.PackCount} ({this.PackBytes} bytes){(this.Compacted ? ", compacted" : string.Empty)}.");
        output.WriteLine($"New packs: {this.UploadedPacks} ({this.UploadedBytes} bytes). Reused files: {this.ReusedFiles}.");
        output.WriteLine($"New or changed files: {this.NewFiles.Count}. Envelope: {this.EnvelopeBytes} bytes.");
        if (this.FullPackageSha256 is not null)
        {
            output.WriteLine($"Full package: {this.FullPackageSize} bytes, SHA-256 {this.FullPackageSha256}.");
        }
    }

    /// <summary>Counts and sizes of one kind of file.</summary>
    /// <param name="Files">The number of files.</param>
    /// <param name="Bytes">Their size.</param>
    /// <param name="PackedBytes">Their stored size.</param>
    internal sealed record KindTotals(int Files, long Bytes, long PackedBytes);
}

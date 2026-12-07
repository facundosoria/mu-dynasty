// <copyright file="LogoArt.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Controls;

using System.IO;
using System.Windows.Media;
using System.Xml.Linq;

/// <summary>
/// The pieces of the "Alas Élficas" logo, read from the SVG file of the web so that each piece can move on its
/// own. The order of the elements of that file is the contract.
/// </summary>
public sealed class LogoArt
{
    /// <summary>The feathers of each wing.</summary>
    public const int FeathersPerWing = 5;

    private const int PathsAfterWings = 7;

    private LogoArt(IReadOnlyList<Geometry> left, IReadOnlyList<Geometry> right, IReadOnlyList<Geometry> paths)
    {
        this.LeftFeathers = left;
        this.RightFeathers = right;
        this.Core = paths[0];
        this.CoreLine = paths[1];
        this.Letter = paths[2];
        this.Gem = paths[3];
        this.Name = paths[4];
        this.SubtitleLines = paths[5];
        this.Subtitle = paths[6];
    }

    /// <summary>Gets the feathers of the left wing, from the top one.</summary>
    public IReadOnlyList<Geometry> LeftFeathers { get; }

    /// <summary>Gets the feathers of the right wing, from the top one.</summary>
    public IReadOnlyList<Geometry> RightFeathers { get; }

    /// <summary>Gets the diamond.</summary>
    public Geometry Core { get; }

    /// <summary>Gets the inner line of the diamond.</summary>
    public Geometry CoreLine { get; }

    /// <summary>Gets the "M".</summary>
    public Geometry Letter { get; }

    /// <summary>Gets the gem.</summary>
    public Geometry Gem { get; }

    /// <summary>Gets the letters of "MU DYNASTY".</summary>
    public Geometry Name { get; }

    /// <summary>Gets the two lines beside the subtitle.</summary>
    public Geometry SubtitleLines { get; }

    /// <summary>Gets the letters of the subtitle.</summary>
    public Geometry Subtitle { get; }

    /// <summary>Reads the pieces from the SVG file.</summary>
    /// <param name="svg">The file.</param>
    /// <returns>The pieces.</returns>
    /// <exception cref="InvalidDataException">When the file does not have the expected pieces.</exception>
    public static LogoArt Load(Stream svg)
    {
        XNamespace ns = "http://www.w3.org/2000/svg";
        var root = XDocument.Load(svg).Root ?? throw new InvalidDataException("The logo file is empty.");
        var wings = root.Element(ns + "g")?.Elements(ns + "g").Select(wing => Read(wing.Elements(ns + "path"))).ToList();
        var paths = Read(root.Elements(ns + "path"));
        if (wings is not { Count: 2 } || wings.Any(wing => wing.Count != FeathersPerWing) || paths.Count != PathsAfterWings)
        {
            throw new InvalidDataException("The logo file does not have the expected pieces.");
        }

        return new LogoArt(wings[0], wings[1], paths);
    }

    private static List<Geometry> Read(IEnumerable<XElement> paths) => paths.Select(path =>
    {
        var data = path.Attribute("d")?.Value ?? throw new InvalidDataException("A path of the logo has no data.");

        // SVG fills with the non zero rule, which the mini language of WPF selects with "F1".
        var geometry = Geometry.Parse("F1 " + data);
        geometry.Freeze();
        return geometry;
    }).ToList();
}

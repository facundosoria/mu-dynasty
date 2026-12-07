// <copyright file="ThemeTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.Themes;

using System.IO;
using System.Text.RegularExpressions;
using MuDynasty.Launcher.App.Controls;
using MuDynasty.Launcher.App.Resources;

/// <summary>Colors and sizes live in the themes, and every text and asset is there.</summary>
[TestFixture]
public partial class ThemeTests
{
    // The tokens of the web and of the approved mockup, with their values.
    private static readonly (string Name, string Value)[] WebTokens =
    [
        ("Obsidian", "#FF0B0912"), ("Night", "#FF110C1B"), ("Ink", "#FF171124"), ("VioletDeep", "#FF2A1A45"),
        ("VioletMid", "#FF4A2F78"), ("Violet", "#FF6B4FA0"), ("AmethystStrong", "#FFA688F5"), ("Amethyst", "#FFB79BFF"),
        ("AmethystLight", "#FFC9B5FF"), ("AmethystPale", "#FFD6C6FF"), ("Rose", "#FFC2456B"), ("RoseLight", "#FFE8A2B8"),
        ("WhiteViolet", "#FFF3EFFF"), ("Silver", "#FFE6E8EC"), ("Mist", "#FFD8D3E6"), ("MistSoft", "#FFA9A1C0"),
        ("MistDim", "#FF8F88A6"), ("Green", "#FF8FD19E"), ("MetalWhite", "#FFFFFFFF"), ("MetalLight", "#FFEEF0F3"),
        ("MetalBase", "#FFD9DDE3"), ("MetalSoft", "#FFC9CED6"), ("MetalShade", "#FFA3A9B3"), ("MetalDark", "#FF8D939E"),
        ("WingTip", "#FF9A7EF0"), ("GemCore", "#FFF4EEFF"),
    ];

    private static readonly string[] AlphaTokens =
    [
        "Surface", "BorderSubtle", "BorderDefault", "BorderStrong", "BorderControl", "ControlBack", "GlowOuter",
        "GlowInner", "GlowButton", "RoseWash", "Scrim", "Shadow", "AuraCore", "AuraHalo",
    ];

    /// <summary>Views contain no color literal.</summary>
    [Test]
    public void ViewsContainNoColorLiterals()
    {
        var views = Sources.Files("Views", "*.xaml").ToList();

        Assert.That(views, Has.Count.GreaterThanOrEqualTo(4));
        foreach (var view in views)
        {
            Assert.That(File.ReadAllText(view), Does.Not.Contain("#"), Path.GetFileName(view));
        }
    }

    /// <summary>Views name no color either; only the tokens do.</summary>
    [Test]
    public void ViewsNameNoColors()
    {
        foreach (var view in Sources.Files("Views", "*.xaml"))
        {
            Assert.That(NamedColor().IsMatch(File.ReadAllText(view)), Is.False, Path.GetFileName(view));
        }
    }

    /// <summary>Every token of the web exists with its value, as a color and as a brush.</summary>
    [Test]
    public void UmbraDefinesEveryWebToken()
    {
        var tokens = Sources.Load("Themes", "Umbra.xaml").Root!.Elements()
            .ToDictionary(element => element.Attribute(Sources.Xaml + "Key")!.Value, element => element.Value);

        Assert.Multiple(() =>
        {
            foreach (var (name, value) in WebTokens)
            {
                Assert.That(tokens, Does.ContainKey("Umbra." + name).WithValue(value));
                Assert.That(tokens, Does.ContainKey("Umbra.Brush." + name));
            }

            foreach (var name in AlphaTokens)
            {
                Assert.That(tokens, Does.ContainKey("Umbra." + name));
                Assert.That(tokens, Does.ContainKey("Umbra.Brush." + name));
            }
        });
    }

    /// <summary>The scene uses the palette only, at any transparency; no gold anywhere.</summary>
    [Test]
    public void TheSceneUsesThePaletteOnly()
    {
        var palette = WebTokens.Select(token => token.Value[3..]).ToHashSet();
        var used = HexColor().Matches(File.ReadAllText(Path.Combine(Sources.App, "Themes", "Scene.xaml")))
            .Select(match => match.Value[3..]);

        Assert.That(used.Distinct().Where(color => !palette.Contains(color)), Is.Empty);
    }

    /// <summary>Every token which a view, a style or a control asks for exists.</summary>
    [Test]
    public void EveryUsedTokenExists()
    {
        var defined = Sources.Files("Themes", "*.xaml")
            .SelectMany(file => KeyDefinition().Matches(File.ReadAllText(file)))
            .Select(match => match.Groups[1].Value)
            .ToHashSet();
        var used = new[] { "Themes", "Views", "Controls" }
            .SelectMany(folder => Sources.Files(folder, "*.xaml").Concat(Sources.Files(folder, "*.cs")))
            .SelectMany(file => TokenUse().Matches(File.ReadAllText(file)))
            .Select(match => match.Groups[1].Value)
            .Distinct();

        Assert.That(used.Where(key => !defined.Contains(key)), Is.Empty);
    }

    /// <summary>Everything which can be used has an accessible name.</summary>
    [Test]
    public void EveryInteractiveElementHasAName()
    {
        string[] interactive = ["Button", "ComboBox", "Slider", "CheckBox", "RadioButton", "TextBox", "UmbraProgressBar"];
        foreach (var view in Sources.Files("Views", "*.xaml"))
        {
            var unnamed = System.Xml.Linq.XDocument.Load(view).Descendants()
                .Where(element => interactive.Contains(element.Name.LocalName))
                .Where(element => element.Attribute("AutomationProperties.Name") is null)
                .Select(element => element.Name.LocalName);

            Assert.That(unnamed, Is.Empty, Path.GetFileName(view));
        }
    }

    /// <summary>The texts of the resource file and the properties which read them are the same.</summary>
    [Test]
    public void StringsAndPropertiesMatch()
    {
        var keys = Sources.Load("Resources", "Strings.resx").Root!.Elements("data")
            .Select(data => data.Attribute("name")!.Value).ToList();
        var properties = typeof(Strings).GetProperties()
            .Where(property => property.PropertyType == typeof(string)).ToList();

        Assert.That(properties.Select(property => property.Name), Is.EquivalentTo(keys));
        foreach (var property in properties)
        {
            Assert.That(property.GetValue(null), Is.Not.EqualTo(property.Name).And.Not.Empty, property.Name);
        }
    }

    /// <summary>The fonts ship with their licenses.</summary>
    /// <param name="file">The file below Assets/Fonts.</param>
    [TestCase("CormorantUnicase-Medium.ttf")]
    [TestCase("CormorantUnicase-Bold.ttf")]
    [TestCase("JosefinSans-Light.ttf")]
    [TestCase("JosefinSans-Regular.ttf")]
    [TestCase("JosefinSans-SemiBold.ttf")]
    [TestCase("OFL-CormorantUnicase.txt")]
    [TestCase("OFL-JosefinSans.txt")]
    public void FontsAndLicensesArePresent(string file)
        => Assert.That(Path.Combine(Sources.App, "Assets", "Fonts", file), Does.Exist);

    /// <summary>The logo file has the pieces which the animation moves.</summary>
    [Test]
    public void TheLogoHasItsPieces()
    {
        using var svg = File.OpenRead(Path.Combine(Sources.App, "Assets", "Logo", "mu-dynasty-logo.svg"));

        var logo = LogoArt.Load(svg);

        Assert.That(logo.LeftFeathers, Has.Count.EqualTo(LogoArt.FeathersPerWing));
        Assert.That(logo.RightFeathers, Has.Count.EqualTo(LogoArt.FeathersPerWing));
        Assert.That(logo.Name.Bounds.Width, Is.GreaterThan(logo.Core.Bounds.Width));
    }

    /// <summary>The error text reads well on the surface of the strip, and so do the other small texts.</summary>
    /// <param name="text">The token of the text.</param>
    /// <param name="back">The token of the background.</param>
    [TestCase("RoseLight", "Ink")]
    [TestCase("MistSoft", "Ink")]
    [TestCase("MistDim", "Ink")]
    [TestCase("Green", "Ink")]
    [TestCase("Obsidian", "MetalSoft")]
    public void SmallTextHasEnoughContrast(string text, string back)
    {
        double Luminance(string name)
        {
            var value = WebTokens.Single(token => token.Name == name).Value;
            double Channel(int index)
            {
                var part = Convert.ToInt32(value.Substring(3 + (2 * index), 2), 16) / 255d;
                return part <= 0.03928 ? part / 12.92 : Math.Pow((part + 0.055) / 1.055, 2.4);
            }

            return (0.2126 * Channel(0)) + (0.7152 * Channel(1)) + (0.0722 * Channel(2));
        }

        var first = Luminance(text) + 0.05;
        var second = Luminance(back) + 0.05;

        Assert.That(Math.Max(first, second) / Math.Min(first, second), Is.GreaterThanOrEqualTo(4.5));
    }

    [GeneratedRegex("\"(White|Black|Gray|Red|Green|Blue|Yellow|Gold|Orange|Purple|Violet|Silver)\"")]
    private static partial Regex NamedColor();

    [GeneratedRegex("#[0-9A-F]{8}")]
    private static partial Regex HexColor();

    [GeneratedRegex("x:Key=\"([^\"]+)\"")]
    private static partial Regex KeyDefinition();

    [GeneratedRegex("(?:Resource |\\(\"|\")(Umbra\\.[A-Za-z0-9.]*[A-Za-z0-9])(?=[}\"])")]
    private static partial Regex TokenUse();
}

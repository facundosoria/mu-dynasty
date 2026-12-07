// <copyright file="ConfigTemplateTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Tests.Filtering;

using MuDynasty.Launcher.Publisher.Building;

/// <summary>Setting <c>[Client] Name</c> leaves every other byte alone.</summary>
[TestFixture]
public class ConfigTemplateTests
{
    /// <summary>The name is replaced, added to the section or added with the section.</summary>
    /// <param name="template">The template.</param>
    /// <param name="expected">The result.</param>
    [TestCase("[Client]\r\n; note\r\nName=\r\n[LOGIN]\r\nName=x\r\n", "[Client]\r\n; note\r\nName=MU Dynasty\r\n[LOGIN]\r\nName=x\r\n")]
    [TestCase("[client]\n name = old value\nOther=1\n", "[client]\n name =MU Dynasty\nOther=1\n")]
    [TestCase("[Client]\r\nName=old", "[Client]\r\nName=MU Dynasty")]
    [TestCase("[Client]\r\nOther=1\r\n", "[Client]\r\nName=MU Dynasty\r\nOther=1\r\n")]
    [TestCase("[Client]", "[Client]\r\nName=MU Dynasty\r\n")]
    [TestCase("[LOGIN]\nName=keep\n", "[LOGIN]\nName=keep\n[Client]\nName=MU Dynasty\n")]
    [TestCase("[LOGIN]\r\nName=keep", "[LOGIN]\r\nName=keep\r\n[Client]\r\nName=MU Dynasty\r\n")]
    [TestCase("", "[Client]\r\nName=MU Dynasty\r\n")]
    public void SetsOnlyTheClientName(string template, string expected)
    {
        var result = ConfigTemplate.SetClientName(Encoding.UTF8.GetBytes(template), "MU Dynasty");

        Assert.That(Encoding.UTF8.GetString(result), Is.EqualTo(expected));
    }

    /// <summary>A byte order mark and bytes which are not UTF-8 survive.</summary>
    [Test]
    public void KeepsOtherBytes()
    {
        byte[] template = [0xEF, 0xBB, 0xBF, .. "[Client]\r\nName=\r\n; "u8, 0xE9, 0x80, 0x0D, 0x0A];

        var result = ConfigTemplate.SetClientName(template, "MU Dynasty");

        byte[] expected = [0xEF, 0xBB, 0xBF, .. "[Client]\r\nName=MU Dynasty\r\n; "u8, 0xE9, 0x80, 0x0D, 0x0A];
        Assert.That(result, Is.EqualTo(expected));
    }

    /// <summary>A UTF-16 template cannot be edited byte by byte.</summary>
    [Test]
    public void Utf16IsRefused()
        => Assert.Throws<PublisherException>(() => ConfigTemplate.SetClientName([0xFF, 0xFE, 0x5B, 0x00], "MU Dynasty"));
}

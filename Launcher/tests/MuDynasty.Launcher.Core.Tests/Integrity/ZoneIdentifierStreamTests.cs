// <copyright file="ZoneIdentifierStreamTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Integrity;

using MuDynasty.Launcher.Core.Integrity;

/// <summary>Checks what counts as the download mark of Windows.</summary>
[TestFixture]
public class ZoneIdentifierStreamTests
{
    /// <summary>The section header, "key=value" lines and a numeric zone are required.</summary>
    /// <param name="content">The stream.</param>
    /// <param name="valid">Whether it is a mark.</param>
    [TestCase("[ZoneTransfer]\r\nZoneId=3\r\n", true)]
    [TestCase("[ZoneTransfer]\nZoneId=0", true)]
    [TestCase("[ZoneTransfer]\r\nAppZoneId=4\r\nZoneId=3\r\n\r\nHostUrl=https://example.invalid/día?x=1\r\n", true)]
    [TestCase("", false)]
    [TestCase("[ZoneTransfer]", false)]
    [TestCase("[ZoneTransfer]\r\n", false)]
    [TestCase("[ZoneTransfer]ZoneId=3", false)]
    [TestCase(" [ZoneTransfer]\r\nZoneId=3", false)]
    [TestCase("[zonetransfer]\r\nZoneId=3", false)]
    [TestCase("ZoneId=3\r\n", false)]
    [TestCase("MZ", false)]
    [TestCase("[ZoneTransfer]\r\nZoneId=\r\n", false)]
    [TestCase("[ZoneTransfer]\r\nZoneId=3a\r\n", false)]
    [TestCase("[ZoneTransfer]\r\nHostUrl=x\r\n", false)]
    [TestCase("[ZoneTransfer]\r\nZoneId=3\r\nfree text\r\n", false)]
    [TestCase("[ZoneTransfer]\r\nZoneId=3\r\n=value\r\n", false)]
    [TestCase("[ZoneTransfer]\r\nZoneId=3\r\nbad key=value\r\n", false)]
    [TestCase("[ZoneTransfer]\r\nZoneId=3\r\nHostUrl=a\0b\r\n", false)]
    public void ContentIsChecked(string content, bool valid)
        => Assert.That(ZoneIdentifierStream.IsValid(Encoding.UTF8.GetBytes(content)), Is.EqualTo(valid));

    /// <summary>A mark may fill 4 KiB and not one byte more.</summary>
    /// <param name="length">The length.</param>
    /// <param name="valid">Whether it is a mark.</param>
    [TestCase(4096, true)]
    [TestCase(4097, false)]
    public void SizeIsLimited(int length, bool valid)
    {
        var content = "[ZoneTransfer]\r\nZoneId=3\r\nHostUrl=".PadRight(length, 'a');

        Assert.That(ZoneIdentifierStream.IsValid(Encoding.ASCII.GetBytes(content)), Is.EqualTo(valid));
    }
}

// <copyright file="AuthenticodeTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Tests.Signing;

using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using Moq;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Publisher.Signing;
using MuDynasty.Launcher.Publisher.Tests.Support;

/// <summary>Authenticode is only required while a publisher is pinned.</summary>
[TestFixture]
public class AuthenticodeTests : PublisherTestBase
{
    /// <summary>Without a pinned publisher nothing is checked.</summary>
    [Test]
    public void NotCheckedWithoutAPublisher()
    {
        var verifier = new Mock<IAuthenticodeVerifier>(MockBehavior.Strict);
        this.Fixture.Authenticode = verifier.Object;
        this.Fixture.PublishKeys();

        this.Fixture.Publish();

        verifier.VerifyNoOtherCalls();
    }

    /// <summary>With a pinned publisher an unsigned program stops the publication.</summary>
    [Test]
    public void UnsignedExecutableIsRefused()
    {
        this.Pin(AuthenticodeResult.NotSigned);

        Assert.That(this.Fixture.Run([.. this.Fixture.PublishArguments()]), Is.EqualTo(2));
        Assert.That(this.Fixture.Console.Text, Does.Contain("Main.exe: NotSigned"));
    }

    /// <summary>Signed programs pass.</summary>
    [Test]
    public void SignedExecutablesPass()
    {
        this.Pin(AuthenticodeResult.Valid);

        this.Fixture.Publish();
    }

    /// <summary>The test channel may skip the signature, and the register says so.</summary>
    [Test]
    public void TestChannelMaySkipAndTheRegisterRecordsIt()
    {
        this.Pin(AuthenticodeResult.NotSigned);

        this.Fixture.Publish("1.0.0", "test", "--allow-unsigned-executables");

        var line = File.ReadAllLines(Path.Combine(this.Fixture.Releases, "test.log")).Single();
        Assert.That(JsonNode.Parse(line)!["unsignedExecutables"]!.GetValue<bool>(), Is.True);
    }

    /// <summary>The stable channel may not skip it.</summary>
    [Test]
    public void StableChannelMayNotSkip()
    {
        this.Pin(AuthenticodeResult.NotSigned);

        Assert.That(this.Fixture.Run([.. this.Fixture.PublishArguments(), "--allow-unsigned-executables"]), Is.EqualTo(2));
    }

    /// <summary>The Windows check tells signed, unsigned and foreign files apart, without the network.</summary>
    [Test]
    public void WindowsVerifierReadsSignatures()
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Ignore("Authenticode exists on Windows.");
        }

        var verifier = new AuthenticodeVerifier(checkRevocation: false);
        var foreign = new PinnedPublisher("Somebody Else", new string('0', 64));
        var unsigned = Path.Combine(this.Fixture.Source, "Main.exe");

        // The runtime libraries of .NET carry an embedded Authenticode signature.
        var signed = Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "System.Private.CoreLib.dll");

        Assert.That(Verify(verifier, unsigned, foreign), Is.EqualTo(AuthenticodeResult.NotSigned));
        Assert.That(Verify(verifier, signed, foreign), Is.EqualTo(AuthenticodeResult.WrongPublisher));
    }

    private static AuthenticodeResult Verify(AuthenticodeVerifier verifier, string path, PinnedPublisher publisher)
    {
        using var handle = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return verifier.Verify(handle, path, [publisher]);
    }

    private void Pin(AuthenticodeResult result)
    {
        var verifier = new Mock<IAuthenticodeVerifier>();
        verifier
            .Setup(mock => mock.Verify(
                It.IsAny<Microsoft.Win32.SafeHandles.SafeFileHandle>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyList<PinnedPublisher>>()))
            .Returns(result);
        this.Fixture.Authenticode = verifier.Object;
        var rules = JsonNode.Parse(File.ReadAllText(this.Fixture.RulesPath))!;
        rules["authenticode"]!["publishers"] = new JsonArray(
            new JsonObject { ["subjectCommonName"] = "MU Dynasty", ["issuerThumbprintSha256"] = new string('1', 64) });
        File.WriteAllText(this.Fixture.RulesPath, rules.ToJsonString());
        Assert.That(this.Fixture.PublishKeys(), Is.Zero);
    }
}

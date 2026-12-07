// <copyright file="PathAndLimitAttackTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Attacks;

using System.Text.Json.Nodes;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Workflow;
using MuDynasty.Launcher.TestKit;

/// <summary>A3 and A15: a validly signed manifest which names dangerous paths or is far too large.</summary>
[TestFixture]
[Category("Attack")]
public class PathAndLimitAttackTests
{
    // A manifest path may have this many characters.
    private const int MaxPathLength = 240;

    /// <summary>A3: the reader refuses the whole manifest.</summary>
    /// <param name="path">The path of one of its files.</param>
    [TestCaseSource(nameof(DangerousPaths))]
    public void A3ADangerousPathRefusesTheManifest(string path)
    {
        var builder = new ManifestBuilder().AddFile(path, "x"u8.ToArray());

        Assert.That(
            AttackHarness.RejectionOf(() => AttackHarness.Read(builder.BuildEnvelope())),
            Is.EqualTo(ManifestRejectionReason.InvalidPath));
    }

    /// <summary>A3: the longest allowed path is accepted, so the limit above is exact.</summary>
    [Test]
    public void A3ControlTheLongestPathIsAccepted()
    {
        var builder = new ManifestBuilder().AddFile(new string('a', MaxPathLength), "x"u8.ToArray());

        Assert.That(() => AttackHarness.Read(builder.BuildEnvelope()), Throws.Nothing);
    }

    /// <summary>A3: two names which Windows takes for the same file, or a file which is also a folder.</summary>
    /// <param name="first">The first path.</param>
    /// <param name="second">The second path.</param>
    [TestCase("Data/Evil.bmd", "data/evil.bmd")]
    [TestCase("main.EXE", "Data/x")]
    [TestCase("Data/a", "Data/a/b")]
    [TestCase("data/A", "Data/a/b")]
    [TestCase("Main.exe/x.bmd", "Data/x")]
    public void A3CollidingPathsRefuseTheManifest(string first, string second)
    {
        var builder = new ManifestBuilder()
            .AddFile(first, "first"u8.ToArray(), FileKind.Executable)
            .AddFile(second, "second"u8.ToArray(), FileKind.Executable);

        Assert.That(
            AttackHarness.RejectionOf(() => AttackHarness.Read(builder.BuildEnvelope())),
            Is.EqualTo(ManifestRejectionReason.DuplicatePath));
    }

    /// <summary>A3: the entry point and the user folder cannot leave their folders either.</summary>
    /// <param name="property">The property of the client block.</param>
    /// <param name="value">The hostile value.</param>
    [TestCase("entry", "../Main.exe")]
    [TestCase("entry", "C:/Windows/System32/cmd.exe")]
    [TestCase("entry", "Data/Local/Item.bmd")]
    [TestCase("userFolderName", "..")]
    [TestCase("userFolderName", "a/b")]
    [TestCase("userFolderName", @"..\..\Startup")]
    [TestCase("userFolderName", "NUL")]
    public void A3AHostileClientBlockRefusesTheManifest(string property, string value)
    {
        var builder = new ManifestBuilder().Mutate(document => document["client"]![property] = value);

        Assert.That(() => AttackHarness.Read(builder.BuildEnvelope()), Throws.InstanceOf<ManifestRejectedException>());
    }

    /// <summary>A3: nothing of such a manifest reaches the disk of an installed game.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A3AnInstalledLauncherWritesNothingOfATraversalManifestAsync()
    {
        await using var harness = await AttackHarness.InstallAsync().ConfigureAwait(false);
        var before = Directory.GetFiles(harness.Install.Root, "*", SearchOption.AllDirectories);
        var evil = harness.NewVersion("6.6.6", AttackHarness.InstalledSequence + 1)
            .AddFile("../../evil.dll", "MZ"u8.ToArray(), FileKind.Executable);
        harness.Publish(evil);

        var workflow = await harness.OpenAndStartAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(workflow.Current.Phase, Is.EqualTo(LauncherPhase.Error));
            var after = Directory.GetFiles(harness.Install.Root, "*", SearchOption.AllDirectories);
            Assert.That(after.Except(before).Select(Path.GetFileName), Has.None.EqualTo("evil.dll"));
        });
    }

    /// <summary>A15: an envelope one byte over the limit is refused before it is even parsed or copied.</summary>
    [Test]
    public void A15AnEnvelopeOverTheLimitIsRefusedWithoutAllocating()
    {
        var limits = new LauncherLimits();
        var envelope = new byte[limits.MaxEnvelopeBytes + 1];
        var reader = ManifestReaderFactory.Create(TestKeys.RootRing, limits);
        var keys = new KeysBuilder().BuildVerified();
        var options = new ManifestReadOptions(ManifestChannel.Stable, 0, TestClock.Now, TestClock.Tolerance);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var exception = Assert.Throws<ManifestRejectedException>(() => reader.Read(envelope, options, keys));
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Multiple(() =>
        {
            Assert.That(exception!.Reason, Is.EqualTo(ManifestRejectionReason.EnvelopeTooLarge));
            Assert.That(allocated, Is.LessThan(1024 * 1024), "bytes allocated to refuse it");
        });
    }

    /// <summary>A15: a payload over its limit cannot arrive, because its envelope is already over the limit.</summary>
    [Test]
    public void A15AnOversizedPayloadDoesNotFitTheDefaultEnvelope()
    {
        var limits = new LauncherLimits();
        var envelope = TestSigner.CreateEnvelope(
            new byte[limits.MaxPayloadBytes + 1], TestSigningDomain.Manifest, TestKeys.PubStable, TestKeys.Exec);

        Assert.That(
            AttackHarness.RejectionOf(() => AttackHarness.Read(envelope, limits: limits)),
            Is.EqualTo(ManifestRejectionReason.EnvelopeTooLarge));
    }

    /// <summary>A15: with room in the envelope, the payload limit itself applies.</summary>
    [Test]
    public void A15APayloadOverTheLimitIsRefused()
    {
        var limits = new LauncherLimits();
        var roomy = limits with { MaxEnvelopeBytes = 2 * limits.MaxPayloadBytes };
        var envelope = TestSigner.CreateEnvelope(
            new byte[limits.MaxPayloadBytes + 1], TestSigningDomain.Manifest, TestKeys.PubStable, TestKeys.Exec);

        Assert.That(
            AttackHarness.RejectionOf(() => AttackHarness.Read(envelope, limits: roomy)),
            Is.EqualTo(ManifestRejectionReason.PayloadTooLarge));
    }

    /// <summary>A15: one file more than the limit, in a manifest which is otherwise valid and signed.</summary>
    [Test]
    public void A15OneFileOverTheLimitIsRefused()
    {
        var limits = new LauncherLimits();
        var document = new ManifestBuilder().BuildDocument();
        var files = document["files"]!.AsArray();
        var template = files.Last()!.AsObject();
        for (var number = files.Count; number <= limits.MaxFiles; number++)
        {
            // The same stored range with the same content is allowed to be listed under many names.
            var copy = template.DeepClone().AsObject();
            copy["path"] = $"Data/{number}";
            files.Add((JsonNode)copy);
        }

        var payload = Encoding.UTF8.GetBytes(document.ToJsonString());
        var envelope = TestSigner.CreateEnvelope(payload, TestSigningDomain.Manifest, TestKeys.PubStable, TestKeys.Exec);

        Assert.Multiple(() =>
        {
            Assert.That(files, Has.Count.EqualTo(limits.MaxFiles + 1));
            Assert.That(envelope, Has.Length.LessThanOrEqualTo(limits.MaxEnvelopeBytes), "the file limit is what applies");
            Assert.That(
                AttackHarness.RejectionOf(() => AttackHarness.Read(envelope, limits: limits)),
                Is.EqualTo(ManifestRejectionReason.LimitsExceeded));
        });
    }

    /// <summary>A15: sizes which would overflow or exhaust the disk are refused.</summary>
    /// <param name="size">The claimed size of a file.</param>
    [TestCase(long.MaxValue)]
    [TestCase(-1L)]
    public void A15AnImpossibleSizeIsRefused(long size)
    {
        var builder = new ManifestBuilder().Mutate(document => document["files"]![2]!["size"] = size);

        Assert.That(() => AttackHarness.Read(builder.BuildEnvelope()), Throws.InstanceOf<ManifestRejectedException>());
    }

    /// <summary>A15: deeply nested JSON is refused instead of overflowing the stack.</summary>
    [Test]
    public void A15DeeplyNestedJsonIsRefused()
    {
        var bytes = Encoding.UTF8.GetBytes(new string('[', 1_000_000));

        Assert.That(
            AttackHarness.RejectionOf(() => AttackHarness.Read(bytes)),
            Is.EqualTo(ManifestRejectionReason.MalformedEnvelope));
    }

    private static IEnumerable<string> DangerousPaths()
    {
        yield return "../evil.dll";
        yield return "Data/../../evil.dll";
        yield return "Data/./evil.bmd";
        yield return "/Windows/evil.bmd";
        yield return "C:/Windows/evil.bmd";
        yield return "C:evil.bmd";
        yield return @"\\server\share\evil.bmd";
        yield return @"..\evil.bmd";
        yield return @"Data\evil.bmd";
        yield return "Main.exe:evil";
        yield return "Data/a.bmd::$DATA";
        yield return "CON";
        yield return "Data/nul.bmd";
        yield return "COM1.txt";
        yield return "Data/LPT\u00B9";
        yield return "conin$";
        yield return "Data/aux .bmd";
        yield return "Data/evil.bmd.";
        yield return "Data/evil.bmd ";
        yield return "Data//evil.bmd";
        yield return "Data/";
        yield return "MAIN~1.EXE";
        yield return "Data/a\u0000b";
        yield return "Data/a\u202Egnp.exe";
        yield return "Data/a\u00A0";
        yield return "Data/a\u3164";
        yield return "Data/a?b";
        yield return new string('a', MaxPathLength + 1);
    }
}

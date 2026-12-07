// <copyright file="KeyAttackTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Attacks;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Core.Sources;
using MuDynasty.Launcher.Core.Storage;
using MuDynasty.Launcher.Core.Tests.EndToEnd;
using MuDynasty.Launcher.Core.Tests.Launch;
using MuDynasty.Launcher.Core.Workflow;
using MuDynasty.Launcher.TestKit;

/// <summary>A2 and A16 to A20: stolen, revoked or misused keys, and old documents served again.</summary>
[TestFixture]
[Category("Attack")]
public class KeyAttackTests
{
    private const long Next = AttackHarness.InstalledSequence + 1;

    /// <summary>A2: an older, validly signed manifest is not installed over a newer one.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A2AnOlderManifestIsRefusedFromTheCdnAndTheWebAsync()
    {
        await using var engine = await Transfer.EngineHarness.StartAsync().ConfigureAwait(false);
        var current = Versioned(engine, 30).BuildEnvelope();
        var old = Versioned(engine, 29).BuildEnvelope();
        engine.Cdn.Add("manifests/keys.json", new KeysBuilder().BuildEnvelope());
        engine.Cdn.Add("manifests/stable.json", current);
        await engine.Provider().GetLatestAsync(CancellationToken.None).ConfigureAwait(false);

        engine.Cdn.Add("manifests/stable.json", old);
        engine.Cdn.Add("web/stable.json", old);
        var exception = Assert.ThrowsAsync<ManifestUnavailableException>(
            async () => await engine.Provider().GetLatestAsync(CancellationToken.None).ConfigureAwait(false));

        var reasons = exception!.Attempts
            .Select(attempt => (attempt.Error as ManifestRejectedException)?.Reason)
            .Where(reason => reason is not null);
        Assert.That(reasons, Is.EqualTo(new ManifestRejectionReason?[] { ManifestRejectionReason.SequenceRollback, ManifestRejectionReason.SequenceRollback }));
        var state = await engine.StateStore.LoadAsync(CancellationToken.None).ConfigureAwait(false);
        Assert.That(state.LastSequence, Is.EqualTo(30), "the old manifest did not lower the remembered sequence");
    }

    /// <summary>A2: the launcher of an updated player does not go back and does not play.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A2TheLauncherDoesNotGoBackToAnOlderVersionAsync()
    {
        await using var harness = await AttackHarness.InstallAsync().ConfigureAwait(false);
        var before = harness.Install.SnapshotGame();
        harness.Publish(harness.NewVersion("0.9.0", AttackHarness.InstalledSequence - 1));

        var workflow = await harness.OpenAndStartAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(workflow.Current.Phase, Is.EqualTo(LauncherPhase.Error));
            Assert.That(workflow.Current.Action, Is.EqualTo(PrimaryAction.Retry));
            Assert.That(harness.Install.SnapshotGame(), Is.EquivalentTo(before));
        });
        AttackHarness.AssertTheGameNeverStarted(harness);
    }

    /// <summary>A16: the publishing key alone, without the executables key, cannot change a program.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A16AClientOnlyManifestWithAnotherMainExeIsRefusedAsync()
    {
        await using var harness = await AttackHarness.InstallAsync().ConfigureAwait(false);
        var before = harness.Install.SnapshotGame();
        var evil = harness.NewVersion("6.6.6", Next)
            .AddFile("Main.exe", "MZ stolen key payload"u8.ToArray(), FileKind.Executable);
        AttackHarness.PublishSigned(harness, evil, TestKeys.PubStable);

        var workflow = await harness.OpenAndStartAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(workflow.Current.Phase, Is.EqualTo(LauncherPhase.Error));
            Assert.That(workflow.Current.Message!.Code, Is.EqualTo(LauncherErrorCode.ManifestRejected));
            Assert.That(harness.Install.SnapshotGame(), Is.EquivalentTo(before));
        });
        Assert.That(
            AttackHarness.RejectionOf(() => AttackHarness.Read(evil.BuildEnvelope(TestKeys.PubStable))),
            Is.EqualTo(ManifestRejectionReason.KeyMissingRole));
    }

    /// <summary>A16: two client keys do not make one executables key.</summary>
    [Test]
    public void A16TwoClientKeysDoNotReplaceTheExecutablesKey()
    {
        var envelope = new ManifestBuilder().BuildEnvelope(TestKeys.PubStable, TestKeys.PubStableNext);

        Assert.That(
            AttackHarness.RejectionOf(() => AttackHarness.Read(envelope)),
            Is.EqualTo(ManifestRejectionReason.KeyMissingRole));
    }

    /// <summary>A16: the executables key alone is not enough either.</summary>
    [Test]
    public void A16TheExecutablesKeyAloneIsNotEnough()
        => Assert.That(
            AttackHarness.RejectionOf(() => AttackHarness.Read(new ManifestBuilder().BuildEnvelope(TestKeys.Exec))),
            Is.EqualTo(ManifestRejectionReason.KeyMissingRole));

    /// <summary>A16: a keys document which gives one key both roles is refused as a whole.</summary>
    [Test]
    public void A16OneKeyWithBothRolesIsRefused()
    {
        var keys = new KeysBuilder().ClearKeys()
            .AddKey(TestKeys.PubStable, ["stable"], ["client", "integrity", "executables"], TestClock.Now.AddDays(30));

        var exception = Assert.Throws<KeysRejectedException>(() => keys.BuildVerified());

        Assert.That(exception!.Reason, Is.EqualTo(KeysRejectionReason.InvalidKey));
    }

    /// <summary>A17: a launcher update needs the launcher role, which a stolen publishing key does not have.</summary>
    /// <param name="second">The second signer, which has no launcher role, or none at all.</param>
    [TestCase(null)]
    [TestCase("test-pub-norole")]
    [TestCase("test-pub-stable-next")]
    public void A17ANewLauncherPackageWithoutTheLauncherRoleIsRefused(string? second)
    {
        var builder = new ManifestBuilder { Sequence = Next }
            .WithLauncher(version: "9.0.0", packageSha256: new string('e', 64));
        TestKey[] signers = second is null
            ? [TestKeys.PubStable]
            : [TestKeys.PubStable, TestKeys.All.Single(key => key.KeyId == second)];

        Assert.That(
            AttackHarness.RejectionOf(() => AttackHarness.Read(builder.BuildEnvelope(signers))),
            Is.EqualTo(ManifestRejectionReason.KeyMissingRole));
    }

    /// <summary>A17: the same block signed by both keys is accepted, so the refusal above is about the roles.</summary>
    [Test]
    public void A17ControlTheLauncherBlockWithBothKeysIsAccepted()
    {
        var builder = new ManifestBuilder().WithLauncher(version: "9.0.0");

        Assert.That(AttackHarness.Read(builder.BuildEnvelope()).Manifest.Launcher!.Version, Is.EqualTo("9.0.0"));
    }

    /// <summary>A18: after a revocation, the older keys document which trusted the stolen key is not taken back.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A18AnOldKeysDocumentDoesNotUndoARevocationAsync()
    {
        await using var engine = await Transfer.EngineHarness.StartAsync().ConfigureAwait(false);
        var stolen = new KeysBuilder();
        var revoking = new KeysBuilder { Version = KeysBuilder.DefaultVersion + 1 }.ClearKeys()
            .AddKey(TestKeys.PubStableNext, ["stable"], ["client", "integrity"], TestClock.Now.AddDays(180))
            .AddKey(TestKeys.Exec, ["stable", "test"], ["executables", "launcher"], TestClock.Now.AddDays(180));
        revoking.Revoked.Add(TestKeys.PubStable.KeyId);
        engine.Cdn.Add("manifests/keys.json", revoking.BuildEnvelope());
        engine.Cdn.Add("manifests/stable.json", Versioned(engine, 30).BuildEnvelope(TestKeys.PubStableNext, TestKeys.Exec));
        await engine.Provider().GetLatestAsync(CancellationToken.None).ConfigureAwait(false);

        // The attacker serves the keys of before everywhere, and signs a higher sequence with the stolen key.
        engine.Cdn.Add("manifests/keys.json", stolen.BuildEnvelope());
        engine.Cdn.Add("web/keys.json", stolen.BuildEnvelope());
        var evil = Versioned(engine, 1000).BuildEnvelope();
        engine.Cdn.Add("manifests/stable.json", evil);
        engine.Cdn.Add("web/stable.json", evil);
        var exception = Assert.ThrowsAsync<ManifestUnavailableException>(
            async () => await engine.Provider().GetLatestAsync(CancellationToken.None).ConfigureAwait(false));

        Assert.That(
            exception!.Attempts.Select(attempt => (attempt.Error as ManifestRejectedException)?.Reason),
            Does.Contain(ManifestRejectionReason.KeyRevoked));
        var state = await engine.StateStore.LoadAsync(CancellationToken.None).ConfigureAwait(false);
        Assert.That(state.LastKeysVersion, Is.EqualTo(KeysBuilder.DefaultVersion + 1));
        var cached = await File.ReadAllBytesAsync(engine.Layout.KeysCachePath).ConfigureAwait(false);
        Assert.That(cached, Is.EqualTo(revoking.BuildEnvelope()), "the current document is still the one in use");
    }

    /// <summary>A19: a revoked key signs nothing, however high the sequence is.</summary>
    [Test]
    public void A19ARevokedKeyWithAHigherSequenceIsRefused()
    {
        var keys = new KeysBuilder().ClearKeys()
            .AddKey(TestKeys.PubStableNext, ["stable"], ["client", "integrity"], TestClock.Now.AddDays(180))
            .AddKey(TestKeys.Exec, ["stable"], ["executables", "launcher"], TestClock.Now.AddDays(180));
        keys.Revoked.Add(TestKeys.PubStable.KeyId);
        var envelope = new ManifestBuilder { Sequence = 9_000_000 }.BuildEnvelope(TestKeys.PubStable, TestKeys.Exec);

        Assert.That(
            AttackHarness.RejectionOf(() => AttackHarness.Read(envelope, keys)),
            Is.EqualTo(ManifestRejectionReason.KeyRevoked));
    }

    /// <summary>A19: raising the minimum sequence cuts off everything which was signed before an incident.</summary>
    [Test]
    public void A19TheMinimumSequenceOfTheKeysCutsOffEarlierManifests()
    {
        var keys = new KeysBuilder();
        keys.MinimumManifestSequence["stable"] = 100;

        Assert.That(
            AttackHarness.RejectionOf(() => AttackHarness.Read(new ManifestBuilder { Sequence = 99 }.BuildEnvelope(), keys)),
            Is.EqualTo(ManifestRejectionReason.SequenceRollback));
    }

    /// <summary>A20: the test key cannot sign what the players get.</summary>
    [Test]
    public void A20TheTestKeyDoesNotSignTheStableChannel()
    {
        var envelope = new ManifestBuilder { Sequence = Next }.BuildEnvelope(TestKeys.PubTest, TestKeys.Exec);

        Assert.That(
            AttackHarness.RejectionOf(() => AttackHarness.Read(envelope)),
            Is.EqualTo(ManifestRejectionReason.KeyNotAllowedForChannel));
    }

    /// <summary>A20: a real test manifest served on the stable address is refused too.</summary>
    [Test]
    public void A20ATestManifestOnTheStableAddressIsRefused()
    {
        var envelope = new ManifestBuilder { Channel = "test", Sequence = Next }.BuildEnvelope(TestKeys.PubTest, TestKeys.Exec);

        Assert.That(
            AttackHarness.RejectionOf(() => AttackHarness.Read(envelope)),
            Is.EqualTo(ManifestRejectionReason.WrongChannel));
    }

    /// <summary>An expired publishing key signs nothing.</summary>
    [Test]
    public void A19AnExpiredKeyIsRefused()
        => Assert.That(
            AttackHarness.RejectionOf(() => AttackHarness.Read(new ManifestBuilder().BuildEnvelope(TestKeys.PubExpired, TestKeys.Exec))),
            Is.EqualTo(ManifestRejectionReason.KeyExpired));

    /// <summary>Without its state file the launcher still refuses what the keys document cut off.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A2LosingTheStateFileKeepsTheMinimumOfTheKeysAsync()
    {
        await using var harness = await AttackHarness.InstallAsync().ConfigureAwait(false);
        File.Delete(new InstallLayout(harness.Install.Layout.Root).StatePath);
        harness.Publish(harness.NewVersion("0.1.0", KeysBuilder.DefaultStableMinimumSequence - 1));

        var workflow = await harness.OpenAndStartAsync().ConfigureAwait(false);

        Assert.That(workflow.Current.Phase, Is.EqualTo(LauncherPhase.Error));
        await FakeGame.RemoveAsync(harness.Install.Layout.GameDirectory).ConfigureAwait(false);
    }

    // A manifest which the launcher of the engine harness accepts: its packs are on an allowed address.
    private static ManifestBuilder Versioned(Transfer.EngineHarness engine, long sequence)
    {
        var builder = engine.NewManifest().AddFile("Main.exe", "MZ"u8.ToArray(), FileKind.Executable);
        builder.Sequence = sequence;
        return builder;
    }
}

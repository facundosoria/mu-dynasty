// <copyright file="SigningKeyTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Tests.Signing;

using System.Text.Json.Nodes;
using MuDynasty.Launcher.Publisher.Signing;
using MuDynasty.Launcher.Publisher.Tests.Support;
using MuDynasty.Launcher.TestKit;

/// <summary>Key files, passwords and the keys which may sign.</summary>
[TestFixture]
public class SigningKeyTests : PublisherTestBase
{
    /// <summary>keygen writes an encrypted key and its public key.</summary>
    [Test]
    public void KeygenWritesAnEncryptedKey()
    {
        var path = Path.Combine(this.Fixture.Root, "keys", "new.p8");

        var code = this.Fixture.Run("keygen", "--out", path, "--key-id", "pub-stable-2026");

        Assert.That(code, Is.Zero, this.Fixture.Console.Text);
        Assert.That(File.ReadAllText(path), Does.StartWith("-----BEGIN ENCRYPTED PRIVATE KEY-----"));
        var key = PrivateKeyFile.Load(path, "pub-stable-2026", PublisherFixture.Password.ToCharArray());
        var publicKey = Convert.ToBase64String(key.PublicKey.Span);
        Assert.That(File.ReadAllText(Path.ChangeExtension(path, ".pub")).Trim(), Is.EqualTo(publicKey));
        Assert.That(this.Fixture.Console.Text, Does.Contain(publicKey));
        Assert.That(this.Fixture.Console.Prompts, Has.Count.EqualTo(2));
    }

    /// <summary>The password of a new key may come from the environment.</summary>
    [Test]
    public void KeygenAcceptsTheEnvironmentVariable()
    {
        this.Fixture.Variables = name => name == "MUD_KEY_PASSWORD" ? "password from the variable" : null;
        var path = Path.Combine(this.Fixture.Root, "new.p8");

        Assert.That(this.Fixture.Run("keygen", "--out", path, "--key-id", "exec-2026"), Is.Zero);

        Assert.That(this.Fixture.Console.Prompts, Is.Empty);
        Assert.That(() => PrivateKeyFile.Load(path, "exec-2026", "password from the variable".ToCharArray()), Throws.Nothing);
    }

    /// <summary>An existing key is never replaced.</summary>
    [Test]
    public void KeygenDoesNotOverwrite()
    {
        var path = this.Fixture.KeyPath(TestKeys.Exec);
        var before = File.ReadAllBytes(path);

        Assert.That(this.Fixture.Run("keygen", "--out", path, "--key-id", "exec-2026"), Is.EqualTo(1));
        Assert.That(File.ReadAllBytes(path), Is.EqualTo(before));
    }

    /// <summary>Short or differing passwords and bad ids are refused.</summary>
    /// <param name="keyId">The id.</param>
    /// <param name="first">The first password.</param>
    /// <param name="second">The repeated password.</param>
    [TestCase("exec-2026", "short", "short")]
    [TestCase("exec-2026", "long enough password", "another long password")]
    [TestCase("Exec 2026", "long enough password", "long enough password")]
    public void KeygenRefusesWeakInput(string keyId, string first, string second)
    {
        this.Fixture.Console.Secret = prompt => prompt.StartsWith("Repeat", StringComparison.Ordinal) ? second : first;
        var path = Path.Combine(this.Fixture.Root, "new.p8");

        Assert.That(this.Fixture.Run("keygen", "--out", path, "--key-id", keyId), Is.EqualTo(1));
        Assert.That(File.Exists(path), Is.False);
    }

    /// <summary>A wrong password ends with the signature code and writes nothing.</summary>
    [Test]
    public void WrongPasswordIsRefused()
    {
        this.Fixture.PublishKeys();
        this.Fixture.Console.Secret = _ => "this is not the password";

        Assert.That(this.Fixture.Run([.. this.Fixture.PublishArguments()]), Is.EqualTo(4));
        Assert.That(File.Exists(Path.Combine(this.Fixture.Store, "manifests", "stable.json")), Is.False);
    }

    /// <summary>The password of every key is asked, and never printed or written anywhere.</summary>
    [Test]
    public void PasswordNeverAppearsInOutputOrFiles()
    {
        this.Fixture.PublishKeys();
        this.Fixture.Publish("1.0.0", "stable", "--full-package", Path.Combine(this.Fixture.Root, "full.zip"));
        this.Fixture.Run("keygen", "--out", Path.Combine(this.Fixture.Root, "new.p8"), "--key-id", "new-key");
        this.Fixture.Console.Secret = _ => "this is not the password";
        this.Fixture.Run([.. this.Fixture.PublishArguments("1.0.1")]);

        Assert.That(this.Fixture.Console.Prompts, Has.Some.Contains("'test-pub-stable'").And.Some.Contains("'test-exec'"));
        Assert.That(this.Fixture.Console.Text, Does.Not.Contain(PublisherFixture.Password).And.Not.Contain("this is not the password"));
        foreach (var file in Directory.GetFiles(this.Fixture.Root, "*", SearchOption.AllDirectories))
        {
            Assert.That(Encoding.Latin1.GetString(File.ReadAllBytes(file)), Does.Not.Contain(PublisherFixture.Password), file);
        }
    }

    /// <summary>Keys which launchers would not accept never sign.</summary>
    /// <param name="key">The channel key.</param>
    /// <param name="exec">The executables key.</param>
    /// <param name="reason">A part of the message.</param>
    [TestCase("test-pub-revoked", "test-exec", "revoked")]
    [TestCase("test-unknown", "test-exec", "not in the published keys document")]
    [TestCase("test-pub-test", "test-exec", "may not sign the stable channel")]
    [TestCase("test-pub-expired", "test-exec", "expired")]
    [TestCase("test-pub-norole", "test-exec", "does not have the role Client")]
    [TestCase("test-pub-stable", "test-pub-stable-next", "does not have the role Executables")]
    [TestCase("test-exec", "test-pub-stable", "does not have the role")]
    public void UnfitKeysDoNotSign(string key, string exec, string reason)
    {
        this.Fixture.PublishKeys();
        var arguments = this.Fixture.PublishArguments(
            key: TestKeys.All.Single(candidate => candidate.KeyId == key),
            exec: TestKeys.All.Single(candidate => candidate.KeyId == exec));

        Assert.That(this.Fixture.Run([.. arguments]), Is.EqualTo(4), this.Fixture.Console.Text);
        Assert.That(this.Fixture.Console.Text, Does.Contain(reason));
        Assert.That(File.Exists(Path.Combine(this.Fixture.Store, "manifests", "stable.json")), Is.False);
    }

    /// <summary>A launcher block needs the launcher role.</summary>
    [Test]
    public void LauncherBlockNeedsItsRole()
    {
        this.Fixture.PublishKeys();
        var arguments = this.Fixture.PublishArguments(exec: TestKeys.PubNoRole);

        var code = this.Fixture.Run(
        [
            .. arguments, "--launcher-version", "0.2.0", "--launcher-feed", "https://github.invalid/launcher/",
            "--launcher-package-sha256", new string('b', 64),
        ]);

        Assert.That(code, Is.EqualTo(4));
        Assert.That(this.Fixture.Console.Text, Does.Contain("Launcher"));
    }

    /// <summary>A key file which holds another key than the published one is refused.</summary>
    [Test]
    public void KeyFileMustMatchThePublishedKey()
    {
        this.Fixture.PublishKeys();
        File.Copy(this.Fixture.KeyPath(TestKeys.Unknown), this.Fixture.KeyPath(TestKeys.PubStable), overwrite: true);

        Assert.That(this.Fixture.Run([.. this.Fixture.PublishArguments()]), Is.EqualTo(4));
        Assert.That(this.Fixture.Console.Text, Does.Contain("does not match"));
    }

    /// <summary>Without a published keys document nothing is signed.</summary>
    [Test]
    public void PublishNeedsTheKeysDocument()
        => Assert.That(this.Fixture.Run([.. this.Fixture.PublishArguments()]), Is.EqualTo(4));

    /// <summary>A key which expires within thirty days is announced.</summary>
    [Test]
    public void ExpirationIsAnnounced()
    {
        this.Fixture.PublishKeys(
            mutate: input => input["keys"]!.AsArray().Single(key => key!["keyId"]!.GetValue<string>() == "test-exec")!["notAfter"] =
                (JsonNode)TestClock.Format(TestClock.Now.AddDays(20)));

        this.Fixture.Publish();

        Assert.That(this.Fixture.Console.Text, Does.Contain("The key 'test-exec' expires on"));
    }
}

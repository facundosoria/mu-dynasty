// <copyright file="ProductionScriptTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Tests.Scripts;

using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using MuDynasty.Launcher.Publisher.Tests.Support;
using MuDynasty.Launcher.TestKit;

/// <summary>
/// The scripts of <c>Launcher/packaging</c> which create the production keys and fill in the production values, run
/// with throw-away keys against a copy of the files which they change.
/// </summary>
[TestFixture]
[Category("Slow")]
public sealed partial class ProductionScriptTests
{
    private const string Password = "rehearsal password, thrown away";

    private static readonly string[] ValueFiles =
    [
        "src/MuDynasty.Launcher.App/Composition/LauncherDefaults.cs",
        "src/MuDynasty.Launcher.Core/Security/ProductionKeys.cs",
        "publish/roots.json",
        "publish/keys-input.json",
    ];

    private string _folder = null!;

    private string Launcher => Path.Combine(this._folder, "launcher");

    private string Publishing => Path.Combine(this._folder, "pc");

    private string Exec => Path.Combine(this._folder, "usb-exec");

    private string Root1 => Path.Combine(this._folder, "usb-root-1");

    private string Root2 => Path.Combine(this._folder, "usb-root-2");

    /// <summary>Copies the files which hold the values, as they are before anything was filled in.</summary>
    [SetUp]
    public void SetUp()
    {
        this._folder = Directory.CreateTempSubdirectory("mud-scripts-").FullName;
        foreach (var file in ValueFiles)
        {
            var target = Path.Combine(this.Launcher, file);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllText(target, Unfilled(File.ReadAllText(Path.Combine(RepositoryPaths.LauncherRoot, file))));
        }
    }

    /// <summary>Removes the copy and the keys.</summary>
    [TearDown]
    public void TearDown() => Directory.Delete(this._folder, recursive: true);

    /// <summary>
    /// The five keys go to their folders, only their public halves reach the repository, nothing secret is printed,
    /// and a root signs the keys document which was filled in.
    /// </summary>
    [Test]
    public void TheKeysAreCreatedAndTheirPublicHalvesFilledIn()
    {
        var run = this.CreateKeys("-Rehearsal");

        Assert.That(run.ExitCode, Is.Zero, run.Output);
        var drive = Path.GetPathRoot(this._folder)!.ToUpperInvariant();
        Assert.That(
            run.Output,
            Does.Contain($"every offline drive now: root-1 ({drive}), root-2 ({drive}) and, until you publish, exec-2026 ({drive})"));
        var publicKeys = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (folder, id) in this.Keys())
        {
            Assert.That(
                File.ReadLines(Path.Combine(folder, id + ".p8")).First(),
                Is.EqualTo("-----BEGIN ENCRYPTED PRIVATE KEY-----"));
            publicKeys[id] = File.ReadAllText(Path.Combine(folder, id + ".pub")).Trim();
        }

        var productionKeys = this.Read(ValueFiles[1]);
        var roots = this.Read(ValueFiles[2]);
        var input = this.Read(ValueFiles[3]);
        Assert.Multiple(() =>
        {
            Assert.That(run.Output, Does.Not.Contain(Password).And.Not.Contain("PRIVATE KEY"));
            Assert.That(publicKeys.Values.Distinct().Count(), Is.EqualTo(5));
            Assert.That(productionKeys, Does.Contain($"Root1 = \"{publicKeys["root-1"]}\"").And.Contain($"Root2 = \"{publicKeys["root-2"]}\""));
            Assert.That(roots, Does.Contain(publicKeys["root-1"]).And.Contain(publicKeys["root-2"]).And.Not.Contain("__MU_SETUP_"));
            Assert.That(input, Does.Contain(publicKeys["pub-stable-2026"]).And.Contain(publicKeys["pub-test-2026"]));
            Assert.That(input, Does.Contain(publicKeys["exec-2026"]).And.Not.Contain("__MU_SETUP_"));
            Assert.That(
                Directory.GetFiles(this.Launcher, "*", SearchOption.AllDirectories),
                Has.Length.EqualTo(ValueFiles.Length),
                "no key file in the repository");
            Assert.That(ValueFiles.Select(this.Read), Has.None.Contains("PRIVATE KEY"));
        });

        using var fixture = new PublisherFixture();
        fixture.Console.Secret = _ => Password;
        var code = fixture.Run(
            "keys",
            "--input",
            Path.Combine(this.Launcher, ValueFiles[3]),
            "--roots",
            Path.Combine(this.Launcher, ValueFiles[2]),
            "--root-key",
            Path.Combine(this.Root1, "root-1.p8"),
            "--root-key-id",
            "root-1",
            "--store",
            fixture.Store,
            "--releases",
            fixture.Releases);
        Assert.That(code, Is.Zero, fixture.Console.Text);
    }

    /// <summary>Without "-Rehearsal" the keys may not share a drive, and nothing is created.</summary>
    [Test]
    public void ProductionKeysNeedDrivesOfTheirOwn()
    {
        var run = this.CreateKeys();

        Assert.Multiple(() =>
        {
            Assert.That(run.ExitCode, Is.Not.Zero);
            Assert.That(run.Output, Does.Contain("MUD_KEY_PASSWORD"));
            Assert.That(this.KeyFiles(), Is.Empty);
        });

        var typed = this.CreateKeys(passwordVariable: null);

        Assert.Multiple(() =>
        {
            Assert.That(typed.ExitCode, Is.Not.Zero);
            Assert.That(typed.Output, Does.Contain("drive of its own"));
            Assert.That(this.KeyFiles(), Is.Empty);
        });
    }

    /// <summary>A key folder inside a repository is refused.</summary>
    [Test]
    public void NoKeyIsCreatedInsideARepository()
    {
        Directory.CreateDirectory(Path.Combine(this.Exec, ".git"));

        var run = this.CreateKeys("-Rehearsal");

        Assert.Multiple(() =>
        {
            Assert.That(run.ExitCode, Is.Not.Zero);
            Assert.That(run.Output, Does.Contain("git repository"));
            Assert.That(this.KeyFiles(), Is.Empty);
        });
    }

    /// <summary>Existing keys are never replaced; "-Resume" keeps them and creates the missing ones.</summary>
    [Test]
    public void ExistingKeysAreKept()
    {
        Assert.That(this.CreateKeys("-Rehearsal").ExitCode, Is.Zero);
        var kept = File.ReadAllText(Path.Combine(this.Publishing, "pub-stable-2026.p8"));

        var again = this.CreateKeys("-Rehearsal");
        File.Delete(Path.Combine(this.Root2, "root-2.p8"));
        var half = this.CreateKeys("-Rehearsal -Resume");
        File.Delete(Path.Combine(this.Root2, "root-2.pub"));
        var resumed = this.CreateKeys("-Rehearsal -Resume -SkipValues");

        Assert.Multiple(() =>
        {
            Assert.That(again.ExitCode, Is.Not.Zero);
            Assert.That(again.Output, Does.Contain("exists already"));
            Assert.That(half.ExitCode, Is.Not.Zero);
            Assert.That(half.Output, Does.Contain("Only one of its two files"));
            Assert.That(resumed.ExitCode, Is.Zero, resumed.Output);
            Assert.That(File.ReadAllText(Path.Combine(this.Publishing, "pub-stable-2026.p8")), Is.EqualTo(kept));
            Assert.That(File.Exists(Path.Combine(this.Root2, "root-2.p8")), Is.True);
        });
    }

    /// <summary>The Pages project and the repository are filled in at once, and not replaced by accident.</summary>
    [Test]
    public void TheAddressesAreFilledInOnce()
    {
        const string First = "-PagesProject mu-dynasty-ar -ReleasesRepository https://github.com/some-owner/some-releases";

        var first = this.SetValues(First);
        var same = this.SetValues(First + "/");
        var other = this.SetValues("-ReleasesRepository https://github.com/another/some-releases");
        var afterRefusal = this.Read(ValueFiles[0]);
        var replaced = this.SetValues("-ReleasesRepository https://github.com/another/some-releases -Replace");

        Assert.Multiple(() =>
        {
            Assert.That(first.ExitCode, Is.Zero, first.Output);
            Assert.That(same.ExitCode, Is.Zero, same.Output);
            Assert.That(same.Output, Does.Contain("Nothing to change"));
            Assert.That(other.ExitCode, Is.Not.Zero);
            Assert.That(other.Output, Does.Contain("-Replace"));
            Assert.That(afterRefusal, Does.Contain("ReleasesOwner = \"some-owner\";"));
            Assert.That(afterRefusal, Does.Contain("PagesProject = \"mu-dynasty-ar\";"));
            Assert.That(afterRefusal, Does.Contain("ReleasesRepository = \"some-releases\";"));
            Assert.That(afterRefusal, Does.Contain("ReleasesOwnerPlaceholder = \"__MU_SETUP_GITHUB_OWNER__\";"));
            Assert.That(replaced.ExitCode, Is.Zero, replaced.Output);
            Assert.That(this.Read(ValueFiles[0]), Does.Contain("ReleasesOwner = \"another\";"));
        });
    }

    /// <summary>Anything but a public key, a key used twice or a wrong address writes nothing.</summary>
    [Test]
    public void WrongValuesWriteNothing()
    {
        var key = Convert.ToBase64String(TestKeys.Root1.PublicKey.Span);
        var first = this.WriteFile("root-1.pub", key);
        var second = this.WriteFile("root-2.pub", key);
        var privateKey = this.WriteFile("exec-2026.p8", "-----BEGIN ENCRYPTED PRIVATE KEY-----");
        var disguised = this.WriteFile("exec-2026.pub", "-----BEGIN ENCRYPTED PRIVATE KEY-----");
        var before = ValueFiles.Select(this.Read).ToList();

        var runs = new[]
        {
            this.SetValues($"-PublicKeys '{first}','{second}'"),
            this.SetValues($"-PublicKeys '{privateKey}'"),
            this.SetValues($"-PublicKeys '{first}','{disguised}'"),
            this.SetValues("-PagesProject mu-dynasty -ReleasesRepository https://gitlab.com/owner/repository"),
            this.SetValues("-PagesProject 'Not A Name'"),
        };

        Assert.Multiple(() =>
        {
            Assert.That(runs.Select(run => run.ExitCode), Has.None.Zero);
            Assert.That(ValueFiles.Select(this.Read), Is.EqualTo(before));
        });
    }

    /// <summary>A repository or an account which GitHub does not accept writes nothing.</summary>
    /// <param name="address">The address of the repository.</param>
    [TestCase("https://github.com/owner/.")]
    [TestCase("https://github.com/owner/..")]
    [TestCase("https://github.com/owner/../")]
    [TestCase("https://github.com/owner/...git")]
    [TestCase("https://github.com/owner/name.git.git")]
    [TestCase("https://github.com/owner/name.wiki")]
    [TestCase("https://github.com/owner/na%20me")]
    [TestCase("https://github.com/../name")]
    [TestCase("https://github.com/-owner/name")]
    [TestCase("https://github.com/owner--name/name")]
    [TestCase("https://github.com/a234567890123456789012345678901234567890/name")]
    public void AWrongRepositoryWritesNothing(string address)
    {
        var before = ValueFiles.Select(this.Read).ToList();

        var run = this.SetValues($"-ReleasesRepository '{address}'");

        Assert.Multiple(() =>
        {
            Assert.That(run.ExitCode, Is.Not.Zero, run.Output);
            Assert.That(run.Output, Does.Contain("GitHub").Or.Contain("is not an address"));
            Assert.That(ValueFiles.Select(this.Read), Is.EqualTo(before));
        });
    }

    /// <summary>A Release package is refused when the repository which was written by hand is not one.</summary>
    [Test]
    public void AReleasePackageIsRefusedForAWrongRepository()
    {
        var defaults = Path.Combine(this.Launcher, ValueFiles[0]);
        File.WriteAllText(defaults, RepositoryLine().Replace(File.ReadAllText(defaults), "${start}..${end}"));

        var run = this.PackRelease();

        Assert.Multiple(() =>
        {
            Assert.That(run.ExitCode, Is.Not.Zero);
            Assert.That(run.Output, Does.Contain("LauncherDefaults.ReleasesRepository"));
        });
    }

    /// <summary>
    /// A rehearsal which would write its public keys into a repository creates nothing. The script runs from a copy
    /// in a repository of its own, so that a failure never touches this one.
    /// </summary>
    [Test]
    public void ARehearsalNeverWritesIntoARepository()
    {
        var repository = Path.Combine(this._folder, "repository");
        var copy = Path.Combine(repository, "Launcher");
        Directory.CreateDirectory(Path.Combine(repository, ".git"));
        Directory.CreateDirectory(Path.Combine(copy, "packaging"));
        foreach (var name in new[] { "New-ProductionKeys.ps1", "Set-ProductionValues.ps1" })
        {
            File.Copy(Script(name), Path.Combine(copy, "packaging", name));
        }

        var elsewhere = Path.Combine(this._folder, "other");
        Directory.CreateDirectory(Path.Combine(elsewhere, ".git"));
        var script = Path.Combine(copy, "packaging", "New-ProductionKeys.ps1");

        var own = this.CreateKeys("-Rehearsal", script, launcherRoot: null);
        var other = this.CreateKeys("-Rehearsal", script: null, elsewhere);

        Assert.Multiple(() =>
        {
            Assert.That(own.ExitCode, Is.Not.Zero, own.Output);
            Assert.That(own.Output, Does.Contain("-SkipValues"));
            Assert.That(other.ExitCode, Is.Not.Zero, other.Output);
            Assert.That(other.Output, Does.Contain("-SkipValues"));
            Assert.That(this.KeyFiles(), Is.Empty);
        });

        var skipped = this.CreateKeys("-Rehearsal -SkipValues", script, launcherRoot: null);

        Assert.That(skipped.ExitCode, Is.Zero, skipped.Output);
    }

    /// <summary>A Release package is refused, before anything is built, while a value is missing.</summary>
    [Test]
    public void AReleasePackageIsRefusedWhileAValueIsMissing()
    {
        var run = this.PackRelease();

        Assert.Multiple(() =>
        {
            Assert.That(run.ExitCode, Is.Not.Zero);
            Assert.That(run.Output, Does.Contain("ReleasesOwner").And.Contain("ProductionKeys.Root1"));
        });
    }

    /// <summary>The publisher signs and publishes nothing while a placeholder is left.</summary>
    [Test]
    public void ThePublisherRefusesPlaceholders()
    {
        using var fixture = new PublisherFixture();
        fixture.WriteKeysInput();
        var roots = Path.Combine(this.Launcher, ValueFiles[2]);
        var input = Path.Combine(this.Launcher, ValueFiles[3]);
        string[] keys =
        [
            "--root-key", fixture.KeyPath(TestKeys.Root1), "--root-key-id", TestKeys.Root1.KeyId,
            "--store", fixture.Store, "--releases", fixture.Releases,
        ];

        var openRoots = fixture.Run(["keys", "--input", fixture.KeysInputPath, "--roots", roots, .. keys]);
        var openInput = fixture.Run(["keys", "--input", input, .. keys]);
        var openFeed = fixture.Run(
        [
            .. fixture.PublishArguments(), "--launcher-version", "1.0.0",
            "--launcher-feed", "https://github.com/__MU_SETUP_GITHUB_OWNER__/releases/",
            "--launcher-package-sha256", new string('a', 64),
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(new[] { openRoots, openInput, openFeed }, Is.All.EqualTo((int)ExitCode.Usage), fixture.Console.Text);
            Assert.That(Regex.Count(fixture.Console.Text, "MU_SETUP placeholder"), Is.EqualTo(3), fixture.Console.Text);
            Assert.That(Directory.Exists(fixture.Store), Is.False);
            Assert.That(fixture.Console.Prompts, Is.Empty, "no password is asked");
        });
    }

    // The repository may be filled in by now: the copies start again from the placeholders.
    private static string Unfilled(string text)
    {
        text = ReleasesOwnerLine().Replace(text, "${start}__MU_SETUP_GITHUB_OWNER__${end}");
        text = PagesProjectLine().Replace(text, "${start}mu-dynasty${end}");
        text = RepositoryLine().Replace(text, "${start}mu-dynasty-launcher-releases${end}");
        text = RootConstant().Replace(text, "${start}__MU_SETUP_ROOT_${number}_PUB__${end}");
        text = RootEntry().Replace(text, "${start}__MU_SETUP_ROOT_${number}_PUB__${end}");
        return PublishingEntry().Replace(
            text,
            match => match.Groups["start"].Value + match.Groups["kind"].Value + "-2026" + match.Groups["middle"].Value
                + "__MU_SETUP_" + match.Groups["kind"].Value.ToUpperInvariant().Replace('-', '_') + "_PUB__\"");
    }

    private static string Script(string name) => Path.Combine(RepositoryPaths.LauncherRoot, "packaging", name);

    private static (int ExitCode, string Output) Run(string command, string? passwordVariable)
    {
        var start = new ProcessStartInfo("powershell.exe")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
        };

        // A failure of the script is printed as plain text, which a test can read.
        var wrapped = "$ProgressPreference = 'SilentlyContinue'; try { " + command
            + " } catch { [Console]::Out.WriteLine($_.Exception.Message); exit 1 }";
        foreach (var argument in new[] { "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-Command", wrapped })
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["MUD_KEY_PASSWORD"] = passwordVariable;
        using var process = Process.Start(start)!;
        process.StandardInput.Close();

        var text = new StringBuilder();
        void Collect(object sender, DataReceivedEventArgs line)
        {
            lock (text)
            {
                text.AppendLine(line.Data);
            }
        }

        process.OutputDataReceived += Collect;
        process.ErrorDataReceived += Collect;
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        if (!process.WaitForExit(TimeSpan.FromMinutes(3)))
        {
            process.Kill(entireProcessTree: true);
            Assert.Fail("The script did not end: " + command);
        }

        // Waits until both streams were read to their end.
        process.WaitForExit();
        return (process.ExitCode, text.ToString());
    }

    [GeneratedRegex("(?<start>const string ReleasesOwner = \")[^\"]*(?<end>\";)")]
    private static partial Regex ReleasesOwnerLine();

    [GeneratedRegex("(?<start>const string PagesProject = \")[^\"]*(?<end>\";)")]
    private static partial Regex PagesProjectLine();

    [GeneratedRegex("(?<start>const string ReleasesRepository = \")[^\"]*(?<end>\";)")]
    private static partial Regex RepositoryLine();

    [GeneratedRegex("(?<start>const string Root(?<number>[12]) = \")[^\"]*(?<end>\";)")]
    private static partial Regex RootConstant();

    [GeneratedRegex("(?<start>\"root-(?<number>[12])\": \")[^\"]*(?<end>\")")]
    private static partial Regex RootEntry();

    [GeneratedRegex("(?<start>\"keyId\": \")(?<kind>pub-stable|pub-test|exec)-[0-9]{4}(?:-[a-z0-9]+)?(?<middle>\",\\s*\"publicKey\": \")[^\"]*\"")]
    private static partial Regex PublishingEntry();

    private IEnumerable<(string Folder, string Id)> Keys() =>
    [
        (this.Publishing, "pub-stable-2026"),
        (this.Publishing, "pub-test-2026"),
        (this.Exec, "exec-2026"),
        (this.Root1, "root-1"),
        (this.Root2, "root-2"),
    ];

    private IEnumerable<string> KeyFiles()
        => Directory.GetFiles(this._folder, "*.p*", SearchOption.AllDirectories)
            .Where(path => path.EndsWith(".p8", StringComparison.Ordinal) || path.EndsWith(".pub", StringComparison.Ordinal));

    private string Read(string file) => File.ReadAllText(Path.Combine(this.Launcher, file));

    private string WriteFile(string name, string content)
    {
        var path = Path.Combine(this._folder, name);
        File.WriteAllText(path, content + "\r\n");
        return path;
    }

    // Runs a copy of the packing script against the copied values, and checks that nothing was packed.
    private (int ExitCode, string Output) PackRelease()
    {
        var script = Path.Combine(this.Launcher, "packaging", "Pack-Launcher.ps1");
        Directory.CreateDirectory(Path.GetDirectoryName(script)!);
        File.Copy(Script("Pack-Launcher.ps1"), script);

        // Outside of the folder of the copy, which stands for the repository.
        var output = Path.Combine(Path.GetTempPath(), "mud-scripts-out-" + Guid.NewGuid().ToString("N"));

        var run = Run($"& '{script}' -Version 1.0.0 -OutputDirectory '{output}'", passwordVariable: null);

        Assert.That(
            Directory.Exists(output) && Directory.EnumerateFileSystemEntries(output).Any(),
            Is.False,
            "nothing was packed");
        return run;
    }

    private (int ExitCode, string Output) CreateKeys(string switches = "", string? passwordVariable = Password)
        => this.CreateKeys(switches, script: null, this.Launcher, passwordVariable);

    // Without a launcher root the script writes into the folder above its own.
    private (int ExitCode, string Output) CreateKeys(
        string switches, string? script, string? launcherRoot, string? passwordVariable = Password)
    {
        foreach (var (folder, _) in this.Keys())
        {
            Directory.CreateDirectory(folder);
        }

        var publisher = Path.Combine(AppContext.BaseDirectory, "mud-publish.dll");
        var root = launcherRoot is null ? string.Empty : $"-LauncherRoot '{launcherRoot}'";
        return Run(
            $"& '{script ?? Script("New-ProductionKeys.ps1")}' -PublishingFolder '{this.Publishing}' -ExecFolder '{this.Exec}' "
            + $"-Root1Folder '{this.Root1}' -Root2Folder '{this.Root2}' -Year 2026 {root} "
            + $"-PublisherDll '{publisher}' {switches}",
            passwordVariable);
    }

    private (int ExitCode, string Output) SetValues(string arguments)
        => Run($"& '{Script("Set-ProductionValues.ps1")}' -LauncherRoot '{this.Launcher}' {arguments}", passwordVariable: null);
}

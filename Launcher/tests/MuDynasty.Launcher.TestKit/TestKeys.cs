// <copyright file="TestKeys.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.TestKit;

using MuDynasty.Launcher.Core.Security;

/// <summary>The fixed test keys. They never belong in a production key ring.</summary>
public static class TestKeys
{
    /// <summary>Gets the first test root key.</summary>
    public static TestKey Root1 { get; } = new("test-root-1");

    /// <summary>Gets the second test root key.</summary>
    public static TestKey Root2 { get; } = new("test-root-2");

    /// <summary>Gets the publishing key of the stable channel (client, integrity).</summary>
    public static TestKey PubStable { get; } = new("test-pub-stable");

    /// <summary>Gets the rotated publishing key of the stable channel (client, integrity).</summary>
    public static TestKey PubStableNext { get; } = new("test-pub-stable-next");

    /// <summary>Gets the publishing key of the test channel (client, integrity).</summary>
    public static TestKey PubTest { get; } = new("test-pub-test");

    /// <summary>Gets a publishing key which the keys document revokes.</summary>
    public static TestKey PubRevoked { get; } = new("test-pub-revoked");

    /// <summary>Gets a publishing key whose validity ended before the fixed clock (client, integrity).</summary>
    public static TestKey PubExpired { get; } = new("test-pub-expired");

    /// <summary>Gets a stable key without the launcher role (executables only).</summary>
    public static TestKey PubNoRole { get; } = new("test-pub-norole");

    /// <summary>Gets the second signer of both channels (executables, launcher).</summary>
    public static TestKey Exec { get; } = new("test-exec");

    /// <summary>Gets a key which no document knows.</summary>
    public static TestKey Unknown { get; } = new("test-unknown");

    /// <summary>Gets every test key.</summary>
    public static IReadOnlyList<TestKey> All { get; } =
        [Root1, Root2, PubStable, PubStableNext, PubTest, PubRevoked, PubExpired, PubNoRole, Exec, Unknown];

    /// <summary>Gets the root ring which trusts <see cref="Root1"/> and <see cref="Root2"/>.</summary>
    public static TrustedKeyRing RootRing { get; } = new([Root1.ToTrustedKey(), Root2.ToTrustedKey()]);
}

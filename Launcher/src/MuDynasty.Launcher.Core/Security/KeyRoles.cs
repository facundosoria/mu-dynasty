// <copyright file="KeyRoles.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

/// <summary>What a publishing key may sign. No key may hold both <see cref="Client"/> and <see cref="Executables"/>.</summary>
[Flags]
public enum KeyRoles
{
    /// <summary>Nothing.</summary>
    None = 0,

    /// <summary>The files, server and client blocks.</summary>
    Client = 1,

    /// <summary>The launcher block (self-update).</summary>
    Launcher = 2,

    /// <summary>The integrity block.</summary>
    Integrity = 4,

    /// <summary>The second signature which every manifest needs, with a key kept away from the publishing computer.</summary>
    Executables = 8,
}

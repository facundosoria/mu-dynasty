// <copyright file="SafeFindStreamHandle.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Integrity;

using Microsoft.Win32.SafeHandles;

/// <summary>The search handle of an enumeration of streams.</summary>
internal sealed class SafeFindStreamHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>Initializes a new instance of the <see cref="SafeFindStreamHandle"/> class.</summary>
    public SafeFindStreamHandle()
        : base(true)
    {
    }

    /// <inheritdoc />
    protected override bool ReleaseHandle() => NativeMethods.FindClose(this.handle);
}

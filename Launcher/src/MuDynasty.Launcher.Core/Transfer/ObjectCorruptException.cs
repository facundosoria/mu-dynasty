// <copyright file="ObjectCorruptException.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Transfer;

/// <summary>The downloaded bytes of a stored object do not have its hash.</summary>
internal sealed class ObjectCorruptException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="ObjectCorruptException"/> class.</summary>
    /// <param name="path">A file which needs the object.</param>
    public ObjectCorruptException(string path)
        : base($"The downloaded data of '{path}' is wrong.")
    {
    }
}

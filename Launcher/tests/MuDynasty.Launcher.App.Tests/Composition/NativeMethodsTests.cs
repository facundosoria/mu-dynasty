// <copyright file="NativeMethodsTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.Composition;

using MuDynasty.Launcher.App.Composition;

/// <summary>The search for libraries which the application allows.</summary>
[TestFixture]
public class NativeMethodsTests
{
    /// <summary>
    /// Only System32 is searched. With the folder of the application, a library of Windows planted there would be
    /// loaded instead of the one of Windows.
    /// </summary>
    [Test]
    public void OnlySystem32IsSearchedForLibraries()
    {
        const uint LoadLibrarySearchSystem32 = 0x00000800;

        Assert.That(NativeMethods.LibrarySearchFlags, Is.EqualTo(LoadLibrarySearchSystem32));
    }
}

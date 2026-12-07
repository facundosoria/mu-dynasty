// <copyright file="IUpdateNotifier.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Updates;

/// <summary>Tells the player why the launcher was not replaced.</summary>
internal interface IUpdateNotifier
{
    /// <summary>Shows a message and returns after the player read it.</summary>
    /// <param name="message">The text of the player.</param>
    void Notify(string message);
}

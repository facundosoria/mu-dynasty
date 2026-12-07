// <copyright file="Choice.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.ViewModels;

/// <summary>One entry of a list of options.</summary>
/// <typeparam name="T">The type of the value.</typeparam>
/// <param name="Label">The text of the entry.</param>
/// <param name="Value">The value of the entry.</param>
public sealed record Choice<T>(string Label, T Value)
{
    /// <inheritdoc />
    public override string ToString() => this.Label;
}

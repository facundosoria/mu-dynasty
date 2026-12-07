// <copyright file="DisplayText.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.ViewModels;

/// <summary>Makes names which come from the disk or from other programs safe to show.</summary>
public static class DisplayText
{
    private const char Replacement = '\uFFFD';

    /// <summary>
    /// Replaces control characters, invisible format characters (such as the ones which reverse the reading
    /// direction) and line breaks, so that a name cannot pretend to be another one.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The safe text.</returns>
    public static string Clean(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return string.Create(name.Length, name, static (target, source) =>
        {
            for (var i = 0; i < source.Length; i++)
            {
                var hidden = CharUnicodeInfo.GetUnicodeCategory(source[i]) is UnicodeCategory.Control or UnicodeCategory.Format
                    or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;
                target[i] = hidden ? Replacement : source[i];
            }
        });
    }
}

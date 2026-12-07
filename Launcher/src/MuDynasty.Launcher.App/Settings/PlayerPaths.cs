// <copyright file="PlayerPaths.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Settings;

/// <summary>Writes paths without the folders of the player, which contain the name of the account.</summary>
internal static class PlayerPaths
{
    /// <summary>Replaces the folders of the player in a text by the variables which name them.</summary>
    /// <param name="text">A path, or a text with paths.</param>
    /// <returns>The shortened text.</returns>
    public static string Shorten(string text)
    {
        // The longer folders come first, because they lie inside the profile.
        (Environment.SpecialFolder Folder, string Name)[] folders =
        [
            (Environment.SpecialFolder.LocalApplicationData, "%LOCALAPPDATA%"),
            (Environment.SpecialFolder.ApplicationData, "%APPDATA%"),
            (Environment.SpecialFolder.UserProfile, "%USERPROFILE%"),
        ];
        foreach (var (folder, name) in folders)
        {
            var path = Environment.GetFolderPath(folder);
            if (path.Length > 0)
            {
                text = text.Replace(path, name, StringComparison.OrdinalIgnoreCase);
            }
        }

        return text;
    }
}

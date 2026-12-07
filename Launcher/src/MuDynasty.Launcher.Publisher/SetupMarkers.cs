// <copyright file="SetupMarkers.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher;

/// <summary>
/// The placeholders of the values which only exist once the accounts and the keys were created. Nothing is signed or
/// published while one is left.
/// </summary>
internal static class SetupMarkers
{
    private const string Start = "__MU_SETUP_";

    /// <summary>Refuses a value which still holds a placeholder.</summary>
    /// <param name="value">The value, if there is one.</param>
    /// <param name="where">What holds it, for the message.</param>
    public static void Refuse(string? value, string where)
    {
        if (value?.Contains(Start, StringComparison.Ordinal) == true)
        {
            throw PublisherException.Usage(
                $"{where} still holds a MU_SETUP placeholder. Fill it in with Launcher/packaging/Set-ProductionValues.ps1.");
        }
    }
}

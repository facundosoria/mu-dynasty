// <copyright file="SpacedTextAutomationPeer.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Controls;

using System.Windows.Automation.Peers;

/// <summary>Reads a <see cref="SpacedText"/> to screen readers as ordinary text.</summary>
internal sealed class SpacedTextAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="SpacedTextAutomationPeer"/> class.</summary>
    /// <param name="owner">The text.</param>
    public SpacedTextAutomationPeer(SpacedText owner)
        : base(owner)
    {
    }

    /// <inheritdoc />
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;

    /// <inheritdoc />
    protected override string GetClassNameCore() => nameof(SpacedText);

    /// <inheritdoc />
    protected override string GetNameCore() => ((SpacedText)this.Owner).Text ?? string.Empty;
}

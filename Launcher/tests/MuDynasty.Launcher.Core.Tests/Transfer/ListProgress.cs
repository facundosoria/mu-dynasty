// <copyright file="ListProgress.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Transfer;

/// <summary>Keeps the reports, at once and in order.</summary>
/// <typeparam name="T">The report type.</typeparam>
internal sealed class ListProgress<T> : IProgress<T>
{
    private readonly Action<T>? _onReport;

    /// <summary>Initializes a new instance of the <see cref="ListProgress{T}"/> class.</summary>
    /// <param name="onReport">Called for each report.</param>
    public ListProgress(Action<T>? onReport = null)
    {
        this._onReport = onReport;
    }

    /// <summary>Gets the reports.</summary>
    public List<T> Reports { get; } = [];

    /// <inheritdoc />
    public void Report(T value)
    {
        lock (this.Reports)
        {
            this.Reports.Add(value);
        }

        this._onReport?.Invoke(value);
    }
}

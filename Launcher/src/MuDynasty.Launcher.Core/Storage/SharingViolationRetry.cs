// <copyright file="SharingViolationRetry.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Storage;

/// <summary>
/// Repeats work which fails because another process still has a file open, for example a launcher which is ending
/// or an antivirus which reads a new file.
/// </summary>
internal static class SharingViolationRetry
{
    private const int SharingViolation = unchecked((int)0x80070020);
    private const int LockViolation = unchecked((int)0x80070021);

    private static readonly TimeSpan First = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan Longest = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan Budget = TimeSpan.FromSeconds(5);

    /// <summary>Runs the work, and again after growing waits while it meets a file in use.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="work">The work, which has to be safe to repeat.</param>
    /// <param name="delayAsync">Waits between the attempts.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>What the work returned.</returns>
    /// <exception cref="IOException">When a file is still in use after about 5 seconds of waiting.</exception>
    public static async Task<T> RunAsync<T>(
        Func<Task<T>> work,
        Func<TimeSpan, CancellationToken, Task> delayAsync,
        CancellationToken cancellationToken)
    {
        var waited = TimeSpan.Zero;
        var delay = First;
        while (true)
        {
            try
            {
                return await work().ConfigureAwait(false);
            }
            catch (IOException exception) when (waited < Budget && exception.HResult is SharingViolation or LockViolation)
            {
                await delayAsync(delay, cancellationToken).ConfigureAwait(false);
                waited += delay;
                delay = TimeSpan.FromTicks(Math.Min(delay.Ticks * 2, Longest.Ticks));
            }
        }
    }
}

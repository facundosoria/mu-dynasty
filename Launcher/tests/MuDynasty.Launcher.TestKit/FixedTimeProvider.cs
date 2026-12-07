// <copyright file="FixedTimeProvider.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.TestKit;

/// <summary>A clock which only moves when a test moves it.</summary>
public sealed class FixedTimeProvider : TimeProvider
{
    private DateTimeOffset _now;

    /// <summary>Initializes a new instance of the <see cref="FixedTimeProvider"/> class at <see cref="TestClock.Now"/>.</summary>
    public FixedTimeProvider()
        : this(TestClock.Now)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FixedTimeProvider"/> class.</summary>
    /// <param name="now">The start time.</param>
    public FixedTimeProvider(DateTimeOffset now)
    {
        this._now = now;
    }

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => this._now;

    /// <summary>Moves the clock.</summary>
    /// <param name="duration">How far.</param>
    public void Advance(TimeSpan duration) => this._now += duration;
}

// <copyright file="HitRecorder.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Balance;

using System.Threading;
using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Counts the hits a player actually lands, by listening on the very view plug-in the real client listens
/// on. Every hit the server resolves is announced through <see cref="IShowHitPlugIn"/>, so what this
/// records is exactly what a player would see floating over the monster - one entry per hit, with the
/// damage already resolved by the server.
/// </summary>
/// <remarks>
/// This is how the harness measures the skills whose damage does not come from one call to the damage
/// function: area skills hit a variable number of times depending on distance, direction and their own
/// settings, and the only honest way to count that is to run the real action and listen.
/// </remarks>
public sealed class HitRecorder : IShowHitPlugIn, IShowSkillAnimationPlugIn
{
    private readonly HashSet<ushort> _receivers = new();
    private readonly List<(long Damage, DamageAttributes Attributes)> _samples = new();
    private long _hits;
    private long _damage;
    private long _combos;
    private long _poisonHits;
    private long _poisonDamage;

    /// <summary>
    /// Gets or sets a value indicating whether every single hit is kept, and not only the totals.
    /// </summary>
    /// <remarks>
    /// Off by default: a sweep lands millions of hits. It is meant for the moment a number looks wrong and the
    /// average is not enough to say why - an average hides a handful of huge hits among hundreds of normal
    /// ones, and the distribution is what tells them apart.
    /// </remarks>
    public bool CollectSamples { get; set; }

    /// <summary>
    /// Gets every hit recorded since the last reset, when <see cref="CollectSamples"/> is on.
    /// </summary>
    public IReadOnlyList<(long Damage, DamageAttributes Attributes)> Samples
    {
        get
        {
            lock (this._samples)
            {
                return this._samples.ToList();
            }
        }
    }

    /// <summary>
    /// Gets the number of hits recorded since the last reset.
    /// </summary>
    public long Hits => Interlocked.Read(ref this._hits);

    /// <summary>
    /// Gets the total damage recorded since the last reset.
    /// </summary>
    public long Damage => Interlocked.Read(ref this._damage);

    /// <summary>
    /// Gets the number of poison ticks recorded since the last reset, which <see cref="Hits"/> leaves out.
    /// </summary>
    public long PoisonHits => Interlocked.Read(ref this._poisonHits);

    /// <summary>
    /// Gets the total poison damage recorded since the last reset, which <see cref="Damage"/> leaves out.
    /// </summary>
    public long PoisonDamage => Interlocked.Read(ref this._poisonDamage);

    /// <summary>
    /// Gets how many combos completed since the last reset.
    /// </summary>
    /// <remarks>
    /// The server announces a completed combo through <see cref="ShowComboAnimationAsync"/> and only then, so
    /// this is the check which keeps the combo measurement honest: a rotation whose three skills are pressed in
    /// the wrong order, or too slowly, still lands three hits and still produces a number - just not the number
    /// of a combo. If this does not match the number of cycles which were run, the measurement is wrong.
    /// </remarks>
    public long Combos => Interlocked.Read(ref this._combos);

    /// <summary>
    /// Gets how many different targets were hit since the last reset.
    /// </summary>
    /// <remarks>
    /// This is what makes an area skill an area skill: not how many hits it lands, but on how many different
    /// monsters. Three arrows into one target is a single target skill with a pattern.
    /// </remarks>
    public int DistinctReceivers
    {
        get
        {
            lock (this._receivers)
            {
                return this._receivers.Count;
            }
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// Poison ticks are counted apart and left out of <see cref="Hits"/> and <see cref="Damage"/>. They are real
    /// damage in the game, but they are not damage of a use: <c>PoisonMagicEffect</c> drives them from a
    /// wall-clock <see cref="System.Timers.Timer"/> which fires every three seconds for as long as the effect
    /// lasts, while the harness presses the skill as fast as the loop runs and refills the monster in between.
    /// Counted as ordinary hits they land on whichever use happens to be running when the timer fires, and the
    /// number they produce is a property of how fast the test machine is. Decay measured 3,033,848 damage per use
    /// - ten thousand times the rest of the wizard's kit - before this told them apart.
    /// </remarks>
    public ValueTask ShowHitAsync(IAttackable hitReceiver, HitInfo hitInfo)
    {
        var damage = (long)hitInfo.HealthDamage + hitInfo.ShieldDamage;
        if (damage > 0 && hitInfo.Attributes.HasFlag(DamageAttributes.Poison))
        {
            Interlocked.Increment(ref this._poisonHits);
            Interlocked.Add(ref this._poisonDamage, damage);
            return ValueTask.CompletedTask;
        }

        if (damage > 0)
        {
            Interlocked.Increment(ref this._hits);
            Interlocked.Add(ref this._damage, damage);
            lock (this._receivers)
            {
                this._receivers.Add(hitReceiver.Id);
            }

            if (this.CollectSamples)
            {
                lock (this._samples)
                {
                    this._samples.Add((damage, hitInfo.Attributes));
                }
            }
        }

        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public ValueTask ShowComboAnimationAsync(IAttacker attacker, IAttackable? target)
    {
        Interlocked.Increment(ref this._combos);
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public ValueTask ShowSkillAnimationAsync(IAttacker attacker, IAttackable? target, Skill skill, bool effectApplied) => ValueTask.CompletedTask;

    /// <inheritdoc />
    public ValueTask ShowSkillAnimationAsync(IAttacker attacker, IAttackable? target, short skillNumber, bool effectApplied) => ValueTask.CompletedTask;

    /// <inheritdoc />
    public ValueTask ShowNovaStartAsync(IAttacker attacker) => ValueTask.CompletedTask;

    /// <summary>
    /// Clears the counters.
    /// </summary>
    public void Reset()
    {
        Interlocked.Exchange(ref this._hits, 0);
        Interlocked.Exchange(ref this._damage, 0);
        Interlocked.Exchange(ref this._combos, 0);
        Interlocked.Exchange(ref this._poisonHits, 0);
        Interlocked.Exchange(ref this._poisonDamage, 0);
        lock (this._receivers)
        {
            this._receivers.Clear();
        }

        lock (this._samples)
        {
            this._samples.Clear();
        }
    }
}

/// <summary>
/// A view plug-in container which hands out the shared <see cref="HitRecorder"/> for the two view plug-ins it
/// listens on, and a mock for everything else.
/// </summary>
public sealed class RecordingViewPlugInContainer : ICustomPlugInContainer<IViewPlugIn>
{
    private readonly Dictionary<Type, IViewPlugIn> _mocks = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="RecordingViewPlugInContainer"/> class.
    /// </summary>
    /// <param name="recorder">The recorder to hand out.</param>
    public RecordingViewPlugInContainer(HitRecorder recorder)
    {
        this.Recorder = recorder;
    }

    /// <summary>
    /// Gets the recorder.
    /// </summary>
    public HitRecorder Recorder { get; }

    /// <inheritdoc />
    public T GetPlugIn<T>()
        where T : class, IViewPlugIn
    {
        if (typeof(T) == typeof(IShowHitPlugIn) || typeof(T) == typeof(IShowSkillAnimationPlugIn))
        {
            return (T)(IViewPlugIn)this.Recorder;
        }

        if (!this._mocks.TryGetValue(typeof(T), out var mock))
        {
            mock = new Mock<T>().Object;
            this._mocks.Add(typeof(T), mock);
        }

        return (T)mock;
    }
}

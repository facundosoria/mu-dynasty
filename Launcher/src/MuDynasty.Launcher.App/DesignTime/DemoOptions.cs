// <copyright file="DemoOptions.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.DesignTime;

using MuDynasty.Launcher.Core.Workflow;

/// <summary>The command line of the demo mode.</summary>
/// <param name="Demo">Whether fake data replaces the engine ("--demo").</param>
/// <param name="CaptureFolder">Where to write one picture per phase before leaving ("--capture").</param>
/// <param name="Scale">The device pixels per unit of the pictures ("--scale").</param>
/// <param name="Phase">The phase which the demo starts in and stays ("--phase").</param>
/// <param name="Still">Whether the demo starts with the animations off ("--still").</param>
public sealed record DemoOptions(bool Demo, string? CaptureFolder, double Scale, LauncherPhase? Phase, bool Still)
{
    private static readonly double[] Scales = [1, 1.5];

    /// <summary>Gets the options of a start without any demo option.</summary>
    public static DemoOptions None { get; } = new(false, null, 1, null, false);

    /// <summary>Gets why the command line of the demo was refused; the application then only reports it and leaves.</summary>
    public string? Error { get; init; }

    /// <summary>Reads the command line.</summary>
    /// <param name="args">The arguments.</param>
    /// <returns>The options.</returns>
    /// <exception cref="ArgumentException">When a value is missing or invalid, or a demo option is used without "--demo".</exception>
    public static DemoOptions Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var demo = false;
        string? folder = null;
        var scale = 1d;
        LauncherPhase? phase = null;
        var still = false;
        var demoOnly = false;
        for (var i = 0; i < args.Count; i++)
        {
            string Value() => ++i < args.Count
                ? args[i]
                : throw new ArgumentException($"{args[i - 1]} needs a value.");

            switch (args[i])
            {
                case "--demo":
                    demo = true;
                    break;
                case "--capture":
                    folder = Value();
                    demoOnly = true;
                    break;
                case "--scale":
                    if (!double.TryParse(Value(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out scale)
                        || !Scales.Contains(scale))
                    {
                        throw new ArgumentException("--scale must be 1.0 or 1.5.");
                    }

                    demoOnly = true;
                    break;
                case "--phase":
                    var name = Value();
                    if (!Enum.TryParse<LauncherPhase>(name, ignoreCase: true, out var parsed) || !Enum.IsDefined(parsed))
                    {
                        throw new ArgumentException($"Unknown phase '{name}'.");
                    }

                    phase = parsed;
                    demoOnly = true;
                    break;
                case "--still":
                    still = true;
                    demoOnly = true;
                    break;
                default:
                    // Other arguments belong to other parts of the launcher.
                    break;
            }
        }

        return demoOnly && !demo
            ? throw new ArgumentException("--capture, --scale, --phase and --still need --demo.")
            : new DemoOptions(demo, folder, scale, phase, still);
    }
}

// <copyright file="LauncherLog.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Settings;

using System.IO;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting;
using Serilog.Formatting.Display;

/// <summary>The log files of the launcher: one per day, kept for a week, without the folders of the player.</summary>
internal static class LauncherLog
{
    private const string Template = "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}";
    private const int RetainedDays = 7;

    /// <summary>Creates the logger. The file is created with the first entry.</summary>
    /// <param name="folder">The folder of the logs.</param>
    /// <returns>The logger.</returns>
    public static Logger Create(string folder)
        => new LoggerConfiguration()
            .WriteTo.File(
                new ShortPathFormatter(new MessageTemplateTextFormatter(Template, CultureInfo.InvariantCulture)),
                Path.Combine(folder, "launcher-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: RetainedDays)
            .CreateLogger();

    private sealed class ShortPathFormatter(ITextFormatter inner) : ITextFormatter
    {
        public void Format(LogEvent logEvent, TextWriter output)
        {
            using var text = new StringWriter(CultureInfo.InvariantCulture);
            inner.Format(logEvent, text);
            output.Write(PlayerPaths.Shorten(text.ToString()));
        }
    }
}

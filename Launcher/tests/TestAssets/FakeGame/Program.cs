// <copyright file="Program.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

using System.Collections;
using System.Globalization;

// The test steers it with an optional file in the working directory, with the lines "exit=<code>" and
// "wait=<milliseconds>", because the launcher passes neither arguments nor MU_ variables to the game.
const string ControlFile = "fakegame.control.log";
const string ReportFile = "fakegame.report.log";

var settings = File.Exists(ControlFile)
    ? File.ReadAllLines(ControlFile)
        .Select(line => line.Split('=', 2))
        .Where(parts => parts.Length == 2)
        .ToDictionary(parts => parts[0], parts => int.Parse(parts[1], CultureInfo.InvariantCulture), StringComparer.Ordinal)
    : [];

var report = new List<string> { "cwd=" + Directory.GetCurrentDirectory() };
report.AddRange(args.Select(argument => "arg=" + argument));
report.AddRange(Environment.GetEnvironmentVariables()
    .Cast<DictionaryEntry>()
    .Select(variable => (Name: (string)variable.Key, Value: (string?)variable.Value))
    .Where(variable => variable.Name.StartsWith("MU_", StringComparison.OrdinalIgnoreCase)
        || variable.Name.StartsWith("FAKEGAME_", StringComparison.OrdinalIgnoreCase))
    .Select(variable => $"env={variable.Name}={variable.Value}"));

// Written under another name first, so that a test never reads half a report.
File.WriteAllLines(ReportFile + ".tmp", report);
File.Move(ReportFile + ".tmp", ReportFile, overwrite: true);

Thread.Sleep(settings.GetValueOrDefault("wait"));
return settings.GetValueOrDefault("exit");

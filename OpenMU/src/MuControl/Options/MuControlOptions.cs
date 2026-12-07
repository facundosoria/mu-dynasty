// <copyright file="MuControlOptions.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.MuControl.Options;

/// <summary>
/// Options for the MuControl service.
/// </summary>
public sealed class MuControlOptions
{
    /// <summary>
    /// The configuration section name.
    /// </summary>
    public const string SectionName = "MuControl";

    /// <summary>
    /// The legacy admin panel URL used when nothing is configured, matching the loopback port the
    /// all-in-one compose file publishes for the startup container.
    /// </summary>
    public const string DefaultLegacyAdminUrl = "http://127.0.0.1:8081";

    /// <summary>
    /// Gets or sets the runtime bridge base URL.
    /// </summary>
    public string RuntimeUrl { get; set; } = "http://openmu-startup:8080";

    /// <summary>
    /// Gets or sets the token used for bridge calls.
    /// </summary>
    public string? ManagementToken { get; set; }

    /// <summary>
    /// Gets or sets the public operator token.
    /// </summary>
    public string? OperatorToken { get; set; }

    /// <summary>
    /// Gets or sets the key used to protect durable idempotency fingerprints.
    /// </summary>
    public string? IdempotencyHmacKey { get; set; }

    /// <summary>
    /// Gets or sets the data path used for durable journals.
    /// </summary>
    public string? DataPath { get; set; }

    /// <summary>
    /// Gets or sets the static web root.
    /// </summary>
    public string? WebRootPath { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the loopback UI may use an
    /// ephemeral HTTP-only operator session.
    /// </summary>
    public bool LocalUiSessionEnabled { get; set; }

    /// <summary>
    /// Gets or sets the path of the committed spawn-seed JSON file to keep in sync with live spot
    /// edits. Null/unset disables the feature entirely.
    /// </summary>
    public string? SpawnSeedPath { get; set; }

    /// <summary>
    /// Gets or sets the raw watched-map list for spawn-seed sync, formatted as
    /// <c>"number:Name,number:Name,..."</c> (e.g. <c>"0:Lorencia,3:Noria"</c>).
    /// </summary>
    public string? SpawnSeedMaps { get; set; }

    /// <summary>
    /// Gets or sets the base URL of the legacy OpenMU admin panel, which the "Panel viejo" page
    /// embeds for the features MuControl does not own yet (configuration grids, merchants, setup,
    /// configuration updates, admin users). Its origin is added to the frame-src of the CSP.
    /// </summary>
    /// <remarks>
    /// Keep the host identical to the one MuControl itself is reached on, so the admin panel's
    /// Blazor circuit keeps its cookies inside the iframe: cookies ignore the port, so
    /// <c>127.0.0.1:8082</c> framing <c>127.0.0.1:8081</c> stays same-site, while
    /// <c>localhost:8082</c> framing <c>127.0.0.1:8081</c> does not.
    /// </remarks>
    public string LegacyAdminUrl { get; set; } = DefaultLegacyAdminUrl;

    /// <summary>
    /// Gets the normalized runtime options.
    /// </summary>
    public MuControlRuntimeOptions Runtime { get; private set; } = null!;

    /// <summary>
    /// Creates options from configuration and environment variables.
    /// </summary>
    /// <param name="configuration">The configuration root.</param>
    /// <param name="contentRootPath">The content root path.</param>
    /// <returns>The options.</returns>
    public static MuControlOptions FromConfiguration(IConfiguration configuration, string contentRootPath)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentRootPath);

        var options = configuration.GetSection(SectionName).Get<MuControlOptions>() ?? new MuControlOptions();
        options.RuntimeUrl = configuration["OPENMU_RUNTIME_URL"] ?? options.RuntimeUrl;
        options.ManagementToken = configuration["OPENMU_MANAGEMENT_TOKEN"] ?? options.ManagementToken;
        options.OperatorToken = configuration["MUCONTROL_OPERATOR_TOKEN"] ?? options.OperatorToken;
        options.IdempotencyHmacKey = configuration["MUCONTROL_IDEMPOTENCY_HMAC_KEY"] ?? options.IdempotencyHmacKey;
        options.DataPath = configuration["MUCONTROL_DATA_PATH"] ?? options.DataPath;
        options.WebRootPath = configuration["MUCONTROL_WEB_ROOT_PATH"] ?? options.WebRootPath;
        options.LocalUiSessionEnabled = configuration.GetValue<bool?>("MUCONTROL_LOCAL_UI_SESSION_ENABLED")
            ?? options.LocalUiSessionEnabled;
        options.SpawnSeedPath = configuration["MUCONTROL_SPAWN_SEED_PATH"] ?? options.SpawnSeedPath;
        options.SpawnSeedMaps = configuration["MUCONTROL_SPAWN_SEED_MAPS"] ?? options.SpawnSeedMaps;
        options.LegacyAdminUrl = configuration["MUCONTROL_LEGACY_ADMIN_URL"] ?? options.LegacyAdminUrl;

        options.RuntimeUrl = options.RuntimeUrl.Trim().TrimEnd('/');
        options.LegacyAdminUrl = string.IsNullOrWhiteSpace(options.LegacyAdminUrl)
            ? DefaultLegacyAdminUrl
            : options.LegacyAdminUrl.Trim().TrimEnd('/');
        ArgumentException.ThrowIfNullOrWhiteSpace(options.ManagementToken);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.OperatorToken);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.IdempotencyHmacKey);
        if (options.ManagementToken.Length < 32
            || options.OperatorToken.Length < 32
            || options.IdempotencyHmacKey.Length < 32)
        {
            throw new ArgumentException(
                "MuControl management, operator, and idempotency secrets must each contain at least 32 characters.",
                nameof(configuration));
        }

        options.DataPath ??= Path.Combine(contentRootPath, "MuControlData");
        options.WebRootPath ??= Path.Combine(contentRootPath, "wwwroot");

        Directory.CreateDirectory(options.DataPath);
        Directory.CreateDirectory(options.WebRootPath);
        Directory.CreateDirectory(Path.Combine(options.DataPath, "audit"));
        Directory.CreateDirectory(Path.Combine(options.DataPath, "idempotency"));
        Directory.CreateDirectory(Path.Combine(options.DataPath, "packs"));

        options.Runtime = new MuControlRuntimeOptions(
            new Uri(options.RuntimeUrl, UriKind.Absolute),
            options.ManagementToken,
            options.OperatorToken,
            options.DataPath,
            options.WebRootPath,
            options.IdempotencyHmacKey,
            options.LocalUiSessionEnabled,
            options.SpawnSeedPath,
            ParseSpawnSeedMaps(options.SpawnSeedMaps))
        {
            LegacyAdminUrl = options.LegacyAdminUrl,
        };

        return options;
    }

    private static IReadOnlyList<SpawnSeedMapEntry> ParseSpawnSeedMaps(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return [];
        }

        var entries = new List<SpawnSeedMapEntry>();
        foreach (var part in raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var pieces = part.Split(':', 2);
            if (pieces.Length == 2 && short.TryParse(pieces[0], out var number) && !string.IsNullOrWhiteSpace(pieces[1]))
            {
                entries.Add(new SpawnSeedMapEntry(number, pieces[1].Trim()));
            }
        }

        return entries;
    }
}

/// <summary>
/// One watched map for automatic spawn-seed sync.
/// </summary>
public sealed record SpawnSeedMapEntry(short Number, string Name);

/// <summary>
/// The normalized runtime options.
/// </summary>
public sealed record MuControlRuntimeOptions(
    Uri RuntimeUri,
    string? ManagementToken,
    string? OperatorToken,
    string DataPath,
    string WebRootPath,
    string IdempotencyHmacKey,
    bool LocalUiSessionEnabled = false,
    string? SpawnSeedPath = null,
    IReadOnlyList<SpawnSeedMapEntry>? SpawnSeedWatchedMaps = null)
{
    /// <summary>
    /// Gets the watched maps, always non-null.
    /// </summary>
    public IReadOnlyList<SpawnSeedMapEntry> SpawnSeedWatchedMaps { get; init; } = SpawnSeedWatchedMaps ?? [];

    /// <summary>
    /// Gets the base URL of the legacy OpenMU admin panel embedded by the "Panel viejo" page.
    /// </summary>
    public string LegacyAdminUrl { get; init; } = MuControlOptions.DefaultLegacyAdminUrl;
}

// <copyright file="Program.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

using System.Text.Json;
using System.Text.Json.Serialization;
using MUnique.OpenMU.MuControl.Endpoints;
using MUnique.OpenMU.MuControl.Options;
using MUnique.OpenMU.MuControl.Services;
using MUnique.OpenMU.MuControl.Services.Audit;
using MUnique.OpenMU.MuControl.Services.Auth;
using MUnique.OpenMU.MuControl.Services.Bridge;
using MUnique.OpenMU.MuControl.Services.Idempotency;
using MUnique.OpenMU.Interfaces.Serialization;
using MUnique.OpenMU.MuControl.Services.Packs;
using MUnique.OpenMU.MuControl.Services.SpawnSeed;

var builder = WebApplication.CreateBuilder(args);

var options = MuControlOptions.FromConfiguration(builder.Configuration, builder.Environment.ContentRootPath);

builder.Services.AddSingleton<IOptions<MuControlRuntimeOptions>>(Options.Create(options.Runtime));
builder.Services.AddSingleton<IOptions<MuControlOptions>>(Options.Create(options));
builder.Services.AddSingleton(options);
builder.Services.AddSingleton(options.Runtime);
builder.Services.ConfigureHttpJsonOptions(jsonOptions =>
{
    jsonOptions.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, false));
    jsonOptions.SerializerOptions.Converters.Add(new CanonicalUnsigned64JsonConverter());
});
builder.Services.AddHttpClient<IMuControlBridgeClient, MuControlBridgeClient>();
builder.Services.AddSingleton<IMuControlCoordinator, MuControlCoordinator>();
builder.Services.AddSingleton<IAuditJournal, JsonlAuditJournal>();
builder.Services.AddSingleton<IIdempotencyStore, JsonlIdempotencyStore>();
builder.Services.AddSingleton<IItemPackStore, JsonItemPackStore>();
builder.Services.AddSingleton<ISpawnSeedWriter, SpawnSeedWriter>();
builder.Services.AddSingleton<ILocalUiSessionService, LocalUiSessionService>();
builder.Services.AddSingleton<MuControlEndpointMapper>();
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);

builder.Services.AddRouting();

var app = builder.Build();

// The "Panel viejo" page frames the legacy admin panel, which runs on its own port, so frame-src
// has to name it explicitly instead of inheriting the 'self' of default-src.
var frameSources = new List<string> { "'self'", "http://127.0.0.1:*", "http://localhost:*" };
if (Uri.TryCreate(options.Runtime.LegacyAdminUrl, UriKind.Absolute, out var legacyAdminUri))
{
    frameSources.Add(legacyAdminUri.GetLeftPart(UriPartial.Authority));
}

var frameSrc = string.Join(' ', frameSources.Distinct(StringComparer.Ordinal));

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers["Content-Security-Policy"] =
        "default-src 'self'; base-uri 'none'; frame-ancestors 'none'; object-src 'none'; "
        + "script-src 'self'; style-src 'self'; img-src 'self' data:; "
        + $"frame-src {frameSrc}; "
        + "connect-src 'self' http://127.0.0.1:* http://localhost:*";
    if (context.Request.Path.StartsWithSegments("/api"))
    {
        context.Response.Headers["Cache-Control"] = "no-store";
    }

    await next(context).ConfigureAwait(false);
});

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapMuControlEndpoints();

app.Run();

public partial class Program;

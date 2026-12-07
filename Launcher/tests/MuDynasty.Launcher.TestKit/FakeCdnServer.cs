// <copyright file="FakeCdnServer.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.TestKit;

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Net.Http.Headers;

/// <summary>
/// A static file server on the loopback interface, which serves byte ranges and can misbehave on purpose.
/// Paths are written without a leading '/', e.g. "packs/&lt;sha256&gt;". See the README of the TestKit.
/// </summary>
public sealed class FakeCdnServer : IAsyncDisposable
{
    private const int ThrottleSlicesPerSecond = 20;
    private static readonly TimeSpan CutFlushDelay = TimeSpan.FromMilliseconds(100);

    private readonly ConcurrentDictionary<string, byte[]> _content = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, RequestDelegate> _overrides = new(StringComparer.Ordinal);
    private readonly ConcurrentQueue<CdnRequest> _requests = new();
    private readonly List<InjectedFault> _faults = [];
    private readonly CancellationTokenSource _stopping = new();
    private readonly string? _directory;
    private WebApplication? _application;
    private Uri? _baseUrl;
    private bool _disposed;

    private FakeCdnServer(string? directory)
    {
        this._directory = directory is null ? null : Path.GetFullPath(directory);
    }

    /// <summary>Gets the address, like http://127.0.0.1:51234/.</summary>
    public Uri BaseUrl => this._baseUrl ?? throw new InvalidOperationException("The server is not started.");

    /// <summary>Gets the requests in the order they arrived.</summary>
    public IReadOnlyList<CdnRequest> Requests => [.. this._requests];

    /// <summary>Starts a server on a free port.</summary>
    /// <param name="directory">
    /// A folder to serve, laid out like the publisher output (packs/, manifests/). Content added in memory wins over it.
    /// </param>
    /// <returns>The running server.</returns>
    public static async Task<FakeCdnServer> StartAsync(string? directory = null)
    {
        var server = new FakeCdnServer(directory);
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
        var application = builder.Build();
        application.Run(server.HandleAsync);
        await application.StartAsync().ConfigureAwait(false);

        var addresses = application.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!;
        server._application = application;
        server._baseUrl = new Uri(addresses.Addresses.First() + "/");
        return server;
    }

    /// <summary>Gets the URL of a path.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The URL.</returns>
    public Uri UrlOf(string path) => new(this.BaseUrl, path);

    /// <summary>Publishes content in memory, replacing what the path had.</summary>
    /// <param name="path">The path.</param>
    /// <param name="content">The content.</param>
    public void Add(string path, byte[] content) => this._content[path] = content;

    /// <summary>Publishes the packs of a manifest below a folder.</summary>
    /// <param name="packs">The packs.</param>
    /// <param name="folder">The folder.</param>
    public void AddPacks(BuiltPacks packs, string folder = "packs/")
    {
        ArgumentNullException.ThrowIfNull(packs);
        foreach (var (hash, bytes) in packs.Packs)
        {
            this.Add(folder + hash, bytes);
        }
    }

    /// <summary>Removes the content in memory, the redirection or the handler of a path.</summary>
    /// <param name="path">The path.</param>
    public void Remove(string path)
    {
        this._content.TryRemove(path, out _);
        this._overrides.TryRemove(path, out _);
    }

    /// <summary>Redirects a path.</summary>
    /// <param name="path">The path.</param>
    /// <param name="target">Where to.</param>
    /// <param name="statusCode">The redirection status.</param>
    public void Redirect(string path, Uri target, int statusCode = StatusCodes.Status302Found)
    {
        ArgumentNullException.ThrowIfNull(target);
        this.Handle(path, context =>
        {
            context.Response.StatusCode = statusCode;
            context.Response.Headers.Location = target.AbsoluteUri;
            return Task.CompletedTask;
        });
    }

    /// <summary>Answers a path with custom code, for attacks which no fault covers (lying headers, endless bodies).</summary>
    /// <param name="path">The path.</param>
    /// <param name="handler">The handler.</param>
    public void Handle(string path, RequestDelegate handler) => this._overrides[path] = handler;

    /// <summary>Injects a fault. Faults add up.</summary>
    /// <param name="fault">The fault.</param>
    /// <param name="path">The path, or <see langword="null"/> for every path.</param>
    public void Inject(Fault fault, string? path = null)
    {
        ArgumentNullException.ThrowIfNull(fault);
        lock (this._faults)
        {
            this._faults.Add(new InjectedFault(path, fault));
        }
    }

    /// <summary>Removes every fault.</summary>
    public void ClearFaults()
    {
        lock (this._faults)
        {
            this._faults.Clear();
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (this._disposed)
        {
            return;
        }

        this._disposed = true;
        await this._stopping.CancelAsync().ConfigureAwait(false);
        if (this._application is not null)
        {
            await this._application.DisposeAsync().ConfigureAwait(false);
            this._application = null;
        }

        this._stopping.Dispose();
    }

    private static async Task WriteBodyAsync(HttpContext context, ReadOnlyMemory<byte> body, List<Fault> faults, CancellationToken cancellationToken)
    {
        var cut = faults.FirstOrDefault(fault => fault.Kind == FaultKind.CutAfter && fault.Amount < body.Length);
        var toSend = cut is null ? body : body[..(int)cut.Amount];
        var throttle = faults.FirstOrDefault(fault => fault.Kind == FaultKind.Throttle);
        var response = context.Response;
        await response.StartAsync(cancellationToken).ConfigureAwait(false);
        if (throttle is null)
        {
            await response.Body.WriteAsync(toSend, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            var slice = (int)Math.Max(1, throttle.Amount / ThrottleSlicesPerSecond);
            var watch = Stopwatch.StartNew();
            for (var sent = 0; sent < toSend.Length;)
            {
                var length = Math.Min(slice, toSend.Length - sent);
                await response.Body.WriteAsync(toSend.Slice(sent, length), cancellationToken).ConfigureAwait(false);
                await response.Body.FlushAsync(cancellationToken).ConfigureAwait(false);
                sent += length;
                var wait = TimeSpan.FromSeconds((double)sent / throttle.Amount) - watch.Elapsed;
                if (wait > TimeSpan.Zero)
                {
                    await Task.Delay(wait, cancellationToken).ConfigureAwait(false);
                }
            }
        }

        await response.Body.FlushAsync(cancellationToken).ConfigureAwait(false);
        if (cut is not null)
        {
            // Gives the sent bytes time to leave before the connection is reset.
            await Task.Delay(CutFlushDelay, cancellationToken).ConfigureAwait(false);
            context.Abort();
        }
    }

    private async Task HandleAsync(HttpContext context)
    {
        var request = context.Request;
        var path = request.Path.Value?.TrimStart('/') ?? string.Empty;
        string? range = request.Headers.TryGetValue(HeaderNames.Range, out var header) ? header.ToString() : null;
        this._requests.Enqueue(new CdnRequest(request.Method, path, request.QueryString.Value ?? string.Empty, range));

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, this._stopping.Token);
        try
        {
            await this.RespondAsync(context, path, linked.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (linked.IsCancellationRequested)
        {
            context.Abort();
        }
    }

    private async Task RespondAsync(HttpContext context, string path, CancellationToken cancellationToken)
    {
        var (faults, status) = this.TakeFaults(path);
        foreach (var delay in faults.Where(fault => fault.Kind == FaultKind.Delay))
        {
            await Task.Delay(delay.Duration, cancellationToken).ConfigureAwait(false);
        }

        if (faults.Any(fault => fault.Kind == FaultKind.Hang))
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken).ConfigureAwait(false);
        }

        var response = context.Response;
        if (status is not null)
        {
            response.StatusCode = status.Value;
            return;
        }

        if (this._overrides.TryGetValue(path, out var handler))
        {
            await handler(context).ConfigureAwait(false);
            return;
        }

        var content = await this.FindContentAsync(path, cancellationToken).ConfigureAwait(false);
        if (content is null)
        {
            response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        var corrupted = faults.Where(fault => fault.Kind == FaultKind.CorruptByte && fault.Amount < content.Length).ToList();
        if (corrupted.Count > 0)
        {
            content = [.. content];
            corrupted.ForEach(fault => content[fault.Amount] ^= 0xFF);
        }

        ReadOnlyMemory<byte> body = content;
        response.Headers.AcceptRanges = "bytes";
        if (!faults.Any(fault => fault.Kind == FaultKind.IgnoreRange))
        {
            var typed = context.Request.GetTypedHeaders().Range;
            if (typed is { Unit.Value: "bytes", Ranges.Count: 1 })
            {
                var requested = typed.Ranges.First();
                var from = requested.From ?? Math.Max(0, content.Length - requested.To!.Value);
                var to = requested.From is null ? content.Length - 1 : Math.Min(requested.To ?? long.MaxValue, content.Length - 1);
                if (from > to)
                {
                    response.StatusCode = StatusCodes.Status416RangeNotSatisfiable;
                    response.Headers.ContentRange = $"bytes */{content.Length}";
                    return;
                }

                response.StatusCode = StatusCodes.Status206PartialContent;
                response.Headers.ContentRange = $"bytes {from}-{to}/{content.Length}";
                body = body.Slice((int)from, (int)(to - from + 1));
            }
        }

        response.ContentType = "application/octet-stream";
        response.ContentLength = body.Length;
        if (!HttpMethods.IsHead(context.Request.Method))
        {
            await WriteBodyAsync(context, body, faults, cancellationToken).ConfigureAwait(false);
        }
    }

    private (List<Fault> Faults, int? Status) TakeFaults(string path)
    {
        lock (this._faults)
        {
            var matching = this._faults.Where(injected => injected.Path is null || injected.Path == path).ToList();
            var status = matching.FirstOrDefault(injected => injected.Fault.Kind == FaultKind.Status && injected.Remaining > 0);
            if (status is not null)
            {
                status.Remaining--;
            }

            return (matching.Select(injected => injected.Fault).ToList(), status?.Fault.Code);
        }
    }

    private async Task<byte[]?> FindContentAsync(string path, CancellationToken cancellationToken)
    {
        if (this._content.TryGetValue(path, out var content))
        {
            return content;
        }

        if (this._directory is null)
        {
            return null;
        }

        var file = Path.GetFullPath(Path.Combine(this._directory, path));
        return file.StartsWith(this._directory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && File.Exists(file)
            ? await File.ReadAllBytesAsync(file, cancellationToken).ConfigureAwait(false)
            : null;
    }

    private sealed class InjectedFault
    {
        public InjectedFault(string? path, Fault fault)
        {
            this.Path = path;
            this.Fault = fault;
            this.Remaining = fault.Times;
        }

        public string? Path { get; }

        public Fault Fault { get; }

        public int Remaining { get; set; }
    }
}

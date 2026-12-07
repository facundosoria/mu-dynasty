# TestKit

Shared helpers of the launcher tests. No test uses the internet.

| Type | Purpose |
| --- | --- |
| `TestKeys` | Fixed key pairs, derived from their ids. `RootRing` trusts `test-root-1` and `test-root-2`. |
| `TestSigner` | Signs payloads with the manifest domain, the keys domain or none. |
| `ManifestBuilder` | Builds a valid manifest and its packs; any field can be changed or broken. |
| `KeysBuilder` | Builds the keys document which goes with those manifests. |
| `VectorGenerator` | Rewrites `contracts/vectors`. |
| `FakeCdnServer` | A loopback file server with byte ranges and injected faults. |
| `TempInstall` | A temporary `InstallLayout` which deletes itself. |
| `FixedTimeProvider` | A clock which a test moves. |
| `FakeProcessSnapshot` | A list of processes which a test controls. |
| `TestClock` | The fixed time (2026-12-01T00:00:00Z) of the default documents. |
| `RepositoryPaths` | The `Launcher` and `contracts` folders. |

## Test keys

| Key id | Channels | Roles | Note |
| --- | --- | --- | --- |
| `test-root-1`, `test-root-2` | | | Sign keys documents. |
| `test-pub-stable` | stable | client, integrity | Default first signer. |
| `test-pub-stable-next` | stable | client, integrity | A rotated key. |
| `test-pub-test` | test | client, integrity | |
| `test-pub-expired` | stable | client, integrity | Expired before the fixed clock. |
| `test-pub-norole` | stable | executables | A second signer without the launcher role. |
| `test-exec` | stable, test | executables, launcher | Default second signer. |
| `test-pub-revoked` | | | Listed as revoked. |
| `test-unknown` | | | Listed nowhere. |

## FakeCdnServer

The server listens on `http://127.0.0.1:<free port>/`. Paths are written without a leading `/`.
Content comes from memory (`Add`, `AddPacks`) or from a folder given to `StartAsync`, laid out like
the publisher output.

| Member | Behaviour |
| --- | --- |
| `StartAsync(directory?)` | Starts a server. Dispose it with `await using`. |
| `BaseUrl`, `UrlOf(path)` | Addresses. |
| `Add(path, bytes)`, `AddPacks(packs)`, `Remove(path)` | Content in memory. |
| `Inject(fault, path?)`, `ClearFaults()` | Faults for one path or all of them. They add up. |
| `Redirect(path, target, status)` | A redirection. |
| `Handle(path, handler)` | Custom answers, for lying headers or endless bodies. |
| `Requests` | Every request with method, path, query and `Range` header. |

A single `Range: bytes=a-b`, `a-` or `-n` is answered with `206`; a range after the end with `416`.
Several ranges in one request are answered with `200` and the complete body.

| Fault | Behaviour |
| --- | --- |
| `Fault.CutAfter(bytes)` | Announces the full length, sends `bytes` bytes and resets the connection. |
| `Fault.Status(code, times)` | Answers the status `times` times, then behaves. |
| `Fault.IgnoreRange()` | Answers `200` with the complete body. |
| `Fault.CorruptByte(offset)` | Inverts the byte at that position of the resource, also inside ranges. |
| `Fault.Throttle(bytesPerSecond)` | Sends slowly. |
| `Fault.Delay(delay)` | Waits before answering. |
| `Fault.Hang()` | Never answers, until the client gives up or the server is disposed. |

```csharp
await using var cdn = await FakeCdnServer.StartAsync();
var builder = new ManifestBuilder();
builder.BaseUrls.Clear();
builder.BaseUrls.Add(cdn.UrlOf("packs/").AbsoluteUri);

cdn.AddPacks(builder.BuildPacks());
cdn.Add("manifests/stable.json", builder.BuildEnvelope());
cdn.Add("manifests/keys.json", new KeysBuilder().BuildEnvelope());

// The first request for the keys fails, and the pack download is cut once it passed 10 bytes.
cdn.Inject(Fault.Status(503), "manifests/keys.json");
cdn.Inject(Fault.CutAfter(10), "packs/" + builder.BuildPacks().Packs[0].Key);

// ... run the code under test with TestKeys.RootRing, a FixedTimeProvider and AllowLoopbackHttp ...

Assert.That(cdn.Requests.Select(request => request.Range), Has.Some.EqualTo("bytes=10-"));
```

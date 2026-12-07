# MU Dynasty Launcher

The Windows launcher of MU Dynasty: it installs, updates, verifies and starts the game client.
It is built with WPF on .NET 10 and updates itself with Velopack.

Everything which reaches the computer of a player is described by a signed manifest. Files are only
written into the game folder after their hashes were checked, and a manifest needs two Ed25519
signatures from keys which are kept apart.

## Structure

| Folder | Content |
| --- | --- |
| `src/MuDynasty.Launcher.Core` | The engine, without user interface or player texts. |
| `src/MuDynasty.Launcher.App` | The WPF application. |
| `src/MuDynasty.Launcher.Publisher` | `mud-publish`, which publishes a client version. |
| `tests/MuDynasty.Launcher.TestKit` | Test keys, builders and a fake CDN. See its [README](tests/MuDynasty.Launcher.TestKit/README.md). |
| `tests/MuDynasty.Launcher.*.Tests` | NUnit tests. |
| `contracts` | JSON schemas, examples and signature vectors. |
| `docs/adr` | Architecture decision records. |

## Contracts

- `contracts/envelope.schema.json`: the envelope with the exact payload bytes and their signatures.
- `contracts/manifest.schema.json`: the payload of a client manifest. The files of a manifest are
  stored in packs of at most 24 MiB; each file names its pack, offset and stored size, and is
  downloaded from `baseUrl + pack` with a range request.
- `contracts/keys.schema.json`: the payload of the publishing keys document, signed by an offline root key.
- `contracts/examples`: one valid example of each payload.
- `contracts/vectors`: signed documents with their expected results in `vectors.json`. They are
  generated from fixed test keys and a fixed clock. After a contract change, rewrite them with:

  ```powershell
  dotnet test Launcher/tests/MuDynasty.Launcher.Core.Tests --filter "Name=RewriteVectors"
  ```

The launcher ignores properties which it does not know, so optional fields can be added without a new
schema version. The schemas are strict because they are the contract of the publisher.

## Build and test

From the repository root:

```powershell
dotnet build Launcher/MuDynasty.Launcher.sln -c Release
dotnet test Launcher/MuDynasty.Launcher.sln -c Release --no-build
dotnet list Launcher/MuDynasty.Launcher.sln package --vulnerable --include-transitive
```

Package versions live in `Directory.Packages.props`. `Release` restores in locked mode, so after
changing a package run `dotnet restore Launcher/MuDynasty.Launcher.sln --force-evaluate` and commit
the `packages.lock.json` files with the change. Packages come from nuget.org only (`nuget.config`).

All text files below `Launcher/` use CRLF line ends.

## Architecture decisions

| ADR | Decision |
| --- | --- |
| [L001](docs/adr/ADR-L001-wpf-and-velopack.md) | WPF on .NET 10 with Velopack |
| [L002](docs/adr/ADR-L002-signed-envelope.md) | Signed envelope with the exact manifest bytes |
| [L003](docs/adr/ADR-L003-file-packs.md) | Files stored in immutable packs |
| [L004](docs/adr/ADR-L004-manifest-sources.md) | Static CDN first, web as a mirror |
| [L005](docs/adr/ADR-L005-folders.md) | Installation folders |
| [L006](docs/adr/ADR-L006-ed25519-library.md) | Ed25519 with BouncyCastle |
| [L007](docs/adr/ADR-L007-contract-first.md) | Contract first, texts in the application |
| [L008](docs/adr/ADR-L008-testing.md) | NUnit, Moq, a fake CDN and committed vectors |
| [L009](docs/adr/ADR-L009-signed-integrity-rules.md) | Integrity rules inside the signed manifest |
| [L010](docs/adr/ADR-L010-launcher-update-gate.md) | Launcher updates only as the manifest names them |
| [L011](docs/adr/ADR-L011-user-folder.md) | Fixed user folder of the client |
| [L012](docs/adr/ADR-L012-publication-gate.md) | Publication gate |
| [L013](docs/adr/ADR-L013-two-level-keys.md) | Two levels of keys |
| [L014](docs/adr/ADR-L014-two-signatures.md) | Two signatures for everything which runs |
| [L015](docs/adr/ADR-L015-self-contained-folder.md) | Self-contained folder, no remote HTML |

## Publisher

`mud-publish` (`src/MuDynasty.Launcher.Publisher`) turns a client build into the static site which is
deployed to Cloudflare Pages. It has the commands `keygen`, `keys`, `plan`, `publish`, `verify`,
`audit` and `deploy`.

- Only a clean, tagged `windows-x64` Release build without the control socket is published; the test
  channel may allow development builds, never one with the control socket.
- Files are stored one by one, as zstd or as is, in packs of at most 24 MiB. Unchanged files keep
  their pack.
- Every manifest is signed with two keys, checked against the published keys document, read back with
  the reader of the launcher and written down in `publish/releases`.
- What is published is set in `publish/publish-rules.json`.

See [the publication runbook](docs/runbook-publicar.md) and
[the incident runbook](docs/runbook-incidentes.md).

## Update engine

The engine in `Core/{Storage,Sources,Scanning,Planning,Transfer,Apply}` takes an installation from one version to
the next. It has no user interface; the workflow calls it in this order:

1. `IUpdateApplier.RecoverAsync`, before anything else touches the installation.
2. `IManifestProvider.GetLatestAsync`: the keys document (`KeysUrls`, then the copy in `state\keys.json`), then the
   manifest from the first source which verifies and whose URLs are allowed (R13).
3. `IFileScanner.ScanAsync`: quick (hashes code and critical files, trusts size and date of unchanged data) or full.
4. `IUpdatePlanner.CreatePlan`.
5. `IUpdateDownloader.DownloadAsync` into `cache\staged`. Cancelling pauses; calling it again resumes.
6. `IUpdateApplier.ApplyAsync`.

### Composition

`services.AddLauncherCore(options)` registers all of Core, including `ILauncherWorkflow`, which runs the order
above, checks extra files and processes and starts the game. The application registers logging; a `TimeProvider` or
a `TrustedKeyRing` which it registered before stays. `IApplyFaultInjector` is never registered, and every request
uses one client made with `LauncherHttp.CreateHandler`.

The options of the application are made in `App/Composition/AppServices.cs`: the addresses are built into it
(`LauncherDefaults`) and `launcher.json` in `%LOCALAPPDATA%\MU Dynasty` holds `installFolder`, `channel`,
`maxBytesPerSecond` and `animationsEnabled`. It is read by its byte order mark (UTF-8 without one); a file which
cannot be read leaves the defaults and a warning in the log. Logs go to the `logs` folder of the installation, one file per day, kept
for a week. Without a pinned publisher Authenticode is not required.

The manifest and the keys come from the Cloudflare Pages site (`https://<proyecto-cdn>.pages.dev/`), the launcher from
the releases on `github.com`. Web mirrors are an empty list until the web exists; without one the state of the game
server is asked by TCP. The window hides the Discord link while there is no invitation.

Values which only exist once the accounts and keys were created are marked `MU_SETUP` and filled in by
`packaging/Set-ProductionValues.ps1`: `LauncherDefaults.ReleasesOwner`, `ProductionKeys`, `publish/roots.json` and
`publish/keys-input.json`. While the account or the roots are missing, a `Release` build writes the reason to the
error output and exits with 2 (the demo still runs), and `Pack-Launcher.ps1` refuses a `Release` package. See
[the setup guide](docs/puesta-en-marcha.md) (Spanish).

A `Debug` build can use a server on the same computer, laid out like the publisher output; it installs into
`MU Dynasty Dev`. A `Release` build refuses both options and exits with 2.

```powershell
dotnet run --project Launcher/src/MuDynasty.Launcher.App -c Debug -- --dev-server http://127.0.0.1:8080/ --dev-key <keyId>:<root public key in base64>
```

### Start of the game

- "Play" writes the settings and the server of the manifest to `config.ini`. `IniDocument` writes every
  `[CONNECTION SETTINGS]` section and every `ServerIP`/`ServerPort` in them, in single bytes without a byte order
  mark, and drops control characters and section lines without a closing bracket, so that the profile functions of
  Windows, which the client uses, read the same.
- `VerifiedGameLauncher` locks and verifies the executables, then inspects `game\` once more right before the
  start; a blocking extra file stops it (`ExtraFilesBlockedException`, shown as `BlockedByExtraFiles`). A library
  which the game loads later can still be planted after that instant.

### Download

- The wanted files of a pack are requested as byte ranges; ranges with a gap under 64 KB are requested together.
  Each stored object resumes from `cache\objects\<packedSha256>.part`.
- A server which answers `200` to a range, or `416`, switches that pack to a whole-pack download into
  `cache\packs\<sha256>.part`, which is resumable too and is cut apart afterwards.
- Up to `TransferOptions.Parallelism` packs are downloaded at once; the requests of one pack follow each other.
- Each mirror gets `AttemptsPerMirror` (7) failed requests in a row, with growing waits which add up to 8 to
  16 seconds, so that a short loss of the network goes unnoticed. A status which will not change (any 4xx but 408
  and 429) and a forbidden address move to the next mirror at once. Wrong bytes are fetched once
  more from zero before the next mirror is tried. Data which has the published hash but does not give the file
  fails at once.
- Free space is checked for what is not in the cache yet, plus room for as many whole packs as are downloaded at
  once (a server may ignore ranges), plus 10 %. A drive which fills up during the download also gives
  `InsufficientDiskSpaceException`; the partial files stay.

### Apply

`state\apply.journal` gets one line for each step, on disk before the step happens; the lines of 256 files are
flushed together. A cut before the `Commit` line is rolled back, a cut after it is rolled forward, and the recovery
itself can be interrupted. A recovery which meets a file in use, for example right after the launcher was killed,
is repeated for about 5 seconds. After `ApplyAsync` throws,
`RecoverAsync` has to run, followed by a new scan and plan: `ApplyAsync` refuses to run over a left-over journal.
A deleted file which is in the way of a new file or folder of the same name moves before the new files.
`ApplyAsync` reports `ApplyProgress` (verifying the download, then installing, each about every 100 files); the
workflow publishes it as `LauncherSnapshot.Apply` and the window shows the bar and the count.

### Safety rules

- Requests, including each of at most 3 redirections, only go to `AllowedHosts` over https (or loopback http in
  tests). The `HttpClient` must be created with `LauncherHttp.CreateHandler`, which does not follow redirections.
- Nothing is written, moved or deleted through a reparse point below the install root. This also refuses
  cloud-synchronised placeholder folders; the install root itself may be a link.
- The applier hashes every staged file again, up to 8 at once, before the first one reaches `game\`.

## Integrity

`Core/Integrity` finds what does not belong in `game\`, moves it out of the way and looks for cheating
programs. The rules come from the signed manifest.

- **Extra files** (`ExtraFileInspector`): walks `game\` including hidden entries, never enters a link, and
  classifies in this order: link, named NTFS stream or `*.local` redirection (block); allowed pattern;
  blocked pattern; `MZ` header (block); quarantine pattern; anything else (warn). Named streams are reported
  as `path:stream`, also on files of the manifest, and before the file which carries them: isolate findings in
  the order in which they are returned. The path `.` names the game folder itself, for example when it was
  replaced by a junction. An extra file which cannot be read fails the inspection.
- **Download marks**: a stream `Zone.Identifier` of at most 4 KiB with the content of a mark of Windows
  (`[ZoneTransfer]`, `key=value` lines, a numeric `ZoneId`) is not reported and stays. Windows adds it to
  everything extracted from a downloaded ZIP. A larger or different one blocks like any other stream.
- **Case**: names are compared without case, so nothing may make two names differ only in case. A folder which
  NTFS marks as case-sensitive blocks (`CaseSensitiveDirectory`, also `game\` itself), and so do both of two
  entries of one folder which differ only in case. Of files reached through two spellings of a folder only the
  one spelled like the manifest counts; the others are extra files. The quarantine refuses these findings
  (`NotSupportedException`): the user removes the second name and then the mark, with
  `fsutil file setCaseSensitiveInfo <folder> disable`.
- **Quarantine** (`FolderQuarantine`): `state\quarantine\<id>\` holds `content` and `entry.json`. Of a link
  only the link is removed and `entry.json` records its target. Every move and deletion happens through a
  handle whose final path was verified; a path which leads through a link is refused. Removing a stream keeps
  the attributes of its file. There is no restore.
- **Processes** (`ProcessInspector`): the exact image name or a part of the window title, without case. The
  list of processes never leaves the computer.
- **Authenticode** (`AuthenticodeVerifier`): `WinVerifyTrust` on the open handle with revocation checks of the
  chain, then the common name of the signer and the SHA-256 thumbprint of its issuer. Windows uses its cache
  of revocation lists when it is offline; without any revocation data the result is not valid. Only embedded
  signatures count: files which Windows signs through a catalog, such as `notepad.exe`, are `NotSigned`.

Some tests are ignored on computers which cannot run them: the stream and junction tests outside of NTFS,
the tests with case-sensitive folders if Windows refuses to make them,
the two symbolic link tests without developer mode or elevation, and the Authenticode tests without cached
revocation data for the certificate of the .NET host. One `[Explicit]` `Online` test checks the verifier
with online revocation.

## Window

The window follows the approved mockup (variant C): ruins under a violet storm, the "Alas Élficas" logo, the
title, and a bottom strip with the server state, the progress and the main button. It is 960 × 560 and shrinks
on screens which are smaller than that.

| Folder of `App` | Content |
| --- | --- |
| `Themes` | `Umbra.xaml` (every color, size, space and duration), `Controls.xaml` (styles) and `Scene.xaml` (the drawings of the background). |
| `Controls` | The scene, the logo, the motes, the cut corner border, spaced text, the bar and the motion clock. |
| `Views` | The main window and the settings, review and details panels. |
| `ViewModels` | Everything the views show; the main one talks to the engine only through `ILauncherWorkflow`. |
| `DesignTime` | The demo mode and the captures. |
| `Resources` | The texts of the player. `Strings.Designer.cs` is edited together with `Strings.resx`; a test compares them. |
| `Assets` | The fonts (SIL Open Font License, from `google/fonts`) and the logo of the web. |

Views contain no color literal; add a token to `Themes/Umbra.xaml` instead.

### Demo mode and captures

```powershell
dotnet run --project Launcher/src/MuDynasty.Launcher.App -c Release -- --demo
```

| Option | Effect |
| --- | --- |
| `--demo` | Fake data instead of the engine. F2 opens a selector of phases. |
| `--phase <name>` | Starts in a phase and stays there; a download keeps moving. |
| `--still` | Starts with the animations off. |
| `--capture <folder>` | Writes one PNG per phase, panel and some animation moments, then exits with 0. A failure exits with 1 and writes `capture-error.txt`. |
| `--scale <number>` | Pixels per unit of the captures: `1.0` or `1.5`. |

Every option except `--demo` needs `--demo`. With `--demo`, an option which cannot be read is reported on the
error output and the application exits with 2; without `--demo`, demo options are ignored.

### Motion

One timer (`MotionClock`, at most 30 frames per second) drives every animation. The animations are off when
Windows or the player switches them off, and they pause while the window is minimized or covered by other
windows. The layers of the background are rendered once into bitmaps, so a frame only moves and fades pictures.

## Self-update

The launcher is installed and updated with Velopack (`Velopack` and the `vpk` tool, both pinned to **1.2.161**,
released 2026-09-29; checked on 2026-11-30: no security advisory in the repository of Velopack and no vulnerable
package). Check the release notes and advisories again before changing the version, and change both together
(`Directory.Packages.props`, `packaging/.config/dotnet-tools.json`).

### Pack

```powershell
.\Launcher\packaging\Pack-Launcher.ps1 -Version 1.0.1 -OutputDirectory D:\Releases\launcher
```

It publishes the application self-contained for `win-x64` as a folder (never a single self-extracting file,
ADR-L015), gives the assembly and the package the same version and writes the installer
(`MuDynastyLauncher-win-Setup.exe`), the full package and the feed files (`releases.win.json`) outside of the
repository. There are no delta packages: the launcher accepts exactly the bytes which the manifest names. It prints
the SHA-256 of the package, which is published with the next client version:

```powershell
mud-publish publish ... --launcher-version 1.0.1 --launcher-feed https://github.com/<owner>/<repository>/ `
    --launcher-package-sha256 <hash>
```

**Every installed launcher older than `--launcher-version` updates itself** (see "When it updates"). Add
`--min-launcher-version 1.0.1` only when older launchers must not play any more. Upload the files to the release of
the repository before publishing the manifest which names them. Uploading them early is harmless: launchers only look
for the version of the manifest, so a newer release in the feed is ignored until a manifest names it, and older
releases may stay.

### When it updates

The `launcher` block of the signed manifest names a version. Equal to or older than the running one: nothing happens
and the feed is not asked; there are no downgrades. Newer:

| Running launcher | What happens |
| --- | --- |
| Older than `minLauncherVersion` | The window offers only "Actualizar launcher", which downloads, restarts and tells the player about a failure. |
| `minLauncherVersion` or newer | Silent and optional. The download starts when the launcher rests and gives way to the player; the restart happens only at rest. |

The launcher rests in `Ready`, `NotInstalled`, `UpdateAvailable` and `Error` while no request runs, never while it
checks, downloads, applies or the game is open.

The optional download never runs beside one of the game. Every request of the player (install, update, resume,
"Jugar", "Reparar", the actions on extra files) cancels it and reaches the engine only once it ended; it starts again
from the first byte at the next rest, and none starts while a request runs or the download of the game is paused. It
obeys the speed limit of the settings, also when that changes while it runs (a `--dev-feed` folder is copied without
one). The required update is not limited.

No package grows past the largest file of the launcher (`LauncherLimits.MaxFileBytes`, 512 MiB), whatever the feed
announces, in the optional and in the required update: the download ends there, what was written is deleted and the
package is refused (a `--dev-feed` folder is not bounded). A slow download is not cut by time: the 30 minutes of
Velopack only cover the wait for the answer of the server.

A download which is complete outside of a rest stays in the packages folder and is applied at the next rest (after a
game: when it closes), after the file is hashed again and the latest manifest still names it. A failure or refusal is
only logged and the player goes on; the next start of the launcher tries again. The restart does not wait for an open
settings panel.

### Feed

The feed is the releases of a public GitHub repository which holds only the launcher (`GithubSource`; the files of
`OutputDirectory` are the assets of a release which is not a pre-release). The manifest names it as
`https://github.com/<owner>/<repository>/`; `github.com` is one of the allowed hosts. Velopack reads the releases
from `api.github.com` and follows the downloads to the hosts of GitHub (`objects.githubusercontent.com`,
`release-assets.githubusercontent.com`) with its own HTTP client. Those hosts are not listed in the launcher and
need not be: nothing which arrives is used before it matched the signed manifest. Without an account GitHub allows
60 requests per hour and address; the launcher only asks when the manifest names a newer version: for an optional
update once per start, and again after each request of the player which ended its download, and at each press of the
button. Another https address is read as a folder of files.

### What is accepted

1. "Actualizar launcher" gets the manifest again; the silent update uses the one which the launcher just verified.
   The updater of its `launcher.feed` only sees the release with the version of the `launcher` block.
2. `LauncherUpdateGate` applies an offer only with exactly the version and the full package SHA-256 of that block,
   which a key with the `launcher` role signed (ADR-L010). Without a block, when the feed lacks the version, with
   another hash, or for a version which is not newer, nothing happens.
3. The downloaded file is hashed again before Velopack uses anything of it. With pinned publishers, the launcher
   program and the `Update.exe` inside the package also need their Authenticode signature (without a certificate no
   publisher is pinned). Only then the launcher ends, is replaced and starts again with the same arguments.

Every refusal is written to the log; after "Actualizar launcher" the player is also told. Velopack never applies a package on its own
(`SetAutoApplyOnStartup(false)`). The signature check covers those two programs; the libraries of the package are
covered by the hash of the manifest only.

### Install and uninstall

The installer works per user, without administrator rights, into `%LOCALAPPDATA%\MuDynastyLauncher`, and makes
shortcuts on the desktop and in the start menu; uninstalling removes them. Uninstalling asks whether
`%LOCALAPPDATA%\MU Dynasty` (game, state, cache, logs) goes too. The default is no, also when nobody answers within
20 seconds (Velopack ends the hook after 30). A game folder chosen elsewhere and `%APPDATA%\MuMain` are never
removed, and links are removed without their targets.

### Signing

Without a certificate nothing is signed. With one, `-SignParameters` passes parameters of `signtool.exe` to `vpk`,
which signs the programs, `Update.exe` and the installer; the publisher then has to be pinned in
`LauncherCoreOptions.PinnedPublishers`, and the client files have to be signed too.

### Try it on one computer

A Debug package (`-Configuration Debug`) is a separate application (`MuDynastyLauncherDev`, data in
`MU Dynasty Dev`) which accepts the developer server of "Composition" and `--dev-feed <folder>`, a folder written
by the script which replaces where the packages come from. What is accepted does not change. A Release build
refuses all three options and exits with 2.

```powershell
.\Launcher\packaging\Pack-Launcher.ps1 -Configuration Debug -Version 1.0.0 -OutputDirectory D:\tmp\feed
D:\tmp\feed\MuDynastyLauncherDev-win-Setup.exe
.\Launcher\packaging\Pack-Launcher.ps1 -Configuration Debug -Version 1.0.1 -OutputDirectory D:\tmp\feed
& "$env:LOCALAPPDATA\MuDynastyLauncherDev\current\MuDynasty.Launcher.App.exe" `
    --dev-server http://127.0.0.1:8080/ --dev-key <keyId>:<public key> --dev-feed D:\tmp\feed
```

The server has to serve a manifest which names 1.0.1 with its hash and a feed on `github.com`; with
`minLauncherVersion` 1.0.1 it shows the button, without it the launcher updates by itself.

`dotnet test Launcher/tests/MuDynasty.Launcher.App.Tests -c Release --filter "FullyQualifiedName~PackLauncherTests"`
packs two versions and updates from that folder (`[Explicit]`, about a minute).

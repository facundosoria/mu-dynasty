# Runbook: publishing a client version

`mud-publish` turns a build in `Client\versions\<BuildId>\` into the static site which launchers
download from: packs, signed manifests and cache rules. It never changes the build.

Run every command from the repository root. In the examples, `mud-publish` stands for:

```powershell
dotnet run --project Launcher/src/MuDynasty.Launcher.Publisher -c Release --
```

## Commands

| Command | Purpose |
| --- | --- |
| `keygen --out <file.p8> --key-id <id>` | Creates an Ed25519 key in an encrypted PKCS#8 file, and `<file>.pub`. |
| `keys --root-key <file> --root-key-id <id> --store <dist>` | Signs `publish/keys-input.json` with a root and writes `manifests/keys.json`. |
| `plan --source <build> --store <dist> --channel <c>` | Shows the executables which a publication would change. |
| `publish ...` | Packs, signs and writes a version into the site folder. |
| `verify --envelope <file or address>` | Reads a manifest as the launcher does. `--keys` defaults to `keys.json` beside it. |
| `audit --site <address or folder>` | Fails when the site holds a document which the release register does not know. |
| `deploy --store <dist> --project <name>` | Checks the folder and uploads it with `wrangler pages deploy`. |

Exit codes: `0` success, `1` wrong command line or setting, `2` version refused, `3` store or
deployment failure, `4` key, signature or verification failure.

## Once: keys

Five keys exist. No key ever goes into the repository.

| Key | Roles | Channels | Where it lives |
| --- | --- | --- | --- |
| `root-1`, `root-2` | sign `keys.json` | | Two encrypted USB drives (or paper) kept in different places, never on the publishing computer. |
| `pub-stable-<year>` | `client`, `integrity` | `stable` | Publishing computer. |
| `pub-test-<year>` | `client`, `integrity` | `test` | Publishing computer. |
| `exec-<year>` | `executables`, `launcher` | both | A separate encrypted USB drive, connected only while publishing. |

The step by step guide for the first time, in Spanish, is [puesta-en-marcha.md](puesta-en-marcha.md).

1. Create each key. The password is asked twice and needs at least 12 characters; use a different
   long password for each key. For automation only `keygen` also reads `MUD_KEY_PASSWORD`.

   ```powershell
   mud-publish keygen --out E:\keys\exec-2026.p8 --key-id exec-2026
   ```

   `packaging/New-ProductionKeys.ps1` runs it for the five keys, keeps them on separate drives and does step 2.

2. Fill in the public keys with `packaging/Set-ProductionValues.ps1` and commit the result. It writes the
   roots into `publish/roots.json` and into the launcher (`Core/Security/ProductionKeys.cs`), the publishing keys
   into `publish/keys-input.json`, and the Pages project and releases repository into the launcher. The values which
   are still missing are marked `MU_SETUP`; until then `mud-publish`, `Pack-Launcher.ps1` and a Release launcher
   refuse to work.

3. Check the dates of `publish/keys-input.json` (its form is that of `keys-input.example.json`) and sign it with one
   root:

   ```powershell
   mud-publish keys --root-key F:\root-1.p8 --root-key-id root-1 --store Launcher/dist
   ```

   Every change needs a higher `version`. The command refuses a lower one, refuses to forget a
   revocation and refuses to lower a minimum sequence. Sign a new document before it expires and
   before a key expires (the publisher warns 30 days ahead).

Back up every key file with its password stored somewhere else.

## Once: Cloudflare Pages

Create a free Cloudflare account (no payment card) with two-factor sign in, install wrangler
(`npm install -g wrangler`), run `wrangler login` and create the project
(`wrangler pages project create mu-dynasty --production-branch main`). Wrangler keeps its own sign
in; the publisher handles no credential.

## Publishing a version

1. Commit everything, tag the commit and build the player preset in Release:

   ```powershell
   git tag -a client-v1.0.3 -m "client 1.0.3"
   ```

   An annotated tag is enough. Signing it (`-s` instead of `-a`) is optional and needs a GPG key set up in git.

   Build with the `windows-x64` preset through `scripts/client/Build-Client.ps1`.

2. Publish to `test` first. Both passwords are asked, the changed executables are listed, and the
   version has to be typed again.

   ```powershell
   mud-publish publish --source Client\versions\<BuildId> --store Launcher/dist --channel test --version 1.0.3 --key D:\keys\pub-test-2026.p8 --key-id pub-test-2026 --exec-key E:\keys\exec-2026.p8 --exec-key-id exec-2026 --server-host <host> --server-port 44405 --base-url https://<proyecto-cdn>.pages.dev/packs/
   ```

3. Deploy, then check what is served:

   ```powershell
   mud-publish deploy --store Launcher/dist --project mu-dynasty
   mud-publish audit --site https://<proyecto-cdn>.pages.dev/
   ```

4. After testing, publish the same build to `stable` with `--channel stable` and the stable key, deploy
   and audit again.
5. Commit `Launcher/publish/releases/*.log`. The register is public on purpose: a signed document
   which it does not list means that a key was stolen.

`--dry-run` does everything, including both signatures, and writes nothing.

A `windows-x64-mueditor` build, a dirty tree or a missing tag can only be tried with
`--channel test --allow-test-build`. A client with the control socket is refused in every channel.

Optional settings: `--expires-in-days` (default 90, at most 180), `--min-launcher-version`,
`--protocol-version`, and `--launcher-version` with `--launcher-feed` and
`--launcher-package-sha256`. Whatever is omitted of the last five is taken from the published manifest.

A manifest expires. When no new version appeared for about 60 days, publish the current build again:
unchanged files are not uploaded.

## The complete ZIP (MEGA)

1. Publish with `--full-package D:\out\mu-dynasty-1.0.3.zip`. The size and SHA-256 are printed and
   written to `publish-report.json` beside the ZIP.
2. Upload the ZIP to MEGA by hand.
3. Publish the same version again with `--full-package-file D:\out\mu-dynasty-1.0.3.zip` and
   `--full-package-url <MEGA link>`. The publisher checks that the ZIP holds exactly these files.
   A publication without these two options removes the `fullPackage` block.

## The site folder

`Launcher/dist` is the whole site: Pages serves what the folder holds and nothing else. It is ignored
by git; keep it and back it up.

- A pack stays while the current or the previous manifest of a channel names it. Deploy after each
  publication: two publications without a deployment can remove packs which the served manifest uses.
- Files which did not change keep their old pack. When less than 60 % of the live pack bytes are used,
  everything is packed again; players download nothing because of it.
- `deploy` only accepts the layout of the site: `_headers`, `404.html`, `manifests/keys.json`, the
  channel manifests with their history, and `packs/<sha256>`. Anything else, such as `_worker.js`,
  `_redirects` or `functions/`, stops it, as do changed cache rules. Only the cache which wrangler
  keeps in `.wrangler/` and `node_modules/.cache/` is ignored with a warning.
- If the folder is lost, sign the keys again (with a higher version) and publish **both** channels
  before deploying. The sequences continue from the release register.

## When a publication stops half way

A publication which fails before it is registered (a refused file, a signing error, a full disk) removes
the packs which it added. Run the same command again. Packs are named by their hash and written through a temporary file, the
current manifest is written last, and nothing reaches the players until `deploy`. The register may
keep a line for a manifest which was never deployed; that is harmless, and the next publication gets a
higher sequence. A failed `deploy` can be repeated too.

## What the gate checks

1. `build.json`: preset `windows-x64`, configuration `Release`, `sourceDirty: false`, and the tag
   `client-v<version>` on `sourceCommit` (looked up in `--repository`, by default the current folder).
2. No published program contains `MU_CONTROL_SOCKET`, as bytes or UTF-16. This is the environment
   variable from which the control socket reads its path (`ControlServer.h`). It sits inside
   `#if MU_ENABLE_CONTROL_SOCKET`, its only user (`ControlServer.cpp`) is not compiled otherwise, and
   the client test `control_socket_leak` guards that exclusion. If the client ever renames the
   variable, change `ControlSocketScanner` at the same time.
3. Every file matches `include` or `exclude` of `publish/publish-rules.json`; anything else stops the
   publication, so a new file always needs a decision.
4. Authenticode is required only when `authenticode.publishers` of the rules names a publisher.
   `--allow-unsigned-executables` skips it on `test` and is written in the register.

## Rules and critical files

Programs and the other files which Windows runs, installs or opens are always `executable`, and
scripts are always `critical`, whatever the rules say; `CodeExtensions` of Core lists both (see
ADR-L014). A pinned Authenticode publisher applies to every `executable` file.

`critical` files are hashed by the launcher on every start, so they are limited to 64 MB (a warning).
The rules were measured on the build `20260820-190325-bladerhythm-cb677fe510`:

| Group | Content |
| --- | --- |
| `Data/Local/**/*.bmd` | Item, skill, monster and map tables, in every language. |
| `Data/Item/**/*.bmd`, `Data/Player/**/*.bmd` | Item and character models with their animations. |
| `Data/World*/*.att`, `Data/gate.bmd` | Walkable terrain and gates. |
| `shaders/**`, `Data/Shaders/**` | Shaders, which could make walls transparent. |
| JSON of the game data folders | Tables of newer clients. JSON of the interface is not included. |
| `Data/UI/**/*.js`, `*.html` | Code of the web interface. |

That build gives 15 937 published files, 855 MB, 406 MB of packs in 17 packs, and 61.2 million bytes
of critical files. Textures, monster models, sounds and music are `data`.

## Size limits of the manifest

Launchers accept envelopes of at most 16 MiB and manifests of at most 30 000 files. The build above
produces 8.06 million bytes, 48 % of the envelope limit, with 15 937 files, 53 % of the file limit;
the manifest is written without indentation. At the same size per file the file limit is reached
first, with about 14 000 more files.

The publisher refuses a version over either limit (exit code `2` for the envelope, `4` for the number
of files, which the manifest schema checks), and the limit of the launcher has to be raised first. It
warns from 75 % of the envelope limit on; the number of files has no warning.

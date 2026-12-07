# Runbook: incidents

Commands and key locations are described in [runbook-publicar.md](runbook-publicar.md). In the
examples, `mud-publish` stands for
`dotnet run --project Launcher/src/MuDynasty.Launcher.Publisher -c Release --`.

Rehearse the first case before the first public release, and after changing the keys or the publisher:

```powershell
dotnet test Launcher/tests/MuDynasty.Launcher.Publisher.Tests -c Release --filter "Name=RevokingAStolenKeyAsync"
```

It runs the whole recovery with test keys against a local fake CDN.

## How an incident shows

- `mud-publish audit` reports a document which is not in the register: someone else signed it.
- The register in the repository has lines which you did not write, or its chain is broken.
- A key file, a USB drive, the publishing computer or an account is lost or was used by someone else.
- Players report a program or an installer which you did not publish.

Run the audit at least once a week and after every deployment.

## A publishing key was stolen or leaked

`pub-<channel>` or `exec`. Do these in order, on a computer which you trust.

1. **Revoke it with a root.** In `publish/keys-input.json`: raise `version`, remove the key from
   `keys`, add its id to `revoked`, and raise `minimumManifestSequence` of every channel it could sign
   to one more than the highest sequence in the register **or** seen on the site, whichever is larger.
   This cuts every manifest signed so far.
2. **Create a new key** with a new id (`mud-publish keygen`), add its public key to the same file and
   sign it:

   ```powershell
   mud-publish keys --root-key F:\root-1.p8 --root-key-id root-1 --store Launcher/dist
   ```

3. **Publish the current version again** in every affected channel with the new key. The old manifest
   is no longer accepted, so add `--discard-previous`:

   ```powershell
   mud-publish publish <the usual options> --discard-previous
   mud-publish deploy --store Launcher/dist --project mu-dynasty
   ```

4. **Compare the register with the site:** `mud-publish audit --site https://<proyecto-cdn>.pages.dev/`.
   Remove from the site folder any unknown file and deploy again.
5. Commit the registers and tell the players on Discord.

Launchers recover on their next start. Nobody has to reinstall.

If the publishing computer was taken **while the executables drive was connected**, treat both keys as
stolen and revoke both.

## The Cloudflare account was taken

1. Change the password, end all sessions, revoke every API token and the wrangler sign in, and check
   the two-factor devices.
2. Run the audit. Deploy the site folder again: it replaces whatever was uploaded.
3. Check the other projects and the settings of the account.

Launchers refuse anything which is not signed, so the damage is availability. If Cloudflare cannot be
recovered, put another host in `--base-url`; the launcher accepts only the hosts built into it, so a
new host needs a launcher release.

## The GitHub account of the launcher releases was taken

Secure the account (password, sessions, tokens, two-factor devices), delete releases which you did not
make and check the repository history. A launcher only installs the package whose hash the signed
manifest names.

## A root key was lost or stolen

- **One root lost:** sign documents with the other one. At the next launcher release replace the lost
  root.
- **One root stolen:** release a launcher without that root as soon as possible, signed through the
  normal manifest, and replace both the publishing keys.
- **Both roots lost or stolen:** a launcher with new roots has to be released and the players have to
  reinstall it from the official page. This is why the two copies live in different places.

## A version with a serious error was published

Publish the previous build again with a new tag or the old version number. The sequence always grows:
going back means publishing the old files as a newer manifest. Then deploy and audit.

## A code signing certificate is compromised

Only when Authenticode is in use. Ask the authority to revoke it, remove the publisher from
`publish-rules.json` or replace it, publish again, and release a launcher which pins the new publisher.

## A fake launcher or download page appears

Warn on Discord and the website with the official address and the SHA-256 of the real installer,
report the page to its host, and submit the file to Microsoft for analysis.

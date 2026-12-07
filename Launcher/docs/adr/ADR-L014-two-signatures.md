# ADR-L014: Two signatures for everything which runs

## Context

Code signing certificates cost money which the project does not spend. A single signing key would let
whoever takes the publishing computer run code on every player computer.

## Decision

- The valid signatures of a manifest must together cover the `client` and `executables` roles, plus
  `integrity` and `launcher` for those blocks.
- No key may hold both `client` and `executables`, so two different keys always sign. The
  `executables` key stays on an encrypted drive which is only connected to publish.
- Programs and files which Windows runs, installs or opens by themselves (`.exe`, `.dll`, `.sys`,
  `.asi`, `.ocx`, `.cpl`, `.scr`, `.com`, `.pif`, `.bat`, `.cmd`, `.ps1`, `.psm1`, `.msi`, `.msp`,
  `.msc`, `.jar`, `.lnk`, `.url`, `.scf`, `.appref-ms`, `.application`, `.reg`, `.inf`, `.chm`) must
  have the kind `executable`.
- Scripts (`.js`, `.jse`, `.vbs`, `.vbe`, `.wsf`, `.wsh`, `.hta`) must not have the kind `data`;
  `critical` is enough. The web interface of the client ships JavaScript which cannot carry an
  Authenticode signature, and critical files are hashed on every quick scan.
- Both lists live in `CodeExtensions` of Core, for the reader and the publisher.
- Authenticode is optional: while no publisher is pinned, it is not required. Once a certificate
  exists, pinning its publisher makes it mandatory.

## Consequences

- Taking the publishing computer without the second drive is not enough to change an executable or the
  launcher.
- This is weaker than a certificate kept in a hardware module: a computer which is compromised while
  the drive is connected exposes both keys.
- A critical script is not hashed again right before launching, as an executable is.
- Windows SmartScreen warns about the unsigned installer.

## Status

Accepted. Replaces the former requirement of Authenticode in addition to the manifest hash.

# ADR-L016: Per-user install folder DLL planting is a residual risk

## Context

The launcher is installed by Velopack in a per-user folder (`%LocalAppData%\...\current`) as a
self-contained .NET folder (ADR-L015). Anyone who can write to that folder already runs as the
player, which is the same as editing the launcher itself, outside the threat model (`plan.md` §6.4,
`seguridad.md` §3). Attack test A21 still showed Windows libraries (`version`, `dwmapi`, `d3d9`,
`winmm`, `dxgi`) being loaded from that folder when a copy is planted there.

The .NET host loads `hostfxr`, `hostpolicy` and `coreclr` from the application folder before `Main`
runs, so nothing in `Program.Main` can protect those loads. The native WPF libraries
(`PresentationNative_cor3`, `wpfgfx_cor3`, `D3DCompiler_47_cor3`) are loaded by full path, and the
loader resolves their static imports from their own folder first.

## Decision

- `Program.Main` restricts the default library search path to `LOAD_LIBRARY_SEARCH_SYSTEM32` only,
  without `LOAD_LIBRARY_SEARCH_APPLICATION_DIR`. Libraries loaded later without a path, and the
  imports resolved through the default search, come from System32.
- No list of exceptions and no preloading: the remaining exposure is accepted and documented.
- Attack test A21 checks that the five libraries named above are not loaded from the launcher folder;
  the static imports of the native WPF libraries are kept as a `KnownRisk` test that documents the
  behavior and does not fail the suite.

## Consequences

- Measured on the self-contained package (attack test validation, 2026-11-30): libraries loaded from
  the launcher folder went from 9 to 4. The four left are `dwrite`, `uxtheme`, `wtsapi32` and
  `WindowsCodecs`, static imports of the native WPF libraries in the same folder.
- Closing those four would need preloading them by full System32 path before WPF starts, which
  depends on loader details that can change with each .NET version; not done.
- The case of an installer run from a shared folder such as Downloads belongs to the Velopack
  `Setup.exe` and is checked separately (Process Monitor, W10).

## Status

Accepted. Residual risk.
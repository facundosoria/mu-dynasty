# ADR-L001: WPF on .NET 10 with Velopack

## Context

The launcher needs a shaped window with per pixel transparency, an installer and self-updates.
The server of the project is written in .NET.

## Decision

The launcher is a WPF application on .NET 10, installed and updated with Velopack.

## Consequences

- Shaped, transparent windows are available, and the team uses one language for server and launcher.
- A self-contained download costs about 30 MB.

## Status

Accepted (decided by the user).

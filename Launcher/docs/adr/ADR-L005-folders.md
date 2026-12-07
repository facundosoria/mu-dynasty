# ADR-L005: Installation folders

## Context

The launcher, the game, its state and its cache need a place which a user may write without
elevation.

## Decision

Velopack keeps the launcher in its own folder. Game, state and cache live together in
`%LOCALAPPDATA%\MU Dynasty`.

## Consequences

- Removing the launcher does not delete the game without asking.
- Files move between cache and game folder with atomic renames, because they share a volume.

## Status

Accepted (provisional until the user confirms L1–L11).

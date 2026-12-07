# ADR-L011: Fixed user folder of the client

## Context

The client keeps its settings in a folder below `%APPDATA%\MuMain`.

## Decision

The publisher sets `[Client] Name` so that the folder name is fixed, and the manifest repeats it.

## Consequences

- The launcher and a game started by hand use the same `config.ini`.
- MuMain does not change.

## Status

Accepted (provisional until the user confirms L1–L11).

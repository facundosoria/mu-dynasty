# ADR-L010: Launcher updates only as the manifest names them

## Context

The update feed of the launcher is hosted in a public GitHub repository. Its credentials could be
stolen.

## Decision

A launcher update is applied only if its version and package hash match the `launcher` block of a
signed manifest, whose signers include a key with the `launcher` role.

## Consequences

- Stolen hosting credentials are not enough to distribute a launcher.

## Status

Accepted (provisional until the user confirms L1–L11).

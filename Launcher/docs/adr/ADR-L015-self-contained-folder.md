# ADR-L015: Self-contained folder, no remote HTML

## Context

A self-extracting single file unpacks libraries into a temporary folder where another process can
replace them, and libraries can be planted next to an executable.

## Decision

The launcher ships as a self-contained folder, restricts the library search path with
`SetDefaultDllDirectories`, and shows no remote HTML.

## Consequences

- No extraction to `%TEMP%` and no web view.
- Remote texts are shown as plain text with a length limit.

## Status

Accepted.

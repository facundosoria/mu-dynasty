# ADR-L008: NUnit, Moq, a fake CDN and committed vectors

## Context

Network failures are the normal case of an updater, and tests must not need the internet.

## Decision

Tests use NUnit and Moq like OpenMU, a fake HTTP server based on Kestrel, and signed vectors which
are committed to the repository.

## Consequences

- Cuts, unsatisfiable ranges, ignored ranges and slow servers are really tested.
- A contract change shows up as a change of the vectors.
- `JsonSchema.Net` stays at 8.0.5, its last MIT licensed release.

## Status

Accepted (provisional until the user confirms L1–L11).

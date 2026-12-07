# ADR-L007: Contract first, texts in the application

## Context

Several units of work are built in parallel.

## Decision

All public interfaces of Core are written first. Core returns states and codes; the application
translates them with resource files.

## Consequences

- Units work in parallel without touching the same files.
- Player texts live in one place.

## Status

Accepted (provisional until the user confirms L1–L11).

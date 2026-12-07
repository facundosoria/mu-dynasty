# ADR-L012: Publication gate

## Context

Development builds of the client contain an editor and a control interface.

## Decision

Only a `windows-x64`, `Release` build from a clean tree, without the control socket, is published.

## Consequences

- A public client never carries the editor or the control interface.

## Status

Accepted (provisional until the user confirms L1–L11).

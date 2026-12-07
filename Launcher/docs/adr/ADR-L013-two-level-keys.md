# ADR-L013: Two levels of keys

## Context

With a single compiled key ring, replacing a stolen key needs a new launcher, which would be
distributed with a manifest signed by the stolen key.

## Decision

- Only offline root keys are compiled into the launcher (`root-1`, `root-2`).
- A keys document, signed by a root with the domain `mu-dynasty/keys/v1`, lists the publishing keys
  with their channels, roles and expiration, the revoked key ids and the lowest accepted manifest
  sequence per channel.
- The launcher only accepts a keys version which is not lower than the one it saw.

## Consequences

- A stolen publishing key is revoked without reinstalling anything.
- Losing both roots requires a new launcher, so each root has its own copy in its own place.

## Status

Accepted.

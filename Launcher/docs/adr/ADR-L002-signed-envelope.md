# ADR-L002: Signed envelope with the exact manifest bytes

## Context

The manifest decides what runs on the computer of a player, and it travels over hosts which may be
compromised.

## Decision

A manifest is published as an envelope with the exact payload bytes and their Ed25519 signatures. The
signed message is the domain `mu-dynasty/manifest/v1` followed by a zero byte and the payload.
Signatures name their key by id. An envelope has at most 16 MiB and a manifest at most 30 000 files.

## Consequences

- No JSON canonicalization is needed; the web and the CDN only serve bytes.
- A file takes about 520 bytes of the envelope, so both size limits are reached at about the same
  number of files, roughly twice the present client. The former limit of 8 MiB left no room: the
  client already needed 96 % of it. A larger client needs a smaller manifest schema or a new limit,
  and launchers in use only accept a larger one after they updated.
- A signature of one kind of document is never valid for another.
- Which keys count is decided by [ADR-L013](ADR-L013-two-level-keys.md), which replaces the former
  need for a new launcher release to rotate a key, and [ADR-L014](ADR-L014-two-signatures.md).

## Status

Accepted (decided by the user).

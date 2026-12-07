# ADR-L006: Ed25519 with BouncyCastle

## Context

.NET 10 has no Ed25519 of its own.

## Decision

Signatures are verified with `BouncyCastle.Cryptography` (managed, MIT) behind `ISignatureVerifier`.

## Consequences

- No native binary has to be signed or loaded.
- If .NET adds Ed25519, one class changes.
- The verifier is tested with the vectors of RFC 8032.

## Status

Accepted (provisional until the user confirms L1–L11).

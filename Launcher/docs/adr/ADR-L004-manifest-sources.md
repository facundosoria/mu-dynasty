# ADR-L004: Static CDN first, web as a mirror

## Context

The first stage of the web site only exists inside the browser, so the launcher cannot ask it.

## Decision

The launcher reads the manifest from the static site (Cloudflare Pages) first and from the web as a
mirror.

## Consequences

- Playing does not depend on the web site.
- Neither host signs anything; a compromised host can only withhold or serve old documents, which the
  sequence numbers reject.

## Status

Accepted (provisional until the user confirms L1–L11).

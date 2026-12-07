# ADR-L003: Files stored in immutable packs

## Context

The project does not spend money. The free plan of Cloudflare Pages allows 20 000 files per site and
25 MiB per file, and the client has about 16 000 files. Updates must still be per file.

## Decision

- Files are grouped into packs of at most 24 MiB. Each file is stored on its own, as zstd or as is,
  and a pack is the concatenation of these stored objects.
- The manifest lists the packs and, for each file, its pack, offset, stored size, stored hash and
  encoding. A pack URL is a base URL followed by the SHA-256 of the pack.
- Files with identical contents may name exactly the same range. Ranges which overlap in any other
  way are rejected.
- Packs are immutable and cached for a year. A file which did not change keeps pointing to its old
  pack. The publisher repacks everything when less than 60 % of the live pack bytes are in use.
- The launcher downloads ranges, joins neighbouring ones, and takes the whole pack when a server
  ignores the range.

## Consequences

- Every download is verified twice: the stored bytes before decompression and the file afterwards.
- Repacking changes no file hash, so players download nothing again because of it.
- A file larger than 24 MiB after compression cannot be published.
- Cloudflare could consider heavy traffic a misuse; more mirrors can be added to `baseUrls`.

## Status

Accepted (provisional until the user confirms L1–L11). Replaces the former one object per file.

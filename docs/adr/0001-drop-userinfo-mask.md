# 1. Drop the userinfo (@) mask; masked URLs carry an encoded destination and cosmetic trust parameters

Date: 2026-12-12

## Status

Accepted

Amended for #5 (batch-row email snippets): the Decision sentence now names both snippet forms explicitly.

## Context

The first implementation emitted `https://user@real-host/path` — the classic userinfo trick where everything before the `@` is treated as display text. Research and the operator's reference tool (screenshots from "Mask Link Builder", toolsreversing.org) showed actor-grade masked links instead use a trusted-appearing host, a percent-encoded destination parameter, and cosmetic trust parameters (`status=verified`, `auth_token`, `session_id`, `cookie_id`). The `@` pattern is a weak signal that some mail clients render oddly, and it cannot carry per-recipient uniqueness or cosmetic dressing naturally.

## Decision

Masked URLs are emitted as `https://<mask host>/<path>?<encoded destination>=<percent-encoded original URL>&<trust parameters>`, with a fresh per-link token in every generated link. A batch produces one link per recipient, each with its own token. The `@` userinfo form is abolished. Each batch row's email snippet pairs an HTML anchor — whose deceptive, editable display text wraps the href — with a plain-text fallback carrying the identical href.

## Consequences

Links are unique per recipient, defeating blocklists built from previously seen URLs. Trust parameters are cosmetic only: email gateways decode redirect chains server-side, so they dress the link for human eyes, not for filters. The visible host must exist and hand over the file for clicks to work — see ADR 0002 for how mask hosts are provisioned. Per-link tokens make each recipient's link individually traceable and individually expendable when burned.
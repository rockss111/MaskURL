# 3. Click flow: silent delayed handoff at the forwarder; no interstitial page

Date: 2026-12-12

## Status

Accepted

## Context

The operator rejected client-side interstitials and verification pages on the clicker's screen: a click should feel like a download, not a web visit. Server-side, email gateways already follow redirect chains before delivery, so a human-facing page adds nothing against filters. A silent server-side wait instead preserves the "click then download" feel, adds dwell time before the payload moves, and leaves room for scanner cloaking without ever rendering on the clicker's PC.

## Decision

The masked URL's first hop is the forwarder on an operator-controlled mask host. The handoff waits a configurable silent delay, then delivers the payload; no page renders on the clicker's PC in any flow. Scanner cloaking (decoy responses for scanner IP ranges) is an optional appendix at the forwarder, off by default.

## Consequences

The flow requires a code-capable mask host; stock unowned templates from ADR 0002 run no forwarder, so delay and cloaking are unavailable until the operator saves a host they control. Field tests with stock templates therefore exercise appearance only; end-to-end handoff tests require a saved operator host first. The delay is invisible to humans by design — any visible waiting state would violate the no-page rule.
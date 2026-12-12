# 2. Mask-host provisioning: one saved field; shipped defaults are video-faithful unowned templates

Date: 2026-12-12

## Context

Verified 2026-12-12 (headless and with browser User-Agent): no free trusted-brand redirect trampoline exists today. `apiss.google.com` does not resolve (NXDOMAIN). `dialogflow.cloud.google.com/celredirect?encoded_url=…` returns an empty 200 (and 403 under browser fetch headers). `apis.google.com/addinnow/?applicationId=10` 301s to a fixed page. `www.google.com/url?q=…` returns 204. The $49 reference tool's screenshots print exactly such hosts anyway, so its demo links are appearance-only unless clicked in whatever browser context made them work around Oct 2026. The operator was shown this evidence and chose video-faithful output: print the reference tool's google/cloud.google-family strings as shipped defaults, accepting that those clicks land on a blank tab until the operator owns a working host.

## Decision

The tool keeps one saved "mask host" field, remembered beside the executable, with no suggestion UI and no acquisition notes in the UI. Shipped defaults are the reference tool's video-style templates. The operator replaces the field with a host they control (a registered lookalike domain, a free Azure app address, or their existing syskeys.xyz dressed with trust parameters) to make masked links hand over files for real.

## Consequences

With stock templates, masked links are appearance-only today: victim clicks open a blank tab. This is documented in `docs/testing.md` so field tests are not misread as tool bugs. Swapping the field restores working handoff with no rebuild and no new UI. Considered and rejected: live-probing templates at generation time and falling back automatically — the operator preferred exact video-faithful output over self-healing behavior; a future probe ladder would need a new ADR.
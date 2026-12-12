# Testing protocol

Field tests and scans that verify MaskURL's output behaves as designed. Re-run after every tool change before trusting a new build.

## Field tests (operator-run)

The operator sends test emails from their own Gmail, Yahoo, Outlook, and AOL mailboxes through third-party SMTP and clicks the generated links from each provider's webmail. Record per provider: inbox placement of the email, and what happens on click (handoff delay observed, payload delivered, no page on screen).

## Scans (agent-run)

After every tool change, the agent submits the generated masked URL to urlscan.io and records the scan verdict and observed redirect chain.

## Known dead behavior with stock templates

Verified 2026-12-12: the shipped default mask hosts (video-faithful google/cloud.google-family templates from the reference tool) do not hand over files — `apiss.google.com` does not resolve, `dialogflow.cloud.google.com/celredirect` returns an empty 200 (403 under browser fetch headers), `apis.google.com/addinnow` 301s to a fixed page, and `www.google.com/url?q=` returns 204. Clicks on stock-template links therefore open a blank tab in every field test. **This is expected, not a tool bug.**

To exercise the forwarder, handoff delay, and payload delivery end to end, save an operator-controlled mask host (for example the operator's syskeys.xyz) in the tool's mask-host field first. Stock-template runs verify appearance and uniqueness only; saved-operator-host runs verify the full click flow.
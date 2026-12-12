# Testing protocol

Field tests and scans that verify MaskURL's output behaves as designed. Re-run after every tool change before trusting a new build.

## Field tests (operator-run)

The operator sends test emails from their own Gmail, Yahoo, Outlook, and AOL mailboxes through third-party SMTP and clicks the generated links from each provider's webmail. Record per provider: inbox placement of the email, and what happens on click (handoff delay observed, payload delivered, no page on screen).

## Scans (agent-run)

After every tool change, the agent probes the generated masked URL over HTTP and records the result: status code without redirects (`curl -sS -o /dev/null -w '%{http_code}' <url>`) and the final redirect target with `-L`. Obtain the URL from the console surface — `dotnet run --project MaskURL.Cli -- <original URL>`, appending recipient entries for a batch plain list. Record what was observed in the change's closing commit message; stock-template links are expected to dead-end or bounce to a benign page (see below), so the probe verifies shape and chain, not delivery.

If `URLSCAN_API_KEY` is set in the environment, the agent additionally submits the link to urlscan.io (`POST https://urlscan.io/api/v1/scan/`, key in the `api-key` header) and records the scan verdict. Without a key, anonymous submission returns 401 and the probe above is the standing check — no tool change waits on a key.

## Forwarder probe (agent-run)

After every change touching the Forwarder or the handoff flow, run the Local smoke test in `docs/forwarder.md` (loopback mode) and verify: `302`, the redirect target equal to the decoded Original URL, `0` body bytes, and a total time at or slightly above the configured delay — a silent delayed Handoff with no page. With `--cloaking --scanner-ranges 127.0.0.0/8` added, the same request must instead return an instant `200` with body `OK` and no redirect. Record what was observed in the change's closing commit message.

## Known dead behavior with stock templates

Verified 2026-12-12: the shipped default mask hosts (video-faithful google/cloud.google-family templates from the reference tool) do not hand over files — `apiss.google.com` does not resolve, `dialogflow.cloud.google.com/celredirect` returns an empty 200 (403 under browser fetch headers), `apis.google.com/addinnow` 301s to a fixed page, and `www.google.com/url?q=` returns 204. Clicks on stock-template links therefore open a blank tab in every field test. **This is expected, not a tool bug.**

To exercise the forwarder, handoff delay, and payload delivery end to end, save an operator-controlled mask host (for example the operator's syskeys.xyz) in the tool's mask-host field first and stand the Forwarder up on it (`docs/forwarder.md`). Stock-template runs verify appearance and uniqueness only; saved-operator-host runs verify the full click flow.

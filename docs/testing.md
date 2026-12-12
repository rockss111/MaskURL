# Testing protocol

Field tests and scans that verify MaskURL's output behaves as designed. Re-run after every tool change before trusting a new build.

## Field tests (operator-run)

The operator sends test emails from their own Gmail, Yahoo, Outlook, and AOL mailboxes through third-party SMTP and clicks the generated links from each provider's webmail. Record per provider: inbox placement of the email, and what happens on click (handoff delay observed, payload delivered, no page on screen).

## Scans (agent-run)

After every tool change, the agent probes the generated masked URL over HTTP and records the result: status code without redirects (`curl -sS -o /dev/null -w '%{http_code}' <url>`) and the final redirect target with `-L`. Obtain the URL from the console surface — `dotnet run --project MaskURL.Cli -- <original URL>`, appending recipient entries for a batch plain list. Record what was observed in the change's closing commit message; stock-template links are expected to dead-end or bounce to a benign page (see below), so the probe verifies shape and chain, not delivery.

If `URLSCAN_API_KEY` is set in the environment, the agent additionally submits the link to urlscan.io (`POST https://urlscan.io/api/v1/scan/`, key in the `api-key` header) and records the scan verdict. Without a key, anonymous submission returns 401 and the probe above is the standing check — no tool change waits on a key.

## Forwarder probe (agent-run)

After every change touching the Forwarder or the handoff flow, run `tools/probe-forwarder.sh`. It starts the Forwarder on loopback and asserts the expectations documented in `docs/forwarder.md` — silent delayed Handoff with no body, instant decoy for in-range scanners with the dwell reserved for clickers, clean SIGINT/SIGTERM shutdown including in-flight drain — printing PASS/FAIL per check and exiting non-zero if any fails. Record the probe's summary in the change's closing commit message.

## Packaged-exe smoke (clean machine)

The shipped artifact is a single-file self-contained Windows executable: one `MaskURL.exe`, built with `tools/publish-windows.sh <output-dir>`, that runs on any x64 Windows PC with no .NET runtime installed and nothing else beside it. CI produces the exe on every push to `main` and every pull request, and smokes it automatically: a fresh `windows-latest` runner — which did not build the artifact — downloads only the exe, copies it alone into a new directory, launches it, and fails the run if the process does not stay alive (a startup crash, e.g. bad XAML, exits immediately). The smoke has no runtime-install step; note that `windows-latest` ships with .NET preinstalled, so what it proves is that the exe launches standalone with nothing else beside it — the self-contained bundle is what makes a truly runtime-free PC work, and the operator check below is the definitive confirmation.

Operator confirmation on a truly clean PC remains the human check: copy `MaskURL.exe` to a Windows machine with no .NET installed, run it, and confirm the window opens and a Masked URL generates. Record the smoke result (CI run link plus any operator confirmation) in the closing commit message and on the packaging ticket.

## Known dead behavior with stock templates

Verified 2026-12-12: the shipped default mask hosts (video-faithful google/cloud.google-family templates from the reference tool) do not hand over files — `apiss.google.com` does not resolve, `dialogflow.cloud.google.com/celredirect` returns an empty 200 (403 under browser fetch headers), `apis.google.com/addinnow` 301s to a fixed page, and `www.google.com/url?q=` returns 204. Clicks on stock-template links therefore open a blank tab in every field test. **This is expected, not a tool bug.**

To exercise the forwarder, handoff delay, and payload delivery end to end, save an operator-controlled mask host (for example the operator's syskeys.xyz) in the tool's mask-host field first and stand the Forwarder up on it (`docs/forwarder.md`). Stock-template runs verify appearance and uniqueness only; saved-operator-host runs verify the full click flow.

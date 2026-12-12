# Reference Forwarder — deployment notes

The Forwarder is the reference server the operator deploys on a **controlled mask host** so masked links actually hand over (ADR 0003). It decodes the Encoded destination, waits the configured delay **silently**, then delivers the Payload with a bare redirect — no HTML page renders on the clicker's PC at any point in the flow.

It only works on a mask host you control. Stock template mask hosts (ADR 0002) run no Forwarder, so their clicks dead-end; save your own Mask host in the tool first (see the README).

## Run it

The Forwarder is `MaskURL.Forwarder`, a platform-neutral .NET 8 console app:

```
dotnet run --project MaskURL.Forwarder -- --port 8080 --delay-seconds 30
```

| Option | Meaning | Default |
| --- | --- | --- |
| `--port <n>` | Port to listen on | `8080` |
| `--delay-seconds <n>` | Silent dwell before the Handoff; `0` delivers immediately | `30` |
| `--cloaking` | Serve decoy responses to scanner ranges — **off by default** | off |
| `--scanner-ranges <csv>` | Comma-separated bare IPs or CIDR ranges (IPv4/IPv6), e.g. `203.0.113.0/24,198.51.100.7` | none |
| `--trust-forwarded-for` | Take the client IP from `X-Forwarded-For`; only enable behind your own reverse proxy | off |
| `--loopback` | Listen on localhost only; no admin rights or urlacl needed (local tests) | off |

The Forwarder logs one line per request (`client IP method target -> outcome`) and never renders a page: a Handoff is `302` with a `Location` and zero body bytes; a cloaked decoy is an instant `200` with a short plain-text body.

Note: the delay and cloaking values saved in the desktop tool's settings do not travel to the Forwarder — it runs on its own host, so set them here with these flags.

### Binding the port

- **Windows, non-admin account**: `http://+:<port>/` needs a urlacl reservation:
  `netsh http add urlacl url=http://+:8080/ user=%USERNAME%`
  (run once, elevated). Or run the tool elevated, or use `--loopback` behind a proxy.
- **Linux**: ports below 1024 need root or `setcap`; otherwise bind a high port and let a reverse proxy front it (below).
- **systemd**: a unit with `Restart=always` is the usual standing setup; `systemctl stop` sends SIGTERM, which .NET handles natively (exit without waiting for in-flight handoffs). In an interactive terminal, Ctrl+C shuts down cleanly and first waits out any in-flight handoff — bounded by the configured delay. Note: when started in the background from a shell script, POSIX has the process ignore SIGINT — stop such a process with SIGTERM.

### TLS in front of it

Masked URLs are `https://`, so on a public mask host terminate TLS at a reverse proxy and forward to the Forwarder over plain HTTP:

```
# Caddyfile
mask.example.com {
    reverse_proxy 127.0.0.1:8080
}
```

With a proxy in front, enable `--trust-forwarded-for` so scanner-range matching sees real client IPs instead of the proxy's — only do this when the proxy is yours and overwrites `X-Forwarded-For`.

## Scanner cloaking (optional appendix)

Off by default; decide per campaign. When `--cloaking` is on, requests whose client IP falls inside any `--scanner-ranges` entry get an instant harmless decoy (`200 OK`); everyone else gets the silent delayed Handoff. The dwell is reserved for the clicker — scanners are never made to wait.

Pick ranges for the scanners you want to hide from (e.g. published crawler egress ranges). A malformed range fails at startup with a plain-language message; cloaking on with no ranges configured only warns, because a misconfigured cloak must never break a click.

## Security notes

- The Forwarder **accepts any `encoded_url`/`url` destination by design** (open-redirect behavior): keep it on the mask host, reachable only where your masked links point; restrict it further at the firewall if the host serves anything else.
- Only absolute `http(s)` destinations are accepted; control characters in the decoded destination are rejected so a crafted parameter cannot inject response headers.
- The delay is invisible to humans by design — any visible waiting state would violate the no-page rule (ADR 0003).

## Local smoke test

From a repo checkout, `tools/probe-forwarder.sh` asserts all of this automatically — including shutdown behavior — and exits non-zero if any check fails.

For a deployment you reach over the network, probe it directly:

```
curl -sS -o /dev/null -w '%{http_code} %{redirect_url} %{size_download} %{time_total}\n' \
  'https://<mask-host>/deadbeef?encoded_url=https%3A%2F%2Ffiles.example.org%2Finvoice_439.exe&status=verified'
```

Expected: `302 https://files.example.org/invoice_439.exe 0 ~<delay>` — delayed, redirected, no body. With cloaking on and your client IP inside `--scanner-ranges`, the same request returns an instant `200` with body `OK` and no redirect. Field-test the full click flow (email → link → payload) only after saving an operator-controlled Mask host; stock-template runs verify appearance only (`docs/testing.md`).

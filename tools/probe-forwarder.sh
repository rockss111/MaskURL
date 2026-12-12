#!/usr/bin/env bash
# Live probe for the Forwarder — the protocol in docs/testing.md "Forwarder
# probe". Starts MaskURL.Forwarder on loopback and asserts the expectations
# documented in docs/forwarder.md:
#   - silent delayed Handoff: 302 to the decoded Original URL, no body
#   - cloaking (optional flag): instant decoy for scanner-range clients,
#     dwell reserved for everyone else
#   - clean shutdown: SIGINT drains in-flight handoffs then exits 0;
#     SIGTERM exits promptly
# Prints PASS/FAIL per check; exits non-zero if any check fails.
set -u

# set -m gives background jobs default signal dispositions: without it a
# non-interactive shell marks them SIGINT-ignoring (POSIX job control) and .NET
# honours an inherited SIG_IGN, so the Ctrl+C checks would prove nothing.
set -m

REPO_ROOT="$(cd "$(dirname "$0")/.." && pwd)"
DLL="$REPO_ROOT/MaskURL/MaskURL.Forwarder/bin/Release/net8.0/MaskURL.Forwarder.dll"
DEST='https://files.example.org/invoice_439.exe'
ENCODED_DEST='https%3A%2F%2Ffiles.example.org%2Finvoice_439.exe'

command -v curl >/dev/null 2>&1 || { echo "probe: curl not found" >&2; exit 2; }
command -v dotnet >/dev/null 2>&1 || { echo "probe: dotnet not found" >&2; exit 2; }
[ -f "$DLL" ] || { echo "probe: no Release build found; run dotnet build (MaskURL/) first" >&2; exit 2; }

FAILURES=0
pass() { printf 'PASS: %s\n' "$1"; }
fail() { printf 'FAIL: %s\n' "$1"; FAILURES=$((FAILURES + 1)); }
expect_eq() { # description expected actual
    if [ "$2" = "$3" ]; then pass "$1"; else fail "$1 (expected '$2', got '$3')"; fi
}
at_least() { awk -v a="$1" -v b="$2" 'BEGIN { exit !(a >= b - 0.05) }'; }
under()     { awk -v a="$1" -v b="$2" 'BEGIN { exit !(a < b) }'; }

SRV_PID=""
SRV_LOG="$(mktemp)"
CURL_OUT="$(mktemp)"
BODY_FILE="$(mktemp)"
cleanup() {
    [ -n "$SRV_PID" ] && kill "$SRV_PID" 2>/dev/null
    rm -f "$SRV_LOG" "$CURL_OUT" "$BODY_FILE"
}
trap cleanup EXIT

pick_port() {
    local p
    for p in $(seq 18400 18430); do
        timeout 0.3 bash -c "exec 3<>/dev/tcp/127.0.0.1/$p" 2>/dev/null || { printf '%s' "$p"; return 0; }
    done
    return 1
}

start_server() { # extra forwarder flags; sets PORT/SRV_PID; waits until the listener answers
    PORT="$(pick_port)" || { echo "probe: no free port in 18400-18430" >&2; exit 2; }
    dotnet "$DLL" --loopback --port "$PORT" "$@" >"$SRV_LOG" 2>&1 &
    SRV_PID=$!
    local i
    for i in $(seq 1 50); do
        # Any HTTP reply means up; without a destination parameter the handler answers 400 instantly.
        curl -s -o /dev/null "http://localhost:$PORT/" && return 0
        kill -0 "$SRV_PID" 2>/dev/null || { echo "probe: server died at startup:" >&2; cat "$SRV_LOG" >&2; exit 2; }
        sleep 0.1
    done
    echo "probe: server not ready in 5s" >&2; cat "$SRV_LOG" >&2; exit 2
}

probe_url() { # sets CODE/REDIR/SIZE/TIME; response body left in $BODY_FILE
    curl -sS -o "$BODY_FILE" \
        -w '%{http_code}|%{redirect_url}|%{size_download}|%{time_total}' \
        --max-time 15 "$1" >"$CURL_OUT"
    IFS='|' read -r CODE REDIR SIZE TIME <"$CURL_OUT"
}

wait_exit() { # $1 = deadline in 0.1s ticks; returns 0 once the process is gone
    local i
    for i in $(seq 1 "$1"); do
        kill -0 "$SRV_PID" 2>/dev/null || return 0
        sleep 0.1
    done
    return 1
}

# --- Scenario 1: default config — silent delayed Handoff, then SIGINT ---------
start_server --delay-seconds 2
probe_url "http://localhost:$PORT/deadbeef?encoded_url=$ENCODED_DEST&status=verified"
expect_eq "handoff responds 302" "302" "$CODE"
expect_eq "Location is the decoded Original URL" "$DEST" "$REDIR"
expect_eq "handoff carries no body" "0" "$SIZE"
if at_least "$TIME" 2; then pass "handoff waited the delay ($TIME s)"; else fail "handoff waited the delay (took $TIME s, configured 2)"; fi

kill -INT "$SRV_PID"
if wait_exit 60; then
    wait "$SRV_PID"; INT_CODE=$?
    expect_eq "SIGINT exits cleanly (code 0)" "0" "$INT_CODE"
else
    fail "SIGINT did not exit within 6s (still running)"; kill -9 "$SRV_PID" 2>/dev/null
fi

# --- Scenario 2: cloaking on, ranges cover the client — instant decoy ---------
start_server --delay-seconds 5 --cloaking --scanner-ranges "127.0.0.0/8,::1/128"
probe_url "http://localhost:$PORT/deadbeef?encoded_url=$ENCODED_DEST&status=verified"
expect_eq "in-range scanner gets 200" "200" "$CODE"
expect_eq "decoy body is OK" "OK" "$(cat "$BODY_FILE")"
expect_eq "decoy sets no redirect" "" "$REDIR"
if under "$TIME" 1; then pass "decoy is instant ($TIME s)"; else fail "decoy is instant (took $TIME s)"; fi

kill "$SRV_PID" # SIGTERM
if wait_exit 60; then pass "SIGTERM exits promptly"; else fail "SIGTERM did not exit within 6s (still running)"; kill -9 "$SRV_PID" 2>/dev/null; fi

# --- Scenario 3: cloaking on, client outside ranges — dwell reserved ----------
start_server --delay-seconds 3 --cloaking --scanner-ranges "203.0.113.0/24"
probe_url "http://localhost:$PORT/deadbeef?encoded_url=$ENCODED_DEST&status=verified"
expect_eq "out-of-range clicker gets 302" "302" "$CODE"
if at_least "$TIME" 3; then pass "dwell reserved for the clicker ($TIME s)"; else fail "dwell reserved for the clicker (took $TIME s, configured 3)"; fi

# SIGINT mid-delay: the in-flight handoff completes (drain), then clean exit.
curl -sS -o /dev/null -w '%{http_code}' --max-time 15 \
    "http://localhost:$PORT/deadbeef?encoded_url=$ENCODED_DEST&status=verified" >"$CURL_OUT" &
CURL_PID=$!
sleep 1
kill -INT "$SRV_PID"
wait "$CURL_PID"
expect_eq "in-flight handoff completes during shutdown" "302" "$(cat "$CURL_OUT")"
if wait_exit 60; then
    wait "$SRV_PID"; INT_CODE=$?
    expect_eq "shutdown after drain exits cleanly (code 0)" "0" "$INT_CODE"
else
    fail "shutdown after drain did not finish within 6s (still running)"; kill -9 "$SRV_PID" 2>/dev/null
fi

echo
if [ "$FAILURES" -eq 0 ]; then
    echo "probe: all checks passed"
    exit 0
fi
echo "probe: $FAILURES check(s) failed" >&2
exit 1

// Reference Forwarder host (ADR 0003): the thin deployment shell the operator runs
// on a controlled mask host. All click decisions live in MaskURL.Core's
// ForwarderHandler; this file only parses configuration, serves HTTP, and logs.
//
// Usage: MaskURL.Forwarder [options]   (see --help; deployment notes in docs/forwarder.md)
using System.Net;
using System.Text;
using MaskURL.Core;

int port = 8080;
int delaySeconds = 30;
bool cloaking = false;
bool trustForwardedFor = false;
bool loopback = false;
var scannerRanges = new List<string>();

for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--port":
            if (i + 1 >= args.Length || !int.TryParse(args[i + 1], out port) || port is < 1 or > 65535)
            { Fail("--port expects a number between 1 and 65535."); return 1; }
            i++;
            break;
        case "--delay-seconds":
            if (i + 1 >= args.Length || !int.TryParse(args[i + 1], out delaySeconds) || delaySeconds < 0)
            { Fail("--delay-seconds expects zero or a positive number of seconds."); return 1; }
            i++;
            break;
        case "--scanner-ranges":
            if (i + 1 >= args.Length)
            { Fail("--scanner-ranges expects a comma-separated list of IPs or CIDR ranges."); return 1; }
            scannerRanges.AddRange(args[i + 1].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            i++;
            break;
        case "--cloaking": cloaking = true; break;
        case "--trust-forwarded-for": trustForwardedFor = true; break;
        case "--loopback": loopback = true; break;
        case "--help":
        case "-h":
            PrintUsage();
            return 0;
        default:
            Fail($"Unknown option “{args[i]}”.");
            return 1;
    }
}

ForwarderHandler handler;
try
{
    handler = new ForwarderHandler(new ForwarderOptions
    {
        HandoffDelaySeconds = delaySeconds,
        CloakingEnabled = cloaking,
        ScannerRanges = scannerRanges,
    });
}
catch (ArgumentException ex)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

if (cloaking && scannerRanges.Count == 0)
{
    Console.WriteLine("warning: --cloaking is on but no --scanner-ranges were configured; nobody will be decoyed.");
}

string prefix = loopback ? $"http://localhost:{port}/" : $"http://+:{port}/";
var listener = new HttpListener();
listener.Prefixes.Add(prefix);
try
{
    listener.Start();
}
catch (HttpListenerException ex)
{
    Console.Error.WriteLine(
        $"Could not listen on {prefix}: {ex.Message}"
        + (loopback ? "." : ". On Windows a non-administrative account needs a urlacl reservation for this prefix (docs/forwarder.md), or use --loopback for a local test."));
    return 1;
}

Console.WriteLine(
    $"MaskURL Forwarder listening on {prefix} — silent handoff delay {delaySeconds}s, cloaking {(cloaking ? "on" : "off")}.");

// Deliberately not disposed: the signal handlers may fire during or after shutdown
// (ProcessExit runs after the using-scope would end), and Cancel() on a disposed CTS throws.
var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cancellation.Cancel(); };
AppDomain.CurrentDomain.ProcessExit += (_, _) => cancellation.Cancel(); // best effort: SIGTERM and friends

// GetContextAsync blocks while idle and never observes the token, so the loop races
// it against a cancellation task. Deliberately NOT listener.Stop(): stopping the
// listener completes unresponded contexts with a bare default response, which would
// rob in-flight clickers their Handoff.
var cancelWait = Task.Delay(Timeout.Infinite, cancellation.Token);

var pending = new List<Task>();
try
{
    while (!cancellation.Token.IsCancellationRequested)
    {
        HttpListenerContext context;
        try
        {
            var accept = listener.GetContextAsync();
            if (await Task.WhenAny(accept, cancelWait) != accept)
            {
                // Cancelled while idle: observe the abandoned accept, which Close faults below.
                _ = accept.ContinueWith(static t => _ = t.Exception,
                    TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously);
                break;
            }
            context = await accept;
        }
        catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException or InvalidOperationException)
        {
            break; // the listener was stopped during shutdown
        }

        pending.Add(Task.Run(() => HandleConnectionAsync(context)));
        if (pending.Count >= 64) pending.RemoveAll(static task => task.IsCompleted); // bound the drain list
    }
}
finally
{
    // Drain in-flight requests first — they still hold live connections and can write
    // their real responses; Stop/Close afterwards would complete them with a default one.
    try { await Task.WhenAll(pending); } catch { /* best-effort drain */ }
    listener.Stop();
    listener.Close();
}

return 0;

async Task HandleConnectionAsync(HttpListenerContext context)
{
    var request = context.Request;
    string remoteIp = ResolveRemoteIp(request);
    void Log(string outcome) => Console.WriteLine($"{remoteIp} {request.HttpMethod} {request.RawUrl} -> {outcome}");

    ForwarderResponse response;
    try
    {
        // Deliberately not linked to the shutdown token: a click that arrived before
        // shutdown gets its Handoff instead of a bare default response (Ctrl+C waits
        // out in-flight delays, bounded by --delay-seconds; SIGTERM does not).
        response = await handler.HandleAsync(
            new ForwarderRequest(request.HttpMethod, request.RawUrl ?? "/", remoteIp),
            CancellationToken.None);
    }
    catch (OperationCanceledException)
    {
        return; // the client hung up mid-delay; drop the connection
    }
    catch (Exception ex)
    {
        Log($"500 ({ex.Message})");
        response = new ForwarderResponse(500, Body: "Forwarder error.");
    }

    try
    {
        context.Response.StatusCode = response.StatusCode;
        if (response.Location is not null) context.Response.RedirectLocation = response.Location;

        if (response.Body is not null && !string.Equals(request.HttpMethod, "HEAD", StringComparison.OrdinalIgnoreCase))
        {
            byte[] body = Encoding.UTF8.GetBytes(response.Body);
            context.Response.ContentType = response.ContentType;
            context.Response.ContentLength64 = body.Length;
            await context.Response.OutputStream.WriteAsync(body, cancellation.Token);
        }
        else
        {
            context.Response.ContentLength64 = 0; // a Handoff never carries a page body (ADR 0003)
        }

        string outcome = response.Location is not null
            ? $"{response.StatusCode} -> {response.Location}"
            : response.StatusCode == 200 ? $"{response.StatusCode} (decoy)" : $"{response.StatusCode}";
        Log(outcome);
    }
    catch (Exception ex) when (ex is IOException or HttpListenerException)
    {
        // The client hung up mid-response; nothing to recover.
    }
    finally
    {
        context.Response.Close();
    }
}

string ResolveRemoteIp(HttpListenerRequest request)
{
    if (trustForwardedFor)
    {
        string? first = request.Headers["X-Forwarded-For"]?.Split(',')[0].Trim();
        if (!string.IsNullOrEmpty(first)) return first;
    }

    return request.RemoteEndPoint?.Address.ToString() ?? string.Empty;
}

static void Fail(string message)
{
    Console.Error.WriteLine(message);
    PrintUsage();
}

static void PrintUsage() => Console.Error.WriteLine("""
    Usage: MaskURL.Forwarder [options]

      --port <n>              Port to listen on (default 8080).
      --delay-seconds <n>     Silent handoff delay in seconds (default 30).
      --cloaking              Serve decoy responses to scanner ranges (off by default).
      --scanner-ranges <csv>  Comma-separated IPs or CIDR ranges, e.g. 203.0.113.0/24,198.51.100.7
      --trust-forwarded-for   Take the client IP from X-Forwarded-For (only behind your own reverse proxy).
      --loopback              Listen on localhost only; no admin rights or urlacl needed (local tests).
      -h, --help              Show this help.

    Deployment notes: docs/forwarder.md
    """);

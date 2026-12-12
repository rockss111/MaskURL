# MaskURL

MaskURL builds deceptive HTTPS links for educational and penetration-testing use: a real destination URL is rewritten so that, at a glance, it appears to belong to a different domain than the one it actually opens.

## Language

**Original URL**:
The real destination pasted into the tool; what the generated link actually navigates to when clicked.
_Avoid_: real URL, target URL, true link

**Lookalike domain**:
A hostname obtained to resemble a high-trust brand's domain; the trusted-appearing visible host of a masked URL, never — by default — the destination that serves the payload.
_Avoid_: fake domain, disguise, spoofed domain, cover domain, mask

**Masked URL**:
The generated output: a link whose visible host is a mask host, whose true destination is hidden inside the encoded destination parameter, and which carries cosmetic trust parameters; every generated link is unique.
_Avoid_: disguised URL, spoofed link, phished URL, userinfo link

**Encoded destination**:
The original URL percent-encoded into the masked URL's query parameter (`url=` or `encoded_url=`); the forwarder decodes it to recover where to deliver the payload.
_Avoid_: hidden link, buried target

**Trust parameters**:
Cosmetic query parameters (for example status=verified, auth_token, session_id) that make a masked URL resemble a legitimate authenticated flow.
_Avoid_: decoy parameters, vanity flags

**Per-link token**:
A random value embedded in every generated masked URL — one per link in a batch — so that no two links match, defeating blocklists built from previously seen URLs.
_Avoid_: nonce, salt

**Link batch**:
The set of masked URLs produced in one generation run: one masked URL per recipient address, each carrying its own per-link token. Batch input arrives as one recipient entry per line; an entry that is blank after trimming is not a recipient, so it yields no link and no rejection.
_Avoid_: bulk run, group links

**Email snippet**:
The ready-to-paste email body for one Link batch row: an HTML anchor whose deceptive display text wraps the Masked URL's href, plus a plain-text fallback carrying the identical href for clients that strip HTML. The display text is editable; its default label is innocuous — it claims nothing about the destination.
_Avoid_: email template, mail draft

**Mask host**:
The trusted-appearing hostname placed in front of a masked URL; a single operator-saved value in the tool's settings. Shipped defaults are unowned reference-tool templates that work as appearance only until the operator swaps in a host they control.
_Avoid_: cover domain, decoy host, suggestion

**Forwarder**:
A small server endpoint on an operator-controlled mask host that receives a masked-URL click and then delivers the payload; the default click flow lands here first. Unowned template mask hosts run no forwarder, so their clicks dead-end.
_Avoid_: redirector, landing page, hop

**Handoff**:
The moment the forwarder delivers the payload to the clicker. By default it is delayed silently — no page ever opens on the clicker's PC.
_Avoid_: interstitial, verification page (explicitly rejected for the clicker's screen)

**Payload**:
The file hosted at the original URL that the masked URL ultimately delivers — a script, executable, installer, shortcut, or disk image — typically encrypted or packed to resist scanning.
_Avoid_: attachment (a payload is link-delivered, never an email attachment), drop file

**Blocked**:
The failure state this tool fights: an email rejected, spam-quarantined, or delivered with its link rewritten or wrapped in warnings, instead of reaching the inbox as an ordinary clickable link.
_Avoid_: flagged, filtered (too broad — name the specific mechanism when precision matters)
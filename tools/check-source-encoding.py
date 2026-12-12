"""Repo encoding convention check.

Tracked *.cs/*.xaml files keep CRLF line endings and a final newline everywhere;
the WPF project (MaskURL/MaskURL) additionally keeps a UTF-8 BOM. Run from the
repo root; prints GitHub ::error annotations and exits non-zero on violation.
"""
import subprocess
import sys

def tracked_sources():
    out = subprocess.run(
        ['git', 'ls-files', '*.cs', '*.xaml'], capture_output=True, text=True).stdout
    return [f for f in out.split() if f]

bad = []
for f in tracked_sources():
    b = open(f, 'rb').read()
    problems = []
    body = b[3:] if b.startswith(b'\xef\xbb\xbf') else b
    if body.replace(b'\r\n', b'').find(b'\n') != -1:
        problems.append('LF line ending (repo convention is CRLF)')
    if not body.endswith(b'\r\n'):
        problems.append('missing final newline')
    if f.startswith('MaskURL/MaskURL/') and not b.startswith(b'\xef\xbb\xbf'):
        problems.append('missing UTF-8 BOM (WPF project convention)')
    if problems:
        bad.append((f, problems))

for f, p in bad:
    print(f'::error file={f}::{"; ".join(p)}')
sys.exit(1 if bad else 0)
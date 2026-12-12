"""Repo encoding convention check.

Tracked *.cs/*.xaml files keep CRLF line endings and a final newline everywhere;
the WPF project (MaskURL/MaskURL) additionally keeps a UTF-8 BOM. Shell scripts
(every *.sh, plus tools/git-hooks/) keep LF endings and a final newline — a CR
or a BOM before the shebang breaks direct execution. New, not-yet-tracked
sources are checked too, so an agent-written file fails here before it ever
reaches CI. Run from the repo root; prints GitHub ::error annotations and exits
non-zero on violation.

With --fix, violators are rewritten back into convention (idempotent: conforming
files are left untouched) and the check re-runs to confirm. Tools that write
files with LF endings should run `--fix` after editing; the pre-commit hook and
CI stay strict (check only).
"""
import subprocess
import sys

BOM = b'\xef\xbb\xbf'
WPF_PREFIX = 'MaskURL/MaskURL/'
HOOKS_PREFIX = 'tools/git-hooks/'

def is_shell_script(path):
    return path.endswith('.sh') or path.startswith(HOOKS_PREFIX)

def tracked_sources():
    # --others --exclude-standard adds new-but-not-ignored sources; ignored
    # build output (bin/obj) stays out of the scan.
    out = subprocess.run(
        ['git', 'ls-files', '--cached', '--others', '--exclude-standard',
         '--', '*.cs', '*.xaml', '*.sh', HOOKS_PREFIX], capture_output=True, text=True).stdout
    return [f for f in out.split() if f]

def violations():
    """Return (file, problems) pairs for every source outside the convention."""
    bad = []
    for f in tracked_sources():
        b = open(f, 'rb').read()
        problems = []
        if is_shell_script(f):
            if b.startswith(BOM):
                problems.append('UTF-8 BOM (breaks the shebang line)')
            body = b[3:] if b.startswith(BOM) else b
            if b'\r' in body:
                problems.append('CR line ending (shell scripts must stay LF)')
            if not body.endswith(b'\n'):
                problems.append('missing final newline')
        else:
            body = b[3:] if b.startswith(BOM) else b
            if body.replace(b'\r\n', b'').find(b'\n') != -1:
                problems.append('LF line ending (repo convention is CRLF)')
            if not body.endswith(b'\r\n'):
                problems.append('missing final newline')
            if f.startswith(WPF_PREFIX) and not b.startswith(BOM):
                problems.append('missing UTF-8 BOM (WPF project convention)')
        if problems:
            bad.append((f, problems))
    return bad

def fixed_bytes(path, b):
    """The conforming form of path's bytes: CRLF + WPF BOM for sources,
    LF + final newline for shell scripts."""
    body = b[3:] if b.startswith(BOM) else b
    if is_shell_script(path):
        body = body.replace(b'\r\n', b'\n').replace(b'\r', b'\n')
        return body.rstrip(b'\n') + b'\n'
    body = body.rstrip(b'\r\n').replace(b'\r\n', b'\n').replace(b'\n', b'\r\n') + b'\r\n'
    return (BOM if path.startswith(WPF_PREFIX) else b'') + body

def report(bad):
    for f, p in bad:
        print(f'::error file={f}::{"; ".join(p)}')
    return 1 if bad else 0

if __name__ == '__main__':
    args = sys.argv[1:]
    if args and args != ['--fix']:
        print('usage: check-source-encoding.py [--fix]')
        sys.exit(2)
    bad = violations()
    if args != ['--fix']:
        sys.exit(report(bad))
    for f, _ in bad:
        b = open(f, 'rb').read()
        fixed = fixed_bytes(f, b)
        if fixed != b:
            open(f, 'wb').write(fixed)
            print(f'fixed: {f}')
    remaining = violations()
    sys.exit(report(remaining))

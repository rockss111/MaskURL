"""Glossary vocabulary check.

GLOSSARY.md is the single source of truth: this script parses its canonical
terms and _Avoid_ lists at runtime (no duplicated list to drift), then scans
tracked and new-but-not-ignored Markdown for avoid-term drift. GLOSSARY.md
itself and docs/adr/ are exempt — ADRs are historical records that name
rejected alternatives by design.

Matching runs on prose only: URLs, fenced code blocks, and canonical terms
(including plural and hyphenated forms like "mask hosts" or "mask-host field")
are masked out first. A line may exempt specific terms with an inline marker:

    <!-- glossary-ok: redirector -->

Run from the repo root; prints GitHub ::error annotations and exits non-zero
on violation. The pre-commit hook and CI run this alongside the source-encoding
check.
"""
import re
import subprocess
import sys

GLOSSARY = 'GLOSSARY.md'
EXEMPT_PREFIXES = ('docs/adr/',)
MARKER = re.compile(r'<!--\s*glossary-ok:\s*([^>]*)-->', re.I)
URL = re.compile(r'https?://\S+')


def scan_sources():
    """Tracked plus new-but-not-ignored Markdown, minus the exempt areas."""
    out = subprocess.run(
        ['git', 'ls-files', '--cached', '--others', '--exclude-standard',
         '--', '*.md'], capture_output=True, text=True).stdout
    return [f for f in out.split()
            if f and f != GLOSSARY and not f.startswith(EXEMPT_PREFIXES)]


def glossary_lists():
    """(canonical terms, avoid terms) parsed from GLOSSARY.md."""
    text = open(GLOSSARY, encoding='utf-8').read()
    canonical = re.findall(r'^\*\*(.+?)\*\*:', text, re.M)
    avoid = set()
    for m in re.finditer(r'^_Avoid_:\s*(.+)$', text, re.M):
        raw = re.sub(r'\(.*?\)', '', m.group(1))  # drop parenthetical notes
        avoid.update(t.strip().lower() for t in raw.split(',') if t.strip())
    return canonical, sorted(avoid)


def phrase_pattern(term):
    """Match a multi-word term across spaces/hyphens, with an optional plural."""
    words = r'[\s-]+'.join(re.escape(w) for w in term.split())
    return re.compile(r'\b(?:' + words + r')s?\b', re.I)


def report(problems):
    for f, p in problems:
        print(f'::error file={f}::{p}')
    return 1 if problems else 0


def main():
    canonical, avoid = glossary_lists()
    # Canonical terms are protected before avoid-terms are looked for, so
    # "mask" inside the canonical "mask host" is not drift. MaskURL itself
    # joins the protected set.
    protect = [phrase_pattern(t) for t in sorted(set(canonical) | {'MaskURL'},
                                                 key=len, reverse=True)]
    avoid_patterns = {t: phrase_pattern(t) for t in avoid}

    problems = []
    for f in scan_sources():
        in_fence = False
        for ln, line in enumerate(open(f, encoding='utf-8').read().splitlines(), 1):
            if line.lstrip().startswith('```'):
                in_fence = not in_fence
                continue
            if in_fence:
                continue
            exempt = set()
            for m in MARKER.finditer(line):
                for t in m.group(1).split(','):
                    t = t.strip().lower()
                    if t:
                        exempt.add(t)
                        if t not in avoid_patterns:
                            problems.append((f, f'line {ln}: unknown glossary-ok term "{t}"'))
            masked = URL.sub(lambda m: ' ' * len(m.group(0)), line)
            masked = re.sub(r'`[^`]*`', lambda m: ' ' * len(m.group(0)), masked)
            for p in protect:
                masked = p.sub(lambda m: ' ' * len(m.group(0)), masked)
            low = masked.lower()
            for t, p in avoid_patterns.items():
                if t not in exempt and p.search(low):
                    problems.append((f, f'line {ln}: avoid term "{t}" '
                                        f'(add <!-- glossary-ok: {t} --> to exempt this line)'))
    return report(problems)


if __name__ == '__main__':
    sys.exit(main())

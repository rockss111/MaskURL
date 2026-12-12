# AGENTS.md

## Layout

The solution lives under `MaskURL/`; run `dotnet build` and `dotnet test` from that directory. After cloning, enable the pre-commit source-encoding check once with `git config core.hooksPath tools/git-hooks`. Tool-written sources may land LF; `python3 tools/check-source-encoding.py --fix` restores the convention after edits (the hook and CI stay strict). Projects: `MaskURL/` (WPF shell), `MaskURL.Core/` (generation logic — the single test seam), `MaskURL.Core.Tests/`, `MaskURL.Cli/` (console surface for the docs/testing.md probe), and `MaskURL.Forwarder/` (reference Forwarder host; deployment notes in `docs/forwarder.md`).

## Agent skills

### Issue tracker

Issues live in GitHub Issues for `rockss111/MaskURL`, managed with the `gh` CLI. See `docs/agents/issue-tracker.md`.

### Triage labels

Default five-role vocabulary; each label string equals its role name (`needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`). See `docs/agents/triage-labels.md`.

### Domain docs

Single-context layout: one `GLOSSARY.md` and `docs/adr/` at the repo root. See `docs/agents/domain.md`.

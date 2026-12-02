# Game Launcher

## Mandatory project skill
Use `game-launcher` for all work on this repository: implementation, review, refactoring, tests, UI, documentation, build, and release preparation.
Select exactly one local copy, using native discovery when available:
- OpenAI Codex and compatible agents: `.agents/skills/game-launcher/SKILL.md`.
- Claude Code: `.claude/skills/game-launcher/SKILL.md`.
- Other agents: use their supported discovery mechanism or the `.agents/skills/` copy.
If the preferred copy is unavailable, use the identical alternative. Never combine copies. Resolve references relative to the selected skill. Report missing instructions instead of inventing compliance.

## Non-negotiable requirements
- Read the complete coding standards and relevant references. Explicit current user instructions and verified project contracts override general defaults. WPF is the recommended edition; preserve the independent legacy WinForms solution. Do not silently synchronize distinct behavior or migrate either edition away from net48.
- Preserve the existing INI format, working-directory semantics, original DevFloatingPicture viewer, native window chrome and four nonpersistent WPF launch choices. Use one immutable LaunchPlan for execution and descriptions; no overwriting existing live data during restoration.
- Test only isolated data, simulated processes and synthetic artwork. Do not launch or terminate real games, companion tools or other user processes in ordinary tests. Never preserve a known defect simply because an old test expects it.
- Maintain both solutions and their actual project references. Verify the correct sample artwork in the distributable output, not merely in a repository assets directory.
- Respect static-only requests, preserve unrelated work, and report actual checks, failures, skips and blocked checks. Never claim a portable build verifies native WPF/WinForms rendering.
- Do not commit, push, publish or release without explicit authorization. Keep technical skill copies byte-identical. Private NOTES.md is not a technical reference: do not copy it between providers, stage it or include it in public changes. Do not modify .gitignore for it.
- The specialized skill replaces generic project-name routing; do not load both or delete existing template folders without authorization.

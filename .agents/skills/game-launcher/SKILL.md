---
name: game-launcher
description: Maintain Game Launcher, its VB.NET net48 WPF and legacy WinForms editions, INI compatibility, non-destructive restoration, owned process lifecycle, WPF layout and theme, xUnit v3 regression tests, and packaging. Use for any repository change or review.
---

# Game Launcher maintenance protocol

## Mandatory reading
Read [coding standards](references/coding-standards.md) in full and [repository and standards](references/repository-and-standards.md) before work. Read [lessons and regressions](references/lessons-and-regressions.md) before editing. Read all references relevant to the task, including:
- [INI and paths](references/ini-and-path-contracts.md) for parsing, settings, startup and shared behavior.
- [Restoration and data safety](references/restoration-and-data-safety.md) for filesystem operations and data integrity.
- [Launch lifecycle](references/launch-plan-and-process-lifecycle.md) for choices, process execution, cancellation and ownership.
- [WPF presentation](references/wpf-presentation-and-theme.md) for XAML, layout, visuals, tooltips, DPI and native chrome.
- [Legacy edition and cover](references/legacy-edition-and-cover.md) for WinForms compatibility and the shared viewer.
- [Testing and verification](references/testing-and-verification.md) for all production changes and regression work.
- [Delivery and release](references/delivery-and-release.md) for versioning, CI, packaging and final reporting.

## Workflow
1. Identify the requested edition(s), inspect the actual source and project files, compare shared contracts and read the appropriate tests. Prefer WPF for new presentation work; do not change legacy behavior by accident.
2. Reproduce the defect with an isolated regression when possible. Keep existing correct behavior and user-selected visual refinements. Record historical claims separately from observed facts and hypotheses.
3. Make the smallest coherent change with strict VB.NET and net48 compatibility. Keep pure logic and process/filesystem boundaries testable. Do not add a C# or web runtime merely for presentation.
4. Check the actual assembly/project inclusion and XAML names/events; build and run the relevant real solutions on Windows when permitted. When shared logic changes, verify both copies and test suites. Respect explicit static-only requests.
5. Report evidence, skipped/failed/blocked tests, native visual verification status, changes and remaining risks. Never run real game/companion processes or touch the user's live settings for tests.

## Definition of done
No unrelated redesign, no loss of data or launcher configuration, no accidental changes to process ownership, no regressions in selected actions or descriptions, and no fabricated validation. Preserve the sample-only distribution intent, native window controls, WPF row geometry and the existing full-screen viewer. Follow delivery instructions; never commit or publish without authorization.

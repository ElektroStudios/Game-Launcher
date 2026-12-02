# Repository Instructions

## Mandatory Project Skill

Always use the `project-name` skill when developing, reviewing,
fixing, refactoring, testing, documenting, versioning or
releasing the code in this repository. `project-name` is the
template's stable identifier, not the application name.

### Agent-specific skill resolution

Load the skill from the directory appropriate to the
current agent environment:

- OpenAI Codex:
  `.agents/skills/project-name/SKILL.md`

- Anthropic Claude:
  `.claude/skills/project-name/SKILL.md`

- Other agents:
  Prefer their native skill discovery mechanism.
  Otherwise, use the `.agents/skills/` version.

Load only one version of the skill.
Do not merge or simultaneously load provider-specific
versions of the same skill.

If the preferred version is unavailable, fall back to
the `.agents/skills/` version, if available.

Resolve all reference documents and scripts relative
to the selected skill directory.

Read all relevant reference documents required by the
selected skill and follow its Definition of Done checklist.

If a more specialized skill in the same directory applies
to the task, use it for that part of the work.

If no version of the skill is accessible, explicitly
report this limitation. Do not invent its instructions
or claim compliance with an unread skill.

## General Requirements

- Preserve existing functionality and avoid regressions.
- Repository-specific conventions take precedence over
  general-purpose coding skills.
- Explicit user instructions take precedence over
  skill defaults.
- Never commit or push changes unless explicitly authorized.
- Preserve existing uncommitted changes.
- Always report actual verification results and distinguish
  static analysis, compilation and executed tests.
- Never claim that unexecuted tests have passed.

## Game Launcher repository context

- Repository: `ElektroStudios/Game-Launcher`; product: `Game Launcher`; executable: `GameLauncher.exe`.
- Recommended implementation: `Source/WPF (new)/GameLauncher.sln` (SDK-style WPF, VB.NET, net48).
- Legacy implementation: `Source/Windows Forms (old)/GameLauncher.sln` (classic Windows Forms, VB.NET, .NET Framework 4.8).
- Each solution has its own `GameLauncher.Tests/GameLauncher.Tests.vbproj` (xUnit v3, net48). Never mix outputs or project references between editions.
- Use Windows MSBuild to restore/build both solutions and run both test projects on Windows; use the commands in the root README. WPF output: `GameLauncher/bin/Release/net48/`; legacy output: `GameLauncher/bin/AnyCPU/Release/`, relative to each edition.
- Preserve the shared `GameLauncher.ini` schema, process-working-directory path resolution and copy-missing-only restoration behavior. WPF session switches must not persist to the INI. Preserve WPF process ownership and cancellation semantics.
- Current source version is 3.0.0.0 in both AssemblyInfo files and the WPF manifest. Do not invent historical releases or bump it for documentation-only changes.
- AppVeyor builds/tests both editions and packages them separately; SonarQube Cloud analyzes WPF only to avoid duplicate analysis of the legacy implementation. Keep the two skill directories' stable `project-name` identifier.

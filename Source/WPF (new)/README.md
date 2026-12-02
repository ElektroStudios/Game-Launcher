# https://chatgpt.com/c/6af6c025-27e8-83eb-a0b2-837989fca46c

# Game Launcher — WPF redesign

A native Windows launcher written in Visual Basic, targeting .NET Framework 4.8. The interface is real compiled WPF/XAML, not a browser, screenshot, or HTML wrapper. No C# source or WebView2 runtime is required.

## Run

The Release build output (`GameLauncher/bin/Release/net48/`) contains the compiled launcher and the sample INI/cover. For an existing game setup, use `GameLauncher.exe` and `GameLauncher.exe.config` with your existing `GameLauncher.ini`, cover, and game files. Do not overwrite your configured INI with the sample template.

The sample INI still references `Game\test.exe`; it is intentionally not a working game configuration. Relative paths retain the original behavior: they resolve against the process working directory. Set a shortcut's **Start in** directory accordingly.

## Build and test

Open `GameLauncher.sln` in Visual Studio with the .NET desktop development workload. Both projects target .NET Framework 4.8. The main project now uses the SDK project format and compiled XAML. NuGet supplies the reference assemblies for compilation when the targeting pack is absent.

```powershell
dotnet build GameLauncher.sln -c Release
dotnet test GameLauncher.Tests/GameLauncher.Tests.vbproj -c Release
```

The Windows executable is produced in `GameLauncher/bin/Release/net48`. Run the full tests on Windows; the WPF tests use an STA thread and load the actual compiled window. The `User Controls/DevFloatingPicture.vb` compatibility helper and its existing tests remain included; the cover click uses this original control, including full-screen image display and Escape/left-click dismissal.

## Behavior

- Native Windows title bar, system menu, minimize/close buttons and taskbar behavior. Maximizing and manual resizing are disabled. The title remains `<game title> | Game Launcher`.
- The Windows **application** color preference controls light/dark mode. Open windows refresh when Windows announces a preference change and when the main window is activated. High-contrast colors are respected. Windows 11 may round the native frame; Windows 10 retains its native frame.
- Rounded buttons, matching monochrome icons, cover preview, Storage / Tools / Notes tabs, and labeled website links.
- Game version directly below the title. Long titles use ellipsis and expose their full text in a wrapping tooltip; the native window title retains the complete name.
- Trainer and Xpadder each have a session-only toggle. Available configured tools start enabled on every launch of the launcher. Unavailable tools cannot be enabled. No toggle state is written to the INI, registry, or another file.
- Toggles control automatic inclusion and the tool's manual Run button. Folder/profile access remains available independently. Toggles are locked while a game launch is active.
- “Backup folder” only opens the configured backup directory. It does not create a backup.
- Before launching, missing configuration/savegame files are restored from their configured backup directories. Existing destination files are never overwritten. Missing backup directories or undefined target directories retain the original skip behavior.
- Restoration failures now stop the launch and display the error, rather than starting the game after incomplete restoration.
- Pending delayed trainer launches are canceled when the game exits or the launcher closes. The launcher cleans up only its own trainer process when the game exits, not all processes sharing the same filename. Closing the launcher leaves running game/tool processes alone.
- The existing INI format, notes decoding, URLs, optional Xpadder profile, and per-game single-instance mutex are retained.

## Design files

- `GameLauncher/Presentation/MainWindow.xaml`: layout, titles, tabs, buttons, toggles.
- `GameLauncher/Presentation/Styles.xaml`: reusable button, tab, tooltip, and toggle styles.
- `GameLauncher/Presentation/ThemeManager.vb`: Windows theme preference, palettes, native DWM title bar.
- `GameLauncher/Presentation/MainWindow.xaml.vb`: view events, folder/URL access, cover viewer.
- `GameLauncher/Launcher/LaunchSession.vb`: process lifecycle and restoration independent of WPF.
- `GameLauncher/Launcher/ToolSelection.vb`: transient tool selections.

## Historical verification notes

- Release build of the complete .NET Framework 4.8 solution, including compiled XAML and all tests: **0 errors, 0 warnings**.
- Portable verification of the same INI/launcher source and applicable xUnit tests under .NET 10 on Linux: **298 total; 279 passed, 19 skipped, 0 failed**. The skipped tests require Windows path semantics. This temporary verification target does not change the application's .NET Framework target.
- WPF window tests and the retained WinForms helper tests compiled with the Windows test project but were not executed in the Linux environment. Native window rendering, theme changes, and DPI behavior have not been visually verified on Windows.

These are historical verification notes from the supplied source snapshot, not results from the current repository CI. The referenced standalone validation report is not included.

## Compact layout correction

- Content-sized tab headers no longer use TabPanel margin redistribution.
- No outer ScrollViewer: changing tabs cannot introduce a scrollbar that changes the launch controls' width.
- Long notes scroll only inside their text area, using a narrow theme-aware scrollbar.
- All custom focus borders/adorners are removed from buttons, tabs, and tool switches. Keyboard navigation remains enabled.
- The original, unmodified DevFloatingPicture control is restored for cover enlargement.
- Website buttons are directly under the cover; the instruction label and full-width footer are removed.
- The content area is 404 device-independent pixels high, with window height fitted to that content.
- Tool Run/Folder/Profile buttons share the tool's row, to the left of its toggle. The reset-instructions label is removed.

The compiled WPF regression test for tab-switch/notes geometry is included but still requires Windows to execute.

## Interaction consistency correction

- Window width reduced from 900 to 780 device-independent pixels.
- Tab names: Storage, Tools, Notes. Trainer is displayed as Cheats.
- Actions use matching icons and descriptive verbs: Locate game, Browse, Browse backup, Start, Locate, Locate profile.
- Both switches occupy the far-right edge of their row, with action buttons immediately to their left. On/Off captions and switch tooltips are removed.
- Tool status labels use Enabled/Disabled without session wording. The redundant game-only button is removed.
- Steam, GameFAQs, and PCGW links have external-link arrows and equal content-to-content spacing.
- Every action tooltip includes a description before its target. Missing targets receive explanatory text rather than empty tooltips. Disabled actions retain their descriptive tooltips.
- The hand cursor is limited to clickable headers, buttons, and switches. Static tab content uses the arrow cursor.
- Read-only notes show a theme-aware text caret, use the I-beam mouse cursor, and retain text selection and local scrolling.

Windows-only regression coverage now also checks missing-target tooltips and the notes caret. Those tests compile but have not been executed in this environment.

## Selectable restoration update

- Window width is now 730 device-independent pixels, exactly 50 less than the preceding revision.
- Storage has independent savegame and configuration restoration switches. They default to enabled when the backup directory exists and the destination is configured, even if the destination folder has not been created yet. Choices are not persisted.
- Disabling a restoration switch skips that entire copy operation. Enabled restoration retains existing destination files and copies only absent files, as before.
- The launch summary and tooltip use the same immutable LaunchPlan as the execution service. All 16 combinations of the four switches are tested for actual operations and description consistency.
- The launch summary uses 'cheats', describes the selected restoration actions, and explicitly says when neither data category is restored.
- Tool status labels no longer have tooltips. Backup tooltips no longer include the redundant backup-creation disclaimer.
- Storage states show Enabled or Disabled from the effective restoration selection, or Not configured when the live data path is unset.
- Cover links span the cover width using content-sized buttons and two equal flexible gaps, preserving the external-link arrows and the full PCGamingWiki label.

Validation: full net48 Release build with zero warnings/errors; 279 portable tests passed, 19 Windows-path tests skipped. Windows-only UI tests compile but have not been executed or visually verified in this environment.

## Row spacing and layout-test correction

- Storage and Tools rows now share the ResourceRow style: identical 15-DIP vertical padding, minimum height, and bottom separator. The extra Storage status-label margin has been removed.
- An empty live data path is shown as Not configured, both at runtime and in the initial XAML text. Configured paths show Enabled or Disabled according to the effective restoration selection, independently of whether the live folder exists.
- The title/version layout test now explicitly measures and arranges ContentGrid rather than the unshown Window. A newly created WPF Window defaults to Collapsed, which skips its normal layout measurement. Position assertions now use content-relative coordinates and require nonzero element dimensions.
- The existing restoration-switch test retains its folder-not-found assertions: its paths are configured but their directories have not been created. Empty-configuration assertions cover the separate Not configured case.
- A Windows-only layout regression compares row heights and separator positions between Storage and Tools for matching one-line status content.

Validation: net48 Release solution build succeeded without warnings/errors; 279 portable tests passed and 19 Windows-path tests skipped. WPF tests were compiled but not executed on Windows here.

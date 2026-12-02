# Tests and verification

## Existing suites
Both `GameLauncher.Tests` projects target net48, xUnit v3 4.0.3, runner 4.0.1 and Test SDK 18.12.0; they reference their respective production assembly. Do not silently switch to xUnit v2/MSTest or add net10 as a permanent target based on historic portable checks.
- Common classes: IniCollectionsTests, IniFileTests, IniParserTests, DirectoryMirrorTests, LauncherPathsTests, LauncherSettingsReaderTests, LauncherTextTests, DevFloatingPictureTests, ProjectConsistencyTests.
- WPF adds LaunchSessionTests, WpfPresentationTests and LayoutRegressionTests. WPF static count: 111 Fact, 36 Theory, 143 InlineData, 4 MemberData attributes; legacy: 80 Fact, 29 Theory, 124 InlineData, 2 MemberData. Counts are not discovered/executed case totals. Test fixture SolutionFiles walks upward from test output to the closest GameLauncher.sln; preserve separation of builds and source fixtures. TempDirectory uses GUID-based isolated root.
- LaunchSessionTests uses FakeRuntime and FakeProcess; checks all 16 choices for operations and descriptions, validation without side effects, restore failure, optional profile quoting, delayed/early exit, pre-cancel, close without killing, concurrent launch rejection, retry, owned trainer reuse, delayed failure and wait failure. Use deterministic coordination rather than making tests depend on game timing or Task.Delay luck. Assert actual operation ordering and absence of unexpected effects.
- Shared INI tests cover malformed input, duplicates, lookup, collection and roundtrip; path tests include Windows-specific semantics; mirror tests cover non-overwrite and overlap. Extend against actual code, not copied algorithms or tautological expectations. Use new xUnit v3 regression tests for failure boundaries; use Category=General traits for new ordinary tests consistent with user preference, without retagging all existing tests indiscriminately.

## WPF-specific regressions
- WpfPresentationTests creates real compiled MainWindow on STA and closes in Finally. Use RunOnSta and preserve exceptions across worker thread. Verify actual template/layout, not merely style declarations. Do not call Program.Main or run real executables from placeholder files. TestEnvironment.AssertEx.SkipUnlessWindows marks native-only tests; report skips honestly.
- Window_PreservesTitleAndNativeChrome formerly measured an unshown Collapsed Window, resulting in zero/invalid geometry. Current ArrangeContent measures/arranges ContentGrid, checks nonzero ActualHeight and compares title/version positions relative to grid, ensuring version below title without overlap. Do not "fix" by removing meaningful geometry assertion or comparing unlaid-out elements.
- Actions_HaveDescriptions_AndNotesHaveACaret no longer asserts 730.0 width; the user's actual width is 744. The former unrelated assertion was removed, not changed to another arbitrary width. Preserve tooltip/caret checks. Layout-specific tests should verify no clipping, stable bounds, row/separator equality, cover spacing, no global scroll, not unrelated width equality. Test small work areas and long strings separately.
- RestorationSwitches_RefreshDescriptionsWithoutPersisting must reflect Enabled/Disabled or Not configured, not obsolete folder-found statuses. Verify all four toggles, effective availability and reset behavior without writing INI. Ensure initialization Checked events do not uncheck another available tool before InitializeComponent completes.
- Native viewer tests, XAML contract tests and theme mapping tests complement but do not replace visual Windows validation. Check real rendering, DPI, theme changes and keyboard behavior. Prefer actual production objects instead of duplicating expected palette logic.

## Build and test on Windows
From repository root, with desktop MSBuild/targeting prerequisites and actual restored packages:
```powershell
msbuild.exe "Source\WPF (new)\GameLauncher.sln" /restore /m /t:Rebuild /p:Configuration=Release
msbuild.exe "Source\Windows Forms (old)\GameLauncher.sln" /restore /m /t:Rebuild /p:Configuration=Release
& ".\Source\WPF (new)\GameLauncher.Testsin\Release
et48\GameLauncher.Tests.exe"
& ".\Source\Windows Forms (old)\GameLauncher.Testsin\Release
et48\GameLauncher.Tests.exe"
```
Check every exit code, existence of artifacts, nonzero discovered test counts, and failed/skipped cases. `dotnet test` can be used if verified for the installed runner; direct xUnit executable is current CI path. Do not mix identical assembly names between solutions. If explicitly static-only, do not restore/build/run. If Windows is unavailable, separate compilation from execution; portable linked-source harness can check applicable logic but cannot prove Windows behavior.

## Historical evidence (not a new run)
Transcript: original WPF redesign reported 240 passing/19 skipped portable cases, later 245/19, then 279/19 (298 total); WPF native tests compiled but were not executed in Linux. User later observed native title layout and 730-vs-744 test failures. Code now contains both corrections. Do not advertise historical successes as current full-suite pass or CI success. The WPF README contains cumulative history and stale intermediate assertions; use current test code for expected behavior.

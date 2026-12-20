# Game Launcher Change Log 📋

## v3.0.3 *(current source version)* 🆕

 -  Open files and directories through the Windows Shell instead of launching explorer.exe directly.

## v3.0.2

 -  Long game titles now scroll automatically when they do not fit. Click to pause or resume scrolling, drag to move the title manually, or double-click to return to the beginning.
 -  HTTP and HTTPS links in Notes can now be opened in the default browser.
 -  Triple-click and drag in Notes to select complete visual lines, including wrapped lines. Further consecutive clicks alternate between word and line selection.
 -  Text selection in Notes remains visible when switching between tabs, and the caret stays hidden until the notes are clicked.
 -  Removed redundant tooltips from the game version label, game titles that fit, and actions without configured targets.
 -  Clarified the game cover enlargement tooltip.
 -  In-app message boxes now follow the launcher's light or dark theme, including confirmation prompts and error messages, with consistent English button captions.

## v3.0.1

 -  Improved text clarity in the WPF launcher and its tooltips with ClearType and display-optimized text formatting.
 -  Replaced the arrows beside Steam, GameFAQs and PCGamingWiki with external link icons.

## v3.0

#### 🚀 New Features:
 -  Native WPF edition with automatic light/dark theme selection and high-contrast support.
 -  Independent session-only switches for savegame restoration, configuration restoration, trainers and Xpadder.
 -  Launch summary reflecting the selected operations.
#### 🛠️ Fixes:
 -  Abort the WPF launch when restoration fails rather than start after incomplete restoration.
 -  Cancel pending trainer launches when the game exits or the launcher closes.
 -  Terminate only the trainer process owned by the WPF launcher when the game exits.
#### 🌟 Improvements:
 -  Retain the original INI format and legacy Windows Forms implementation.
 -  Include xUnit v3 regression tests for both editions, with additional WPF lifecycle and presentation coverage.

Earlier release history is not available in this repository.

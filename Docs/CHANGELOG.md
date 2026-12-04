# Game Launcher Change Log 📋

## v3.0.1 *(current source version)* 🆕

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

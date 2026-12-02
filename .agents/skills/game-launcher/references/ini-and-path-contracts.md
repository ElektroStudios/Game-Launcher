# INI, text, paths and startup contracts

- Startup reads `GameLauncher.ini` in Environment.CurrentDirectory using Encoding.Default and FileAccess.Read. It is not necessarily beside the executable: preserve shortcut Start in semantics. Do not silently migrate to AppContext.BaseDirectory, JSON, registry, UTF-8-only or auto-saving settings.
- Required nonempty values: GAME.Title and GAME.GameExec. Reading settings does not require the executable to exist; runtime validation and UI availability are separate. Optional absent section/key becomes String.Empty.
- Preserve all existing section/key names:
  - GAME: Title, Portrait, GameExec, Version, Notes.
  - URLS: SteamUrl, GamefaqsUrl, PCGamingWikiUrl.
  - CONFIG: GameConfigDir, GameConfigBackupDir.
  - SAVEGAME: GameSaveDir, GameSaveBackupDir.
  - CHEATS: TrainerExec, TrainerExecDelay.
  - XPADDER: XpadderExec, XpadderProfile.
- IniParser accepts CRLF, LF and CR, strips BOM, handles semicolon comments, allows key without '=' as empty value and splits only on the first '='. Duplicate section/key names are rejected case-insensitively with line-numbered IniFormatException. Section trailing text must be empty or a semicolon comment; key values may contain semicolons and further '='. Preserve actual collection validation and serialization, not a new INI dialect.
- LauncherText.NormalizeValue maps Nothing to empty, trims exterior whitespace then quote characters. Do not indiscriminately trim internal text or remove literal semicolons from values. Expand environment variables for paths, version and notes; do not imply all strings or URLs are expanded. FormatNotes replaces case-insensitive vbNewLine and literal backslash-n with Environment.NewLine.
- LauncherPaths.Resolve uses supplied rooted base directory; empty stays empty, expands environment variables, preserves absolute/UNC paths, treats single leading slash/backslash as relative to the base by legacy design, supports relative parent segments, normalizes through Path.GetFullPath. Do not reinterpret a leading single slash as drive root. Configured paths may legitimately be outside the game folder, so a blanket containment restriction would break compatibility. Distinguish path resolution from safe restoration containment.
- TrainerExecDelay: empty defaults to 2 seconds; whole invariant decimal seconds 0 through 3600 inclusive. Reject signs, fractional/out-of-range values and malformed input with LauncherSettingsException; do not silently clamp. Zero means no intentional delay.
- Window title uses literal game name, not mnemonic escaping. Legacy WinForms label EscapeMnemonics doubles ampersands; WPF TextBlock uses raw text. Do not import WinForms escaping into WPF title or TextBlock.
- Per-game mutex uses GameLauncher_ prefix and replaces backslashes with underscores; if length exceeds 260 characters, use SHA-256 of UTF-8 title with uppercase hex. WPF STA Program.Main creates/acquires named mutex, returns if already exists, releases owned mutex in Finally. This is per-title identity, not a guarantee of different paths or users being isolated. Preserve old behavior unless changing identity deliberately.
- Treat a user-configured INI as potentially containing executable paths and shell targets. Do not execute unknown game binaries or sample paths during review. Shell-opened website targets should be restricted to intended web schemes in a future security change, without breaking legitimate URLs; current code does not enforce that.

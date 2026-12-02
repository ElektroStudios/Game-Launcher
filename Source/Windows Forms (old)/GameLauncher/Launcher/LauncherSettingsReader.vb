' ***********************************************************************
' Modified : 12-November-2026
' ***********************************************************************

#Region " Option Statements "

Option Strict On
Option Explicit On
Option Infer Off

#End Region

#Region " Imports "

Imports IniFiles

#End Region

#Region " LauncherSettingsReader "

Namespace Launcher

    ''' <summary>
    ''' Reads the <see cref="LauncherSettings"/> from the sections of "GameLauncher.ini".
    ''' <para></para>
    ''' Missing sections, missing keys and empty values are all treated as "not specified", without throwing
    ''' (the previous implementation threw and caught a <see cref="NullReferenceException"/> for every empty value).
    ''' </summary>
    Friend NotInheritable Class LauncherSettingsReader

#Region " Constants "

        ''' <summary>The INI file name.</summary>
        Friend Const IniFileName As String = "GameLauncher.ini"

        ''' <summary>The trainer delay used when <c>TrainerExecDelay</c> is not specified.</summary>
        Friend Shared ReadOnly DefaultTrainerDelay As TimeSpan = TimeSpan.FromSeconds(2)

        ''' <summary>The maximum accepted <c>TrainerExecDelay</c> value, in seconds.</summary>
        Friend Const MaxTrainerDelaySeconds As Integer = 3600

#End Region

#Region " Constructors "

        ''' <summary>
        ''' Prevents a default instance of the <see cref="LauncherSettingsReader"/> class from being created.
        ''' </summary>
        Private Sub New()
        End Sub

#End Region

#Region " Public Methods "

        ''' <summary>
        ''' Reads the launcher settings.
        ''' </summary>
        ''' <param name="sections">The INI sections.</param>
        ''' <param name="baseDirectory">The directory that relative paths are relative to.</param>
        ''' <returns>The settings.</returns>
        ''' <exception cref="ArgumentNullException">Thrown when <paramref name="sections"/> is <see langword="Nothing"/>.</exception>
        ''' <exception cref="LauncherSettingsException">Thrown when a required value is missing or a value is invalid.</exception>
        Friend Shared Function Read(ByVal sections As IniSectionCollection, ByVal baseDirectory As String) As LauncherSettings

            If (sections Is Nothing) Then
                Throw New ArgumentNullException(NameOf(sections))
            End If

            Dim settings As New LauncherSettings()

            ' [GAME]
            settings.Title = GetValue(sections, "GAME", "Title")
            If (settings.Title.Length = 0) Then
                Throw New LauncherSettingsException($"'Title' value is not specified in '{IniFileName}'.")
            End If

            settings.GameExecutablePath = LauncherPaths.Resolve(GetValue(sections, "GAME", "GameExec"), baseDirectory, "GameExec")
            If (settings.GameExecutablePath.Length = 0) Then
                Throw New LauncherSettingsException($"'GameExec' value is not specified in '{IniFileName}'.")
            End If

            settings.PortraitPath = LauncherPaths.Resolve(GetValue(sections, "GAME", "Portrait"), baseDirectory, "Portrait")
            settings.Version = Environment.ExpandEnvironmentVariables(GetValue(sections, "GAME", "Version"))
            settings.Notes = LauncherText.FormatNotes(Environment.ExpandEnvironmentVariables(GetValue(sections, "GAME", "Notes")))

            ' [URLS]
            settings.SteamUrl = GetValue(sections, "URLS", "SteamUrl")
            settings.GamefaqsUrl = GetValue(sections, "URLS", "GamefaqsUrl")
            settings.PCGamingWikiUrl = GetValue(sections, "URLS", "PCGamingWikiUrl")

            ' [CONFIG]
            settings.GameConfigDirectory = LauncherPaths.Resolve(GetValue(sections, "CONFIG", "GameConfigDir"), baseDirectory, "GameConfigDir")
            settings.GameConfigBackupDirectory = LauncherPaths.Resolve(GetValue(sections, "CONFIG", "GameConfigBackupDir"), baseDirectory, "GameConfigBackupDir")

            ' [SAVEGAME]
            settings.GameSaveDirectory = LauncherPaths.Resolve(GetValue(sections, "SAVEGAME", "GameSaveDir"), baseDirectory, "GameSaveDir")
            settings.GameSaveBackupDirectory = LauncherPaths.Resolve(GetValue(sections, "SAVEGAME", "GameSaveBackupDir"), baseDirectory, "GameSaveBackupDir")

            ' [CHEATS]
            settings.TrainerExecutablePath = LauncherPaths.Resolve(GetValue(sections, "CHEATS", "TrainerExec"), baseDirectory, "TrainerExec")
            settings.TrainerDelay = ParseTrainerDelay(GetValue(sections, "CHEATS", "TrainerExecDelay"))

            ' [XPADDER]
            settings.XpadderExecutablePath = LauncherPaths.Resolve(GetValue(sections, "XPADDER", "XpadderExec"), baseDirectory, "XpadderExec")
            settings.XpadderProfilePath = LauncherPaths.Resolve(GetValue(sections, "XPADDER", "XpadderProfile"), baseDirectory, "XpadderProfile")

            Return settings

        End Function

        ''' <summary>
        ''' Parses the <c>TrainerExecDelay</c> value (whole seconds).
        ''' </summary>
        ''' <param name="value">The normalized value. Empty means "use <see cref="DefaultTrainerDelay"/>".</param>
        ''' <returns>The delay.</returns>
        ''' <exception cref="LauncherSettingsException">Thrown when the value is not a whole number between 0 and <see cref="MaxTrainerDelaySeconds"/>.</exception>
        Friend Shared Function ParseTrainerDelay(ByVal value As String) As TimeSpan

            If String.IsNullOrWhiteSpace(value) Then
                Return DefaultTrainerDelay
            End If

            Dim seconds As Integer
            If Not Integer.TryParse(value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, seconds) OrElse
               (seconds > MaxTrainerDelaySeconds) Then

                Throw New LauncherSettingsException(
                    $"'TrainerExecDelay' value must be a whole number of seconds between 0 and {MaxTrainerDelaySeconds}: {value}")
            End If

            Return TimeSpan.FromSeconds(seconds)

        End Function

        ''' <summary>
        ''' Gets a normalized INI value (see <see cref="LauncherText.NormalizeValue"/>).
        ''' </summary>
        ''' <param name="sections">The INI sections.</param>
        ''' <param name="sectionName">The section name (case-insensitive).</param>
        ''' <param name="keyName">The key name (case-insensitive).</param>
        ''' <returns>The normalized value, or <see cref="String.Empty"/> if the section or the key does not exist.</returns>
        Friend Shared Function GetValue(ByVal sections As IniSectionCollection, ByVal sectionName As String, ByVal keyName As String) As String

            Dim section As IniSection = sections.Find(sectionName)
            If (section Is Nothing) Then
                Return String.Empty
            End If

            Dim key As IniKey = section.Keys.Find(keyName)
            If (key Is Nothing) Then
                Return String.Empty
            End If

            Return LauncherText.NormalizeValue(key.Value)

        End Function

#End Region

    End Class

End Namespace

#End Region

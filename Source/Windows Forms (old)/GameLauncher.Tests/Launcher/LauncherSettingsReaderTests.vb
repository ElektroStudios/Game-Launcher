' ***********************************************************************
' Modified : 12-November-2026
' ***********************************************************************

Option Strict On
Option Explicit On
Option Infer Off

#Region " Imports "

Imports GameLauncher.Tests.Infrastructure

Imports IniFiles
Imports Launcher

#End Region

Namespace LauncherTests

    ''' <summary>
    ''' Tests for <see cref="LauncherSettingsReader"/>.
    ''' </summary>
    Public NotInheritable Class LauncherSettingsReaderTests

#Region " Helpers "

        ''' <summary>
        ''' An absolute base directory valid on the current platform.
        ''' </summary>
        Private Shared ReadOnly BaseDirectory As String = Path.Combine(Path.GetTempPath(), "LauncherBase")

        ''' <summary>
        ''' The minimum valid INI content.
        ''' </summary>
        Private Const MinimalIni As String = "[GAME]" & vbCrLf & "Title=My Game" & vbCrLf & "GameExec=Game.exe"

        ''' <summary>
        ''' Parses the INI content and reads the settings.
        ''' </summary>
        Private Shared Function ReadSettings(content As String) As LauncherSettings
            Return LauncherSettingsReader.Read(IniParser.Parse(content), BaseDirectory)
        End Function

#End Region

#Region " Regression: Empty Values And Relative Paths "

        ''' <summary>
        ''' An independent INI fixture with explicit empty values and relative paths.
        ''' </summary>
        Private Const RegressionIni As String =
            "[GAME]" & vbCrLf &
            "Title=Regression Test Game" & vbCrLf &
            "Portrait=.\Cover.jpg" & vbCrLf &
            "GameExec=.\Game\test.exe" & vbCrLf &
            "Version =" & vbCrLf &
            "Notes   =" & vbCrLf &
            "[URLS]" & vbCrLf &
            "SteamUrl       =" & vbCrLf &
            "GamefaqsUrl    =" & vbCrLf &
            "PCGamingWikiUrl=" & vbCrLf &
            "[CONFIG]" & vbCrLf &
            "GameConfigDir      =" & vbCrLf &
            "GameConfigBackupDir=.\Config" & vbCrLf &
            "[SAVEGAME]" & vbCrLf &
            "GameSaveDir      =" & vbCrLf &
            "GameSaveBackupDir=.\Savegame" & vbCrLf &
            "[CHEATS]" & vbCrLf &
            "TrainerExec     =" & vbCrLf &
            "TrainerExecDelay=" & vbCrLf &
            "[XPADDER]" & vbCrLf &
            "XpadderExec   =" & vbCrLf &
            "XpadderProfile="

        <Fact>
        Public Sub Read_ExplicitEmptyValues_AreHandledCorrectly()

            ' Regression: explicitly empty values previously caused NullReferenceException.
            Dim settings As LauncherSettings = ReadSettings(RegressionIni)

            Assert.Equal("Regression Test Game", settings.Title)
            Assert.NotEqual(String.Empty, settings.GameExecutablePath)
            Assert.NotEqual(String.Empty, settings.PortraitPath)
            Assert.Equal(String.Empty, settings.Version)
            Assert.Equal(String.Empty, settings.Notes)
            Assert.Equal(String.Empty, settings.SteamUrl)
            Assert.Equal(String.Empty, settings.GamefaqsUrl)
            Assert.Equal(String.Empty, settings.PCGamingWikiUrl)
            Assert.Equal(String.Empty, settings.GameConfigDirectory)
            Assert.NotEqual(String.Empty, settings.GameConfigBackupDirectory)
            Assert.Equal(String.Empty, settings.GameSaveDirectory)
            Assert.NotEqual(String.Empty, settings.GameSaveBackupDirectory)
            Assert.Equal(String.Empty, settings.TrainerExecutablePath)
            Assert.Equal(LauncherSettingsReader.DefaultTrainerDelay, settings.TrainerDelay)
            Assert.Equal(String.Empty, settings.XpadderExecutablePath)
            Assert.Equal(String.Empty, settings.XpadderProfilePath)

        End Sub

        <Fact>
        Public Sub Read_RelativePaths_AreResolvedAgainstTheBaseDirectory()

            AssertEx.SkipUnlessWindows()
            Dim settings As LauncherSettings = ReadSettings(RegressionIni)

            Assert.Equal(Path.Combine(BaseDirectory, "Game", "test.exe"), settings.GameExecutablePath)
            Assert.Equal(Path.Combine(BaseDirectory, "Cover.jpg"), settings.PortraitPath)
            Assert.Equal(Path.Combine(BaseDirectory, "Config"), settings.GameConfigBackupDirectory)
            Assert.Equal(Path.Combine(BaseDirectory, "Savegame"), settings.GameSaveBackupDirectory)

        End Sub

        <Fact>
        Public Sub Read_IniFileWithEmptyValues_DoesNotThrow()

            Using temp As New TempDirectory()
                Dim iniPath As String = temp.WriteFile("test.ini", RegressionIni, Encoding.UTF8)

                Using ini As New IniFile(iniPath, Encoding.UTF8, FileAccess.Read)
                    Dim settings As LauncherSettings = LauncherSettingsReader.Read(ini.Sections, BaseDirectory)
                    Assert.Equal("Regression Test Game", settings.Title)
                    Assert.Equal(String.Empty, settings.Notes)
                    Assert.Equal(LauncherSettingsReader.DefaultTrainerDelay, settings.TrainerDelay)
                End Using
            End Using

        End Sub

#End Region

#Region " Optional Values "

        <Fact>
        Public Sub Read_MinimalIni_OptionalValuesAreEmptyNotNothing()

            Dim settings As LauncherSettings = ReadSettings(MinimalIni)

            For Each value As String In {settings.PortraitPath, settings.Version, settings.Notes,
                                         settings.SteamUrl, settings.GamefaqsUrl, settings.PCGamingWikiUrl,
                                         settings.GameConfigDirectory, settings.GameConfigBackupDirectory,
                                         settings.GameSaveDirectory, settings.GameSaveBackupDirectory,
                                         settings.TrainerExecutablePath, settings.XpadderExecutablePath, settings.XpadderProfilePath}
                Assert.NotNull(value)
                Assert.Equal(String.Empty, value)
            Next value

        End Sub

        <Fact>
        Public Sub Read_AllValues_AreRead()

            Dim content As String = String.Join(vbCrLf,
                "[GAME]", "Title=T", "Portrait=cover.png", "GameExec=bin\g.exe", "Version=1.2", "Notes=line1\nline2",
                "[URLS]", "SteamUrl=https://s", "GamefaqsUrl=https://g", "PCGamingWikiUrl=https://p",
                "[CONFIG]", "GameConfigDir=cfg", "GameConfigBackupDir=cfgbak",
                "[SAVEGAME]", "GameSaveDir=save", "GameSaveBackupDir=savebak",
                "[CHEATS]", "TrainerExec=trainer.exe", "TrainerExecDelay=7",
                "[XPADDER]", "XpadderExec=xp.exe", "XpadderProfile=p.xpadderprofile")

            Dim settings As LauncherSettings = ReadSettings(content)

            Assert.Equal("T", settings.Title)
            Assert.Equal(Path.Combine(BaseDirectory, "cover.png"), settings.PortraitPath)
            Assert.Equal(Path.GetFullPath(Path.Combine(BaseDirectory, "bin\g.exe")), settings.GameExecutablePath)
            Assert.Equal("1.2", settings.Version)
            Assert.Equal("line1" & Environment.NewLine & "line2", settings.Notes)
            Assert.Equal("https://s", settings.SteamUrl)
            Assert.Equal("https://g", settings.GamefaqsUrl)
            Assert.Equal("https://p", settings.PCGamingWikiUrl)
            Assert.Equal(Path.Combine(BaseDirectory, "cfg"), settings.GameConfigDirectory)
            Assert.Equal(Path.Combine(BaseDirectory, "cfgbak"), settings.GameConfigBackupDirectory)
            Assert.Equal(Path.Combine(BaseDirectory, "save"), settings.GameSaveDirectory)
            Assert.Equal(Path.Combine(BaseDirectory, "savebak"), settings.GameSaveBackupDirectory)
            Assert.Equal(Path.Combine(BaseDirectory, "trainer.exe"), settings.TrainerExecutablePath)
            Assert.Equal(TimeSpan.FromSeconds(7), settings.TrainerDelay)
            Assert.Equal(Path.Combine(BaseDirectory, "xp.exe"), settings.XpadderExecutablePath)
            Assert.Equal(Path.Combine(BaseDirectory, "p.xpadderprofile"), settings.XpadderProfilePath)

        End Sub

        <Fact>
        Public Sub Read_MissingOptionalSections_UsesDefaults()

            Dim settings As LauncherSettings = ReadSettings(MinimalIni)

            Assert.Equal(LauncherSettingsReader.DefaultTrainerDelay, settings.TrainerDelay)

        End Sub

        <Fact>
        Public Sub Read_QuotedValues_AreUnquoted()

            Dim settings As LauncherSettings = ReadSettings("[GAME]" & vbCrLf & "Title=""My Game""" & vbCrLf & "GameExec=""Game Folder\Game.exe""" & vbCrLf & "Version="" 1.0 """)

            Assert.Equal("My Game", settings.Title)
            Assert.Equal(Path.GetFullPath(Path.Combine(BaseDirectory, "Game Folder\Game.exe")), settings.GameExecutablePath)
            Assert.Equal(" 1.0 ", settings.Version)

        End Sub

        <Fact>
        Public Sub Read_Title_IsRawWithoutMnemonicEscapingOrBackslashReplacement()

            ' Regression: the title was stored already escaped ("&" -> "&&", "\" -> "⧵"), so the window caption
            ' showed "A && B" literally. Escaping is now done only where needed (label text, mutex name).
            Dim settings As LauncherSettings = ReadSettings("[GAME]" & vbCrLf & "Title=Tom & Jerry: A\B" & vbCrLf & "GameExec=g.exe")

            Assert.Equal("Tom & Jerry: A\B", settings.Title)

        End Sub

        <Fact>
        Public Sub Read_EnvironmentVariables_AreExpandedInPathsVersionAndNotes_ButNotInTitleOrUrls()

            Dim variableName As String = $"GAMELAUNCHER_TEST_{Guid.NewGuid():N}"
            Environment.SetEnvironmentVariable(variableName, "Expanded")
            Try
                Dim content As String = String.Join(vbCrLf,
                    "[GAME]", $"Title=%{variableName}%", $"GameExec=%{variableName}%.exe",
                    $"Version=v%{variableName}%", $"Notes=n%{variableName}%",
                    "[URLS]", $"SteamUrl=https://x/%{variableName}%")

                Dim settings As LauncherSettings = ReadSettings(content)

                Assert.Equal($"%{variableName}%", settings.Title)
                Assert.Equal(Path.Combine(BaseDirectory, "Expanded.exe"), settings.GameExecutablePath)
                Assert.Equal("vExpanded", settings.Version)
                Assert.Equal("nExpanded", settings.Notes)
                Assert.Equal($"https://x/%{variableName}%", settings.SteamUrl)
            Finally
                Environment.SetEnvironmentVariable(variableName, Nothing)
            End Try

        End Sub

#End Region

#Region " Required Values "

        <Theory>
        <InlineData("[GAME]" & vbCrLf & "GameExec=g.exe")>
        <InlineData("[GAME]" & vbCrLf & "Title=" & vbCrLf & "GameExec=g.exe")>
        <InlineData("[GAME]" & vbCrLf & "Title =   " & vbCrLf & "GameExec=g.exe")>
        <InlineData("[GAME]" & vbCrLf & "Title="""" " & vbCrLf & "GameExec=g.exe")>
        <InlineData("[OTHER]" & vbCrLf & "Title=T" & vbCrLf & "GameExec=g.exe")>
        Public Sub Read_MissingTitle_ThrowsLauncherSettingsException(content As String)

            Dim ex As LauncherSettingsException = Assert.Throws(Of LauncherSettingsException)(Function() ReadSettings(content))

            Assert.Equal("'Title' value is not specified in 'GameLauncher.ini'.", ex.Message)

        End Sub

        <Theory>
        <InlineData("[GAME]" & vbCrLf & "Title=T")>
        <InlineData("[GAME]" & vbCrLf & "Title=T" & vbCrLf & "GameExec =")>
        <InlineData("[GAME]" & vbCrLf & "Title=T" & vbCrLf & "GameExec=""""")>
        Public Sub Read_MissingGameExec_ThrowsLauncherSettingsException(content As String)

            Dim ex As LauncherSettingsException = Assert.Throws(Of LauncherSettingsException)(Function() ReadSettings(content))

            Assert.Equal("'GameExec' value is not specified in 'GameLauncher.ini'.", ex.Message)

        End Sub

        <Fact>
        Public Sub Read_EmptyIni_ThrowsLauncherSettingsExceptionForTheTitle()

            Assert.Throws(Of LauncherSettingsException)(Function() ReadSettings(String.Empty))

        End Sub

        <Fact>
        Public Sub Read_Nothing_ThrowsArgumentNullException()

            Assert.Throws(Of ArgumentNullException)(Function() LauncherSettingsReader.Read(Nothing, BaseDirectory))

        End Sub

#End Region

#Region " TrainerExecDelay "

        <Theory>
        <InlineData("0", 0)>
        <InlineData("2", 2)>
        <InlineData(" 10 ", 10)>
        <InlineData("3600", 3600)>
        Public Sub ParseTrainerDelay_ValidSeconds_ReturnsTheDelay(value As String, expectedSeconds As Integer)

            Assert.Equal(TimeSpan.FromSeconds(expectedSeconds), LauncherSettingsReader.ParseTrainerDelay(value))

        End Sub

        <Theory>
        <InlineData(Nothing)>
        <InlineData("")>
        <InlineData("   ")>
        Public Sub ParseTrainerDelay_Empty_ReturnsTheDefaultDelay(value As String)

            Assert.Equal(LauncherSettingsReader.DefaultTrainerDelay, LauncherSettingsReader.ParseTrainerDelay(value))

        End Sub

        <Theory>
        <InlineData("-1")>
        <InlineData("+5")>
        <InlineData("2.5")>
        <InlineData("2,5")>
        <InlineData("1e3")>
        <InlineData("abc")>
        <InlineData("3601")>
        <InlineData("99999999999")>
        Public Sub ParseTrainerDelay_InvalidValue_ThrowsLauncherSettingsException(value As String)

            Dim ex As LauncherSettingsException = Assert.Throws(Of LauncherSettingsException)(Function() LauncherSettingsReader.ParseTrainerDelay(value))

            Assert.Contains("TrainerExecDelay", ex.Message)

        End Sub

        <Fact>
        Public Sub Read_TrainerExecDelay_IsReadFromTheIni()

            ' Regression: TrainerExecDelay existed in the INI template but was never read
            ' (the "Run everything" button always waited the hard-coded 2 seconds).
            Dim settings As LauncherSettings = ReadSettings(MinimalIni & vbCrLf & "[CHEATS]" & vbCrLf & "TrainerExecDelay=15")

            Assert.Equal(TimeSpan.FromSeconds(15), settings.TrainerDelay)

        End Sub

#End Region

#Region " GetValue "

        <Fact>
        Public Sub GetValue_MissingSectionOrKey_ReturnsEmpty()

            Dim sections As IniSectionCollection = IniParser.Parse("[A]" & vbCrLf & "k= v ")

            Assert.Equal("v", LauncherSettingsReader.GetValue(sections, "a", "K"))
            Assert.Equal(String.Empty, LauncherSettingsReader.GetValue(sections, "A", "missing"))
            Assert.Equal(String.Empty, LauncherSettingsReader.GetValue(sections, "missing", "k"))

        End Sub

#End Region

    End Class

End Namespace

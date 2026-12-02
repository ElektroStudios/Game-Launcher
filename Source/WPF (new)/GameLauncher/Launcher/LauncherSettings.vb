' ***********************************************************************
' Modified : 12-November-2026
' ***********************************************************************

#Region " Option Statements "

Option Strict On
Option Explicit On
Option Infer Off

#End Region

#Region " LauncherSettings "

Namespace Launcher

    ''' <summary>
    ''' The launcher settings read from "GameLauncher.ini" (see <see cref="LauncherSettingsReader"/>).
    ''' <para></para>
    ''' Optional values that are not specified in the INI file are <see cref="String.Empty"/>, never <see langword="Nothing"/>.
    ''' All the paths are absolute.
    ''' </summary>
    Friend NotInheritable Class LauncherSettings

#Region " [GAME] "

        ''' <summary>Gets or sets the game title (required). This is the raw title, without mnemonic escaping.</summary>
        Friend Property Title As String = String.Empty

        ''' <summary>Gets or sets the full path of the portrait (cover) image.</summary>
        Friend Property PortraitPath As String = String.Empty

        ''' <summary>Gets or sets the full path of the game executable (required).</summary>
        Friend Property GameExecutablePath As String = String.Empty

        ''' <summary>Gets or sets the game version text.</summary>
        Friend Property Version As String = String.Empty

        ''' <summary>Gets or sets the game notes, with the line break placeholders already converted.</summary>
        Friend Property Notes As String = String.Empty

#End Region

#Region " [URLS] "

        ''' <summary>Gets or sets the Steam store URL.</summary>
        Friend Property SteamUrl As String = String.Empty

        ''' <summary>Gets or sets the GameFAQs URL.</summary>
        Friend Property GamefaqsUrl As String = String.Empty

        ''' <summary>Gets or sets the PCGamingWiki URL.</summary>
        Friend Property PCGamingWikiUrl As String = String.Empty

#End Region

#Region " [CONFIG] / [SAVEGAME] "

        ''' <summary>Gets or sets the full path of the game config directory.</summary>
        Friend Property GameConfigDirectory As String = String.Empty

        ''' <summary>Gets or sets the full path of the game config backup directory.</summary>
        Friend Property GameConfigBackupDirectory As String = String.Empty

        ''' <summary>Gets or sets the full path of the savegame directory.</summary>
        Friend Property GameSaveDirectory As String = String.Empty

        ''' <summary>Gets or sets the full path of the savegame backup directory.</summary>
        Friend Property GameSaveBackupDirectory As String = String.Empty

#End Region

#Region " [CHEATS] / [XPADDER] "

        ''' <summary>Gets or sets the full path of the trainer executable.</summary>
        Friend Property TrainerExecutablePath As String = String.Empty

        ''' <summary>Gets or sets the delay before running the trainer with the "Run everything" button.</summary>
        Friend Property TrainerDelay As TimeSpan = LauncherSettingsReader.DefaultTrainerDelay

        ''' <summary>Gets or sets the full path of the Xpadder executable.</summary>
        Friend Property XpadderExecutablePath As String = String.Empty

        ''' <summary>Gets or sets the full path of the Xpadder profile.</summary>
        Friend Property XpadderProfilePath As String = String.Empty

#End Region

    End Class

End Namespace

#End Region

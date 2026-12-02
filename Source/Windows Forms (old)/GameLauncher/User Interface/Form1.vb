' ***********************************************************************
' Modified : 12-November-2026
' ***********************************************************************

#Region " Option Statements "

Option Strict On
Option Explicit On
Option Infer Off

#End Region

#Region " Imports "

Imports System.Windows.Forms

Imports IniFiles
Imports Launcher
Imports UI.Components

#End Region

''' <summary>
''' The launcher main window.
''' </summary>
Public NotInheritable Class Form1 : Inherits Form

#Region " Private Fields "

    ''' <summary>
    ''' The window caption used in every message box.
    ''' </summary>
    Private Const MessageBoxCaption As String = "Game Launcher"

    ''' <summary>
    ''' Indicates whether this instance created the single-instance mutex.
    ''' </summary>
    Private isMutexCreated As Boolean

    ''' <summary>
    ''' The single-instance mutex (one launcher instance per game title).
    ''' </summary>
    Private mutex As Mutex

    ''' <summary>
    ''' The settings read from "GameLauncher.ini".
    ''' </summary>
    Private settings As New LauncherSettings()

#End Region

#Region " P/Invoking "

    ''' <summary>
    ''' Destroys an icon and frees any memory the icon occupied.
    ''' </summary>
    ''' <param name="hIcon">A handle to the icon to be destroyed.</param>
    ''' <returns><see langword="True"/> on success.</returns>
    <DllImport("user32.dll", SetLastError:=True)>
    Private Shared Function DestroyIcon(ByVal hIcon As IntPtr) As <MarshalAs(UnmanagedType.Bool)> Boolean
    End Function

#End Region

#Region " Constructors "

    ''' <summary>
    ''' Initializes a new instance of the <see cref="Form1"/> class.
    ''' </summary>
    Public Sub New()

        ' This call is required by the designer.
        Me.InitializeComponent()

        ' Add any initialization after the InitializeComponent() call.
        Me.Opacity = 0
        Me.ShowInTaskbar = False

    End Sub

#End Region

#Region " User Interface "

    ''' <summary>
    ''' Handles the <see cref="Form.Load"/> event of the form.
    ''' </summary>
    Private Sub Form1_Load(ByVal sender As Object, ByVal e As EventArgs) Handles MyBase.Load

        Me.LoadIniValues()

        ' Avoid multiple instances for the same game.
        Me.mutex = New Mutex(initiallyOwned:=True, name:=LauncherText.GetMutexName(Me.settings.Title), createdNew:=Me.isMutexCreated)
        If Not Me.isMutexCreated Then
            Me.Close()
        End If

    End Sub

    ''' <summary>
    ''' Handles the <see cref="Form.Shown"/> event of the form.
    ''' </summary>
    Private Sub Form1_Shown(ByVal sender As Object, ByVal e As EventArgs) Handles MyBase.Shown

        Me.SuspendLayout()

        Me.SetUserInterfaceValues()

        If Me.PictureBox_Portrait.BackgroundImage IsNot Nothing Then
            Me.SetWindowIcon(Me.PictureBox_Portrait.BackgroundImage)
        End If

        Me.ShowInTaskbar = True
        Me.Opacity = 1

        Me.Update()
        Me.ResumeLayout(performLayout:=False)

    End Sub

    ''' <summary>
    ''' Handles the <see cref="Form.FormClosed"/> event of the form.
    ''' </summary>
    Private Sub Form1_FormClosed(ByVal sender As Object, ByVal e As FormClosedEventArgs) Handles MyBase.FormClosed

        If (Me.mutex IsNot Nothing) Then
            If Me.isMutexCreated Then
                Me.mutex.ReleaseMutex()
            End If
            Me.mutex.Dispose()
            Me.mutex = Nothing
        End If

    End Sub

    ''' <summary>
    ''' Draws the border of the portrait picture box.
    ''' </summary>
    Private Sub ChangePictureBoxBorderColor(ByVal sender As Object, ByVal e As PaintEventArgs) Handles PictureBox_Portrait.Paint

        ControlPaint.DrawBorder(e.Graphics, Me.PictureBox_Portrait.ClientRectangle, Color.FromArgb(255, 62, 62, 66), ButtonBorderStyle.Solid)

    End Sub

    ''' <summary>
    ''' Handles the <see cref="Control.Click"/> event of the portrait picture box.
    ''' </summary>
    Private Sub PictureBox_Portrait_Click(sender As Object, e As EventArgs) Handles PictureBox_Portrait.Click

        If Me.PictureBox_Portrait.BackgroundImage IsNot Nothing Then
            Using fpic As New DevFloatingPicture(Me.PictureBox_Portrait.BackgroundImage)
                fpic.ImageBorder = True
                fpic.ImageBorderColor = Color.Black
                fpic.ImageBorderSize = 2
                fpic.ImageLayout = ImageLayout.Zoom
                fpic.FitBoundsToWorkingArea = False
                fpic.CloseOnEscapeKey = True
                fpic.CloseOnLeftMouseClick = True
                fpic.ShowDialog()
            End Using

            Me.Activate()
        End If

    End Sub

#End Region

#Region " INI Get Values / Set Values "

    ''' <summary>
    ''' Reads "GameLauncher.ini" and applies the values that must be set before the window is shown.
    ''' On any error, shows a message box and terminates the application.
    ''' </summary>
    Private Sub LoadIniValues()

        Dim baseDirectory As String = Environment.CurrentDirectory
        Dim iniPath As String = Path.Combine(baseDirectory, LauncherSettingsReader.IniFileName)

        If Not File.Exists(iniPath) Then
            Me.ShowError($"'{LauncherSettingsReader.IniFileName}' not found.")
            Environment.Exit(1)
        End If

        Try
            ' Read-only access: the launcher never writes the INI file, and it must not lock it.
            Using ini As New IniFile(iniPath, Encoding.Default, FileAccess.Read)
                Me.settings = LauncherSettingsReader.Read(ini.Sections, baseDirectory)
            End Using

        Catch ex As IniFormatException
            Me.ShowError($"'{LauncherSettingsReader.IniFileName}' is malformed.{Environment.NewLine}{Environment.NewLine}{ex.Message}")
            Environment.Exit(1)

        Catch ex As LauncherSettingsException
            Me.ShowError(ex.Message)
            Environment.Exit(1)

        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            Me.ShowError($"Error reading '{LauncherSettingsReader.IniFileName}': {ex.Message}")
            Environment.Exit(1)

        End Try

        ' Game Version
        If (Me.settings.Version.Length <> 0) Then
            Me.Label_version.Text = $"Game version: {Me.settings.Version}"
            Me.Label_version.ForeColor = Color.FromKnownColor(KnownColor.WhiteSmoke)
        End If

        ' Notes
        If (Me.settings.Notes.Length <> 0) Then
            Me.Button_Notes.Enabled = True
            AddHandler Me.Button_Notes.Click,
                Sub()
                    MessageBox.Show(Me, Me.settings.Notes, "Game notes", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End Sub
        Else
            Me.Button_Notes.BackColor = Color.FromArgb(62, 62, 62)
            Me.Button_Notes.Enabled = False
        End If

        ' Section icons
        If (Me.settings.TrainerExecutablePath.Length <> 0) Then
            Me.PictureBox5.BackgroundImage = My.Resources.Folder4
        End If

        If (Me.settings.GameConfigDirectory.Length <> 0) OrElse (Me.settings.GameConfigBackupDirectory.Length <> 0) Then
            Me.PictureBox1.BackgroundImage = My.Resources.Folder6
        End If

        If (Me.settings.GameSaveDirectory.Length <> 0) OrElse (Me.settings.GameSaveBackupDirectory.Length <> 0) Then
            Me.PictureBox4.BackgroundImage = My.Resources.Folder7
        End If

        If (Me.settings.XpadderExecutablePath.Length <> 0) OrElse (Me.settings.XpadderProfilePath.Length <> 0) Then
            Me.PictureBox2.BackgroundImage = My.Resources.output_onlinepngtools_removebg_preview2
        End If

        ' URLS
        Me.Button_steam_url.Tag = Me.settings.SteamUrl
        Me.Button_gamefaqs_url.Tag = Me.settings.GamefaqsUrl
        Me.Button_pcgamingwiki_url.Tag = Me.settings.PCGamingWikiUrl

        Me.Button_steam_url.Enabled = (Me.settings.SteamUrl.Length <> 0)
        Me.Button_gamefaqs_url.Enabled = (Me.settings.GamefaqsUrl.Length <> 0)
        Me.Button_pcgamingwiki_url.Enabled = (Me.settings.PCGamingWikiUrl.Length <> 0)

    End Sub

    ''' <summary>
    ''' Applies the settings to the user interface controls.
    ''' </summary>
    Private Sub SetUserInterfaceValues()

        ' The window title does not process mnemonics, so the "&" characters are only escaped in the label.
        Me.Text = $"{Me.settings.Title} | Game Launcher"

        ' GAME
        Me.Label_Title.Text = LauncherText.EscapeMnemonics(Me.settings.Title)
        Me.PictureBox_Portrait.BackgroundImage = LoadPortrait(Me.settings.PortraitPath)
        Me.Label_GameExecutable.Tag = Me.settings.GameExecutablePath
        Me.Label_GameExecutable.Enabled = (Me.settings.GameExecutablePath.Length <> 0)

        ' CHEATS
        Dim hasTrainer As Boolean = (Me.settings.TrainerExecutablePath.Length <> 0)
        Me.Label_TrainerExecutable.Tag = Me.settings.TrainerExecutablePath
        Me.Label_TrainerExecutable.Enabled = hasTrainer
        Me.Button_OpenTrainerExecutable.Enabled = hasTrainer
        Me.Button_RunTrainer.Enabled = hasTrainer

        ' CONFIG
        Me.Label_ConfigDir.Tag = Me.settings.GameConfigDirectory
        Me.Label_ConfigBackupDir.Tag = Me.settings.GameConfigBackupDirectory
        Me.Label_ConfigDir.Enabled = (Me.settings.GameConfigDirectory.Length <> 0)
        Me.Label_ConfigBackupDir.Enabled = (Me.settings.GameConfigBackupDirectory.Length <> 0)
        Me.Button_OpenGameConfig.Enabled = (Me.settings.GameConfigDirectory.Length <> 0)
        Me.Button_OpenGameConfigBackup.Enabled = (Me.settings.GameConfigBackupDirectory.Length <> 0)

        ' SAVEGAME
        Me.Label_SavegameDir.Tag = Me.settings.GameSaveDirectory
        Me.Label_SavegameBackupDir.Tag = Me.settings.GameSaveBackupDirectory
        Me.Label_SavegameDir.Enabled = (Me.settings.GameSaveDirectory.Length <> 0)
        Me.Label_SavegameBackupDir.Enabled = (Me.settings.GameSaveBackupDirectory.Length <> 0)
        Me.Button_OpenSavegameDir.Enabled = (Me.settings.GameSaveDirectory.Length <> 0)
        Me.Button_OpenSavegameBackupDir.Enabled = (Me.settings.GameSaveBackupDirectory.Length <> 0)

        ' XPADDER
        Dim hasXpadder As Boolean = (Me.settings.XpadderExecutablePath.Length <> 0)
        Me.Label_XpadderExecutable.Tag = Me.settings.XpadderExecutablePath
        Me.Label_XpadderProfile.Tag = Me.settings.XpadderProfilePath
        Me.Label_XpadderExecutable.Enabled = hasXpadder
        Me.Label_XpadderProfile.Enabled = (Me.settings.XpadderProfilePath.Length <> 0)
        Me.Button_OpenXpadderProfile.Enabled = (Me.settings.XpadderProfilePath.Length <> 0)
        Me.Button_OpenXpadderExecutable.Enabled = hasXpadder
        Me.Button_RunXpadder.Enabled = hasXpadder

    End Sub

#End Region

#Region " Hyperlinks "

    ''' <summary>
    ''' Opens the URL stored in the <see cref="Control.Tag"/> of the clicked URL button.
    ''' </summary>
    Private Sub Button_steam_url_Click(sender As Object, e As EventArgs) _
        Handles Button_steam_url.Click,
                Button_gamefaqs_url.Click,
                Button_pcgamingwiki_url.Click

        Dim url As String = CStr(DirectCast(sender, Button).Tag)
        If String.IsNullOrEmpty(url) Then
            Exit Sub
        End If

        Try
            Process.Start(url)?.Dispose()
        Catch ex As Exception When TypeOf ex Is Win32Exception OrElse TypeOf ex Is InvalidOperationException OrElse TypeOf ex Is FileNotFoundException
            Me.ShowError($"Cannot open the URL: {url}{Environment.NewLine}{Environment.NewLine}{ex.Message}")
        End Try

    End Sub

#End Region

#Region " Buttons - Run "

    ''' <summary>
    ''' Handles the Click event of the "Run game" button.
    ''' </summary>
    Private Sub Button_RunGameExecutable_Click(sender As Object, e As EventArgs) _
    Handles Button_RunGameExecutable.Click

        If Not Me.EnsureGameExecutableExists() Then
            Exit Sub
        End If

        Me.UpdateConfigDir()
        Me.UpdateSavegameDir()
        Me.RunGame()

    End Sub

    ''' <summary>
    ''' Handles the Click event of the "Run trainer" button.
    ''' </summary>
    Private Sub Button_RunTrainer_Click(sender As Object, e As EventArgs) _
    Handles Button_RunTrainer.Click

        Me.RunTrainer(TimeSpan.Zero)

    End Sub

    ''' <summary>
    ''' Handles the Click event of the "Run everything" button.
    ''' </summary>
    Private Sub Button_RunEverything_Click(sender As Object, e As EventArgs) _
    Handles Button_RunEverything.Click

        ' Validate the game first: do not start Xpadder and the trainer for a game that cannot be started.
        If Not Me.EnsureGameExecutableExists() Then
            Exit Sub
        End If

        Me.UpdateConfigDir()
        Me.UpdateSavegameDir()
        Me.RunXpadder()
        Me.RunTrainer(Me.settings.TrainerDelay)
        Me.RunGame()

    End Sub

    ''' <summary>
    ''' Handles the Click event of the "Run Xpadder" button.
    ''' </summary>
    Private Sub Button_RunXpadder_Click(sender As Object, e As EventArgs) Handles Button_RunXpadder.Click

        Me.RunXpadder()

    End Sub

    ''' <summary>
    ''' Shows an error if the game executable does not exist.
    ''' </summary>
    ''' <returns><see langword="True"/> if the game executable exists; otherwise, <see langword="False"/>.</returns>
    Private Function EnsureGameExecutableExists() As Boolean

        If File.Exists(Me.settings.GameExecutablePath) Then
            Return True
        End If

        Me.ShowError($"Game executable not found: {Me.settings.GameExecutablePath}")
        Return False

    End Function

    ''' <summary>
    ''' Runs Xpadder (if specified) with the specified profile.
    ''' </summary>
    Private Sub RunXpadder()

        Dim xpadderExec As String = Me.settings.XpadderExecutablePath
        Dim xpadderProfile As String = Me.settings.XpadderProfilePath

        If String.IsNullOrEmpty(xpadderExec) Then
            Exit Sub
        End If

        If Not File.Exists(xpadderExec) Then
            Me.ShowError($"Xpadder executable not found: {xpadderExec}")
            Exit Sub
        End If

        If Not String.IsNullOrEmpty(xpadderProfile) AndAlso Not File.Exists(xpadderProfile) Then
            Me.ShowError($"Xpadder profile not found: {xpadderProfile}")
            Exit Sub
        End If

        Task.Run(
            Sub()
                Try
                    Dim file As New FileInfo(xpadderExec)
                    Using p As New Process()
                        p.StartInfo.FileName = file.FullName
                        p.StartInfo.Arguments = If(String.IsNullOrEmpty(xpadderProfile), "", $"""{xpadderProfile}""")
                        p.StartInfo.WorkingDirectory = file.DirectoryName
                        p.Start()
                    End Using
                Catch ex As Exception
                    Me.ShowErrorFromBackgroundThread(ex.Message)
                End Try
            End Sub)

    End Sub

    ''' <summary>
    ''' Runs the game, disables the run buttons while it is running, and kills the trainer when it exits.
    ''' </summary>
    Private Sub RunGame()

        Dim gameExec As String = Me.settings.GameExecutablePath

        For Each bt As Button In Me.Panel_RunEverything.Controls.OfType(Of Button)
            bt.Cursor = Cursors.No
            bt.Enabled = False
        Next bt
        Me.Refresh()

        Dim t As Task = Task.Run(
            Sub()
                Try
                    Dim file As New FileInfo(gameExec)
                    Using p As New Process()
                        p.StartInfo.FileName = file.FullName
                        p.StartInfo.WorkingDirectory = file.DirectoryName
                        p.Start()
                        Me.Invoke(
                            Sub()
                                Me.Label_GameIsRunning.Text = "Game is running"
                                Me.Label_GameIsRunning.ForeColor = Color.LimeGreen
                            End Sub)
                        p.WaitForExit()
                    End Using
                Catch ex As Exception
                    Me.ShowErrorFromBackgroundThread(ex.Message)
                End Try
            End Sub)

        t.ContinueWith(
            Sub(previous As Task)
                Me.KillTrainer()

                If Me.IsDisposed OrElse Not Me.IsHandleCreated Then
                    Exit Sub ' The launcher window was closed while the game was running.
                End If

                Me.BeginInvoke(
                    Sub()
                        Me.Label_GameIsRunning.Text = "Game is not running"
                        Me.Label_GameIsRunning.ForeColor = Color.Crimson

                        For Each bt As Button In Me.Panel_RunEverything.Controls.OfType(Of Button)
                            bt.Cursor = Cursors.Hand
                            bt.Enabled = True
                        Next bt

                        Me.Refresh()
                    End Sub)
            End Sub)

    End Sub

    ''' <summary>
    ''' Runs the trainer (if specified) after the specified delay.
    ''' </summary>
    ''' <param name="delay">The delay before running the trainer.</param>
    Private Sub RunTrainer(ByVal delay As TimeSpan)

        Dim trainerExec As String = Me.settings.TrainerExecutablePath

        If String.IsNullOrWhiteSpace(trainerExec) Then
            Exit Sub
        End If

        If Not File.Exists(trainerExec) Then
            Me.ShowError($"Trainer executable not found: {trainerExec}")
            Exit Sub
        End If

        Task.Run(
            Sub()
                Thread.Sleep(delay)
                Try
                    Dim file As New FileInfo(trainerExec)
                    Using p As New Process()
                        p.StartInfo.FileName = file.FullName
                        p.StartInfo.WorkingDirectory = file.DirectoryName
                        p.Start()
                    End Using
                Catch ex As Exception
                    Me.ShowErrorFromBackgroundThread(ex.Message)
                End Try
            End Sub)

    End Sub

    ''' <summary>
    ''' Kills the running trainer processes (if a trainer is specified).
    ''' This method can be called from any thread.
    ''' </summary>
    Private Sub KillTrainer()

        If String.IsNullOrWhiteSpace(Me.settings.TrainerExecutablePath) Then
            Exit Sub
        End If

        For Each p As Process In Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Me.settings.TrainerExecutablePath))
            Using p
                Try
                    p.Kill()
                Catch ex As InvalidOperationException
                    ' The process already exited.
                Catch ex As Win32Exception
                    Me.ShowErrorFromBackgroundThread($"Cannot close the trainer: {ex.Message}")
                End Try
            End Using
        Next p

    End Sub

#End Region

#Region " Buttons - Open File/Dir "

    ''' <summary>
    ''' Handles the Click event of the "Open game executable" button.
    ''' </summary>
    Private Sub Button_OpenGameExecutable_Click(sender As Object, e As EventArgs) Handles Button_OpenGameExecutable.Click
        Me.SelectFileInExplorer(Me.settings.GameExecutablePath, "Game executable")
    End Sub

    ''' <summary>
    ''' Handles the Click event of the "Open trainer executable" button.
    ''' </summary>
    Private Sub Button_OpenTrainerExecutable_Click(sender As Object, e As EventArgs) Handles Button_OpenTrainerExecutable.Click
        Me.SelectFileInExplorer(Me.settings.TrainerExecutablePath, "Trainer executable")
    End Sub

    ''' <summary>
    ''' Handles the Click event of the "Open Xpadder executable" button.
    ''' </summary>
    Private Sub Button_OpenXpadderExecutable_Click(sender As Object, e As EventArgs) Handles Button_OpenXpadderExecutable.Click
        Me.SelectFileInExplorer(Me.settings.XpadderExecutablePath, "Xpadder executable")
    End Sub

    ''' <summary>
    ''' Handles the Click event of the "Open Xpadder profile" button.
    ''' </summary>
    Private Sub Button_OpenXpadderProfile_Click(sender As Object, e As EventArgs) Handles Button_OpenXpadderProfile.Click
        Me.SelectFileInExplorer(Me.settings.XpadderProfilePath, "Xpadder profile")
    End Sub

    ''' <summary>
    ''' Handles the Click event of the "Open game config directory" button.
    ''' </summary>
    Private Sub Button_OpenGameConfig_Click(sender As Object, e As EventArgs) Handles Button_OpenGameConfig.Click
        Me.OpenDataDirectory(Me.settings.GameConfigDirectory, Me.settings.GameConfigBackupDirectory, "Game config", "config")
    End Sub

    ''' <summary>
    ''' Handles the Click event of the "Open game config backup directory" button.
    ''' </summary>
    Private Sub Button_OpenGameConfigBackup_Click(sender As Object, e As EventArgs) Handles Button_OpenGameConfigBackup.Click
        Me.OpenDirectoryInExplorer(Me.settings.GameConfigBackupDirectory, "Game config backup")
    End Sub

    ''' <summary>
    ''' Handles the Click event of the "Open savegame directory" button.
    ''' </summary>
    Private Sub Button_OpenSavegameDir_Click(sender As Object, e As EventArgs) Handles Button_OpenSavegameDir.Click
        Me.OpenDataDirectory(Me.settings.GameSaveDirectory, Me.settings.GameSaveBackupDirectory, "Savegame", "savegame")
    End Sub

    ''' <summary>
    ''' Handles the Click event of the "Open savegame backup directory" button.
    ''' </summary>
    Private Sub Button_OpenSavegameBackupDir_Click(sender As Object, e As EventArgs) Handles Button_OpenSavegameBackupDir.Click
        Me.OpenDirectoryInExplorer(Me.settings.GameSaveBackupDirectory, "Savegame backup")
    End Sub

    ''' <summary>
    ''' Opens Windows Explorer with the specified file selected.
    ''' </summary>
    ''' <param name="filePath">The file path.</param>
    ''' <param name="description">The file description, used in the error message (e.g. "Game executable").</param>
    Private Sub SelectFileInExplorer(ByVal filePath As String, ByVal description As String)

        If Not File.Exists(filePath) Then
            Me.ShowError($"{description} not found: {filePath}")
            Exit Sub
        End If

        Try
            Process.Start("explorer.exe", $"/Select,""{filePath}""")?.Dispose()
        Catch ex As Exception When TypeOf ex Is Win32Exception OrElse TypeOf ex Is InvalidOperationException
            Me.ShowError(ex.Message)
        End Try

    End Sub

    ''' <summary>
    ''' Opens the specified directory in Windows Explorer.
    ''' </summary>
    ''' <param name="directoryPath">The directory path.</param>
    ''' <param name="description">The directory description, used in the error message (e.g. "Savegame backup").</param>
    Private Sub OpenDirectoryInExplorer(ByVal directoryPath As String, ByVal description As String)

        If Not Directory.Exists(directoryPath) Then
            Me.ShowError($"{description} directory not found: {directoryPath}")
            Exit Sub
        End If

        Try
            Process.Start("explorer.exe", $"""{directoryPath}""")?.Dispose()
        Catch ex As Exception When TypeOf ex Is Win32Exception OrElse TypeOf ex Is InvalidOperationException
            Me.ShowError(ex.Message)
        End Try

    End Sub

    ''' <summary>
    ''' Opens a game data directory (config or savegame) in Windows Explorer, offering to create it if it does not exist,
    ''' or explains why it is not specified.
    ''' </summary>
    ''' <param name="dataDirectory">The game data directory.</param>
    ''' <param name="backupDirectory">The game data backup directory.</param>
    ''' <param name="title">The capitalized directory description (e.g. "Game config").</param>
    ''' <param name="kind">The lowercase data kind (e.g. "config").</param>
    Private Sub OpenDataDirectory(ByVal dataDirectory As String, ByVal backupDirectory As String, ByVal title As String, ByVal kind As String)

        If (dataDirectory.Length <> 0) Then

            If Not Directory.Exists(dataDirectory) Then
                Dim dlgResult As DialogResult = MessageBox.Show(Me, $"{title} directory not found: {dataDirectory}{Environment.NewLine}{Environment.NewLine}Do you want to create the folder?",
                                                                MessageBoxCaption, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning)
                If (dlgResult <> DialogResult.Yes) Then
                    Exit Sub
                End If

                Try
                    Directory.CreateDirectory(dataDirectory)
                Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                    Me.ShowError($"Error: {ex.Message}")
                    Exit Sub
                End Try
            End If

            Me.OpenDirectoryInExplorer(dataDirectory, title)

        ElseIf (backupDirectory.Length <> 0) AndAlso Directory.Exists(backupDirectory) Then
            MessageBox.Show(Me, $"{title} directory path is not specified in the INI file, but the {kind} backup directory was found...{Environment.NewLine}{Environment.NewLine}" &
                                $"This usually means that the {kind} directory is located within the game directory (inside the RAR file to be extracted.)",
                            MessageBoxCaption, MessageBoxButtons.OK, MessageBoxIcon.Information)

        ElseIf (backupDirectory.Length <> 0) Then
            Me.ShowError($"{title} directory path is not specified in the INI file, and the {kind} backup directory was not found: {backupDirectory}")

        Else
            MessageBox.Show(Me, $"{title} directory path and {kind} backup directory path are not specified in the INI file.{Environment.NewLine}{Environment.NewLine}" &
                                $"In some circumstances this could mean that the game uses the Windows Registry to store {kind} data.",
                            MessageBoxCaption, MessageBoxButtons.OK, MessageBoxIcon.Information)

        End If

    End Sub

#End Region

#Region " Config / Savegame "

    ''' <summary>
    ''' Restores the missing game config files from the config backup directory.
    ''' </summary>
    Private Sub UpdateConfigDir()

        Me.RestoreMissingFiles(Me.settings.GameConfigBackupDirectory, Me.settings.GameConfigDirectory, "game config")

    End Sub

    ''' <summary>
    ''' Restores the missing savegame files from the savegame backup directory.
    ''' </summary>
    Private Sub UpdateSavegameDir()

        Me.RestoreMissingFiles(Me.settings.GameSaveBackupDirectory, Me.settings.GameSaveDirectory, "savegame")

    End Sub

    ''' <summary>
    ''' Copies the files that are missing in the target directory from the backup directory,
    ''' when both are specified and the backup directory exists.
    ''' </summary>
    ''' <param name="backupDirectory">The backup directory.</param>
    ''' <param name="targetDirectory">The target directory.</param>
    ''' <param name="kind">The data kind, used in the error message (e.g. "savegame").</param>
    Private Sub RestoreMissingFiles(ByVal backupDirectory As String, ByVal targetDirectory As String, ByVal kind As String)

        If (targetDirectory.Length = 0) OrElse (backupDirectory.Length = 0) OrElse Not Directory.Exists(backupDirectory) Then
            Exit Sub
        End If

        Try
            DirectoryMirror.CopyMissingFiles(backupDirectory, targetDirectory)

        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is ArgumentException
            Me.ShowError($"Error trying to copy {kind} backup files: {ex.Message}")

        End Try

    End Sub

#End Region

#Region " Button Images "

    ''' <summary>
    ''' Updates the Steam button image when its enabled state changes.
    ''' </summary>
    Private Sub Button_steam_url_EnabledChanged(sender As Object, e As EventArgs) Handles Button_steam_url.EnabledChanged

        Dim bt As Button = DirectCast(sender, Button)
        bt.BackgroundImage = If(bt.Enabled, My.Resources.Steam_logo, My.Resources.Steam_logo_grey)

    End Sub

    ''' <summary>
    ''' Updates the GameFAQs button image when its enabled state changes.
    ''' </summary>
    Private Sub Button_gamefaqs_url_EnabledChanged(sender As Object, e As EventArgs) Handles Button_gamefaqs_url.EnabledChanged

        Dim bt As Button = DirectCast(sender, Button)
        bt.BackgroundImage = If(bt.Enabled, My.Resources.gamefaqs_logo, My.Resources.gamefaqs_logo_grey)

    End Sub

    ''' <summary>
    ''' Updates the PCGamingWiki button image when its enabled state changes.
    ''' </summary>
    Private Sub Button_PCGamingWiki_url_EnabledChanged(sender As Object, e As EventArgs) Handles Button_pcgamingwiki_url.EnabledChanged

        Dim bt As Button = DirectCast(sender, Button)
        bt.BackgroundImage = If(bt.Enabled, My.Resources.PCGamingWiki_Logo, My.Resources.PCGamingWiki_Logo_grey)

    End Sub

    ''' <summary>
    ''' Updates the "open file/directory" button images when their enabled state changes.
    ''' </summary>
    Private Sub Button_run_EnabledChanged(sender As Object, e As EventArgs) _
    Handles Button_OpenGameConfig.EnabledChanged, Button_OpenGameConfigBackup.EnabledChanged,
            Button_OpenGameExecutable.EnabledChanged, Button_OpenSavegameBackupDir.EnabledChanged,
            Button_OpenSavegameDir.EnabledChanged,
            Button_OpenTrainerExecutable.EnabledChanged, Button_OpenXpadderExecutable.EnabledChanged,
            Button_OpenXpadderProfile.EnabledChanged

        Dim bt As Button = DirectCast(sender, Button)
        bt.BackgroundImage = If(bt.Enabled, My.Resources.Directory, My.Resources.Directory_grey)

    End Sub

    ''' <summary>
    ''' Updates the "run" button images when their enabled state changes.
    ''' </summary>
    Private Sub Button_open_EnabledChanged(sender As Object, e As EventArgs) _
    Handles Button_RunGameExecutable.EnabledChanged,
            Button_RunTrainer.EnabledChanged, Button_RunXpadder.EnabledChanged

        Dim bt As Button = DirectCast(sender, Button)
        bt.BackgroundImage = If(bt.Enabled, My.Resources.Execute, My.Resources.Execute_grey)

    End Sub

#End Region

#Region " Private Methods "

    ''' <summary>
    ''' Shows an error message box owned by this window. Must be called from the UI thread.
    ''' </summary>
    ''' <param name="message">The error message.</param>
    Private Sub ShowError(ByVal message As String)

        MessageBox.Show(Me, message, MessageBoxCaption, MessageBoxButtons.OK, MessageBoxIcon.Error)

    End Sub

    ''' <summary>
    ''' Shows an error message box from a background thread, marshaling the call to the UI thread.
    ''' <para></para>
    ''' Calling <c>MessageBox.Show(Me, ...)</c> directly from a background thread accesses <c>Me.Handle</c> cross-thread
    ''' (InvalidOperationException in Debug builds), so the error was lost inside the faulted task.
    ''' </summary>
    ''' <param name="message">The error message.</param>
    Private Sub ShowErrorFromBackgroundThread(ByVal message As String)

        If Me.IsDisposed OrElse Not Me.IsHandleCreated Then
            MessageBox.Show(message, MessageBoxCaption, MessageBoxButtons.OK, MessageBoxIcon.Error)
        Else
            Me.BeginInvoke(Sub() Me.ShowError(message))
        End If

    End Sub

    ''' <summary>
    ''' Loads the portrait image without locking the file.
    ''' </summary>
    ''' <param name="portraitPath">The portrait path. Can be empty.</param>
    ''' <returns>The image, or <see langword="Nothing"/> if the path is empty or the image cannot be loaded.</returns>
    Private Shared Function LoadPortrait(ByVal portraitPath As String) As Image

        If String.IsNullOrEmpty(portraitPath) OrElse Not File.Exists(portraitPath) Then
            Return Nothing
        End If

        Try
            Using img As Image = Image.FromFile(portraitPath)
                Return New Bitmap(img)
            End Using
        Catch ex As Exception When TypeOf ex Is OutOfMemoryException OrElse TypeOf ex Is IOException OrElse TypeOf ex Is ArgumentException
            ' OutOfMemoryException: not a valid image file. The portrait is optional, so it is just not shown.
            Return Nothing
        End Try

    End Function

    ''' <summary>
    ''' Sets the window icon from an image, releasing the native icon handle.
    ''' </summary>
    ''' <param name="img">The image.</param>
    Private Sub SetWindowIcon(ByVal img As Image)

        Using bmp As New Bitmap(img)
            Dim hIcon As IntPtr = bmp.GetHicon()
            Try
                Using tempIcon As Icon = Icon.FromHandle(hIcon)
                    Me.Icon = DirectCast(tempIcon.Clone(), Icon)
                End Using
            Finally
                DestroyIcon(hIcon)
            End Try
        End Using

    End Sub

#End Region

#Region " DWM API & Dark Mode "

    <System.Runtime.InteropServices.DllImport("dwmapi.dll", PreserveSig:=True)>
    Private Shared Function DwmSetWindowAttribute(hwnd As IntPtr, attr As Integer, ByRef attrValue As Integer, attrSize As Integer) As Integer
    End Function

    ''' <summary>
    ''' Raises the HandleCreated event and applies the dark title bar if the user's system theme is set to dark.
    ''' </summary>
    ''' <param name="e">An EventArgs that contains the event data.</param>
    Protected Overrides Sub OnHandleCreated(e As EventArgs)
        MyBase.OnHandleCreated(e)
        Me.ApplyDarkTitleBar(Me.Handle)
    End Sub

    ''' <summary>
    ''' Applies the immersive dark mode attribute to the window's title bar.
    ''' </summary>
    ''' <param name="hwnd">The handle of the window.</param>
    Private Sub ApplyDarkTitleBar(hwnd As IntPtr)

        If hwnd = IntPtr.Zero Then
            Throw New ArgumentNullException(NameOf(hwnd), "Window handle cannot be zero.")
        End If

        If Not Me.IsWindowsDarkModeEnabled() Then
            Exit Sub
        End If

        Dim useDarkMode As Integer = 1
        Dim attributeSize As Integer = System.Runtime.InteropServices.Marshal.SizeOf(GetType(Integer))

        ' DWMWA_USE_IMMERSIVE_DARK_MODE (Windows 10 version 2004 and later)
        Const DWMWA_USE_IMMERSIVE_DARK_MODE As Integer = 20
        Dim result As Integer = DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, useDarkMode, attributeSize)

        ' If the API call fails, fallback to DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 (Windows 10 versions 1809 to 1909)
        If result <> 0 Then
            Const DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 As Integer = 19
            DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, useDarkMode, attributeSize)
        End If

    End Sub

    ''' <summary>
    ''' Determines if the Windows dark theme is currently enabled for applications.
    ''' </summary>
    ''' <returns><see langword="True"/> if dark mode is enabled; otherwise, <see langword="False"/>.</returns>
    Private Function IsWindowsDarkModeEnabled() As Boolean
        Try
            Using key As Microsoft.Win32.RegistryKey = Microsoft.Win32.Registry.CurrentUser.OpenSubKey("Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")
                If key Is Nothing Then
                    Return False
                End If

                Dim value As Object = key.GetValue("AppsUseLightTheme")
                Return value IsNot Nothing AndAlso CInt(value) = 0
            End Using
        Catch ex As Exception
            Throw New InvalidOperationException("Failed to read Windows theme registry key to determine dark mode status.", ex)
        End Try
    End Function

#End Region

End Class

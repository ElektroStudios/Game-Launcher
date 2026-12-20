Option Strict On
Option Explicit On
Option Infer Off

Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Interop
Imports System.Windows.Navigation
Imports UI.Components
Imports System.Windows.Media
Imports System.Windows.Media.Imaging
Imports Microsoft.Win32
Imports Launcher

Namespace Presentation
    ''' <summary>Displays the game, its resources, and session-only companion-tool selections.</summary>
    Public Partial Class MainWindow
        Inherits Window

        ''' <summary>The INI values; this window never writes them.</summary>
        Private ReadOnly settings As LauncherSettings
        ''' <summary>The process and restoration coordinator.</summary>
        Private ReadOnly session As LaunchSession
        ''' <summary>The transient tool choices.</summary>
        Private ReadOnly selection As ToolSelection
        ''' <summary>Cancels pending trainer launches when the window closes.</summary>
        Private ReadOnly lifetime As New CancellationTokenSource()
        ''' <summary>Indicates a launch is starting or a game is running.</summary>
        Private busy As Boolean
        ''' <summary>Suppresses selection events while named controls are being initialized.</summary>
        Private initializing As Boolean = True
        ''' <summary>Prevents callbacks from touching a closed window.</summary>
        Private isClosed As Boolean
        ''' <summary>Indicates that the trainer was available at startup.</summary>
        Private ReadOnly hasTrainer As Boolean
        ''' <summary>Indicates that Xpadder and its optional profile were available at startup.</summary>
        Private ReadOnly hasXpadder As Boolean
        ''' <summary>Indicates whether a configured savegame target and existing backup are available.</summary>
        Private ReadOnly canRestoreSavegames As Boolean
        ''' <summary>Indicates whether a configured configuration target and existing backup are available.</summary>
        Private ReadOnly canRestoreConfiguration As Boolean

        ''' <summary>Provides sample values for the XAML designer. Runtime startup supplies the INI configuration.</summary>
        Public Sub New()
            Me.New(New LauncherSettings() With {.Title = "Game title", .Version = "1.0.0"})
        End Sub

        ''' <summary>Creates a window from the existing INI configuration.</summary>
        ''' <param name="configuration">The validated launcher settings.</param>
        Friend Sub New(configuration As LauncherSettings)
            If configuration Is Nothing Then Throw New ArgumentNullException(NameOf(configuration))
            settings = configuration
            session = New LaunchSession(settings, New LaunchRuntime())
            hasTrainer = File.Exists(settings.TrainerExecutablePath)
            hasXpadder = File.Exists(settings.XpadderExecutablePath) AndAlso
                (settings.XpadderProfilePath.Length = 0 OrElse File.Exists(settings.XpadderProfilePath))
            canRestoreSavegames = settings.GameSaveDirectory.Length > 0 AndAlso Directory.Exists(settings.GameSaveBackupDirectory)
            canRestoreConfiguration = settings.GameConfigDirectory.Length > 0 AndAlso Directory.Exists(settings.GameConfigBackupDirectory)
            selection = New ToolSelection(hasTrainer, hasXpadder)
            InitializeComponent()
            ThemeManager.Apply(Me)
            Title = settings.Title & " | Game Launcher"
            GameTitle.Text = settings.Title
            GameVersion.Text = If(settings.Version.Length = 0, "Version not specified", "Version " & settings.Version)
            NotesText.SetNotes(If(settings.Notes.Length = 0, "No notes for this game.", settings.Notes))
            TrainerToggle.IsChecked = selection.TrainerEnabled
            XpadderToggle.IsChecked = selection.XpadderEnabled
            SaveRestoreToggle.IsChecked = canRestoreSavegames
            ConfigRestoreToggle.IsChecked = canRestoreConfiguration
            ConfigureLink(SteamButton, settings.SteamUrl)
            ConfigureLink(GameFaqsButton, settings.GamefaqsUrl)
            ConfigureLink(WikiButton, settings.PCGamingWikiUrl)
            ConfigureActionToolTips()
            LoadCover()
            initializing = False
            UpdateControls()
            AddHandler session.ToolFailed, AddressOf OnToolFailed
            AddHandler session.GameStarted, AddressOf OnGameStarted
            AddHandler SystemEvents.UserPreferenceChanged, AddressOf WindowsPreferenceChanged
            AddHandler SourceInitialized, AddressOf WindowSourceInitialized
            AddHandler Activated, AddressOf WindowActivated
            AddHandler Closed, AddressOf WindowClosed
            AddHandler CoverImage.SizeChanged, AddressOf CoverSizeChanged
            Dim work As Rect = SystemParameters.WorkArea
            Width = Math.Min(Width, work.Width)

        End Sub

        ''' <summary>Sets a footer link and its availability.</summary>
        ''' <param name="button">The link button.</param>
        ''' <param name="url">The configured web address.</param>
        Private Sub ConfigureLink(button As Button, url As String)
            button.Tag = url
            button.IsEnabled = url.Length > 0
            Dim site As String = If(button.Name = "WikiButton", "PCGamingWiki", If(button.Name = "GameFaqsButton", "GameFAQs", "Steam"))
            SetActionToolTip(button, "Open " & site & " in your browser.", url)
        End Sub

        ''' <summary>Describes each action whose target is configured.</summary>
        Private Sub ConfigureActionToolTips()
            SetActionToolTip(GameFolderButton, "Open Explorer and select the game executable.", settings.GameExecutablePath)
            SetActionToolTip(SaveOpenButton, "Browse the folder containing this game's savegames.", settings.GameSaveDirectory)
            SetActionToolTip(ConfigOpenButton, "Browse the folder containing this game's configuration files.", settings.GameConfigDirectory)
            SetActionToolTip(SaveBackupButton, "Browse the savegame backup directory.", settings.GameSaveBackupDirectory)
            SetActionToolTip(ConfigBackupButton, "Browse the configuration backup directory.", settings.GameConfigBackupDirectory)
            SetActionToolTip(TrainerFolderButton, "Open Explorer and select the Cheats executable.", settings.TrainerExecutablePath)
            SetActionToolTip(XpadderFolderButton, "Open Explorer and select the Xpadder executable.", settings.XpadderExecutablePath)
            SetActionToolTip(ProfileButton, "Open Explorer and select the Xpadder profile file.", settings.XpadderProfilePath)
            SetActionToolTip(TrainerRunButton, "Start the Cheats executable immediately, without waiting for the game.", settings.TrainerExecutablePath)
            SetActionToolTip(XpadderRunButton, "Start Xpadder now, using the configured profile if available.", settings.XpadderExecutablePath)
        End Sub

        ''' <summary>Assigns a wrapping action description and target, or removes the tooltip when the target is unset.</summary>
        ''' <param name="button">The action control.</param>
        ''' <param name="description">The action description.</param>
        ''' <param name="target">The target path or URL, if configured.</param>
        Private Sub SetActionToolTip(button As Button, description As String, target As String)
            If String.IsNullOrWhiteSpace(description) Then Throw New ArgumentException("An action description is required.", NameOf(description))
            If String.IsNullOrWhiteSpace(target) Then
                button.ToolTip = Nothing
                ToolTipService.SetShowOnDisabled(button, False)
                Return
            End If
            button.ToolTip = New TextBlock() With {.Text = description & Environment.NewLine & Environment.NewLine & target,
                .TextWrapping = TextWrapping.Wrap, .MaxWidth = 420,
                .Style = DirectCast(Me.FindResource("PopupRendering"), Style)}
            ToolTipService.SetShowOnDisabled(button, True)
        End Sub

        ''' <summary>Loads a detached bitmap so the image file remains unlocked.</summary>
        Private Sub LoadCover()
            Try
                If Not File.Exists(settings.PortraitPath) Then
                    ShowMissingCover()
                    Return
                End If
                Dim bitmap As New BitmapImage()
                Using stream As New FileStream(settings.PortraitPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)
                    bitmap.BeginInit()
                    bitmap.CacheOption = BitmapCacheOption.OnLoad
                    bitmap.StreamSource = stream
                    bitmap.EndInit()
                End Using
                bitmap.Freeze()
                CoverImage.Source = bitmap
                Icon = bitmap
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse
                                       TypeOf ex Is NotSupportedException OrElse TypeOf ex Is FileFormatException OrElse
                                       TypeOf ex Is ArgumentException
                ShowMissingCover()
                MissingCover.ToolTip = "Cover could not be loaded: " & ex.Message
            End Try
        End Sub

        ''' <summary>Shows a neutral placeholder for an unavailable cover.</summary>
        Private Sub ShowMissingCover()
            MissingCover.Visibility = Visibility.Visible
            CoverImage.Visibility = Visibility.Collapsed
            CoverButton.IsEnabled = False
            MissingCover.ToolTip = "No cover configured or file not found"
        End Sub

        ''' <summary>Rounds the cover image without stretching or cropping its aspect ratio.</summary>
        ''' <param name="sender">The image control.</param>
        ''' <param name="e">The new image size.</param>
        Private Sub CoverSizeChanged(sender As Object, e As SizeChangedEventArgs)
            CoverImage.Clip = New RectangleGeometry(New Rect(e.NewSize), 9, 9)
        End Sub

        ''' <summary>Applies the native title-bar theme after Windows creates the handle.</summary>
        ''' <param name="sender">The window.</param>
        ''' <param name="e">The event arguments.</param>
        Private Sub WindowSourceInitialized(sender As Object, e As EventArgs)
            ThemeManager.Apply(Me)
        End Sub

        ''' <summary>Refreshes the system theme when returning to the application.</summary>
        ''' <param name="sender">The window.</param>
        ''' <param name="e">The event arguments.</param>
        Private Sub WindowActivated(sender As Object, e As EventArgs)
            ThemeManager.Apply(Me)
            If Not busy Then UpdateControls()
        End Sub

        ''' <summary>Marshals Windows theme notifications to the WPF dispatcher.</summary>
        ''' <param name="sender">The system event source.</param>
        ''' <param name="e">The changed preference category.</param>
        Private Sub WindowsPreferenceChanged(sender As Object, e As UserPreferenceChangedEventArgs)
            Post(Sub()
                     ThemeManager.Apply(Me)
                 End Sub)
        End Sub

        ''' <summary>Releases subscriptions and cancels pending tools without killing the game.</summary>
        ''' <param name="sender">The window.</param>
        ''' <param name="e">The event arguments.</param>
        Private Sub WindowClosed(sender As Object, e As EventArgs)
            isClosed = True
            TitleViewport.StopAnimation()
            RemoveHandler SystemEvents.UserPreferenceChanged, AddressOf WindowsPreferenceChanged
            RemoveHandler session.ToolFailed, AddressOf OnToolFailed
            RemoveHandler session.GameStarted, AddressOf OnGameStarted
            lifetime.Cancel()
            session.Dispose()
            lifetime.Dispose()
        End Sub

        ''' <summary>Queues a callback only while the window and dispatcher are alive.</summary>
        ''' <param name="action">The UI callback.</param>
        Private Sub Post(action As Action)
            If isClosed OrElse Dispatcher.HasShutdownStarted Then Return
            Dispatcher.BeginInvoke(New Action(Sub()
                                                  If Not isClosed Then action()
                                              End Sub))
        End Sub

        ''' <summary>Reports an asynchronous tool failure on the UI thread.</summary>
        ''' <param name="error">The failure to display.</param>
        Private Sub OnToolFailed([error] As Exception)
            Post(Sub() ShowError([error]))
        End Sub

        ''' <summary>Displays the running state only after successful game process creation.</summary>
        Private Sub OnGameStarted()
            Post(Sub()
                     GameState.Text = "Game is running"
                     StateDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "Success")
                     LaunchLabel.Text = "Game running"
                 End Sub)
        End Sub

        ''' <summary>Refreshes button availability and the in-memory launch summary.</summary>
        Private Sub UpdateControls()
            Dim gameExists As Boolean = File.Exists(settings.GameExecutablePath)
            LaunchButton.IsEnabled = Not busy AndAlso gameExists
            GameFolderButton.IsEnabled = gameExists
            TrainerToggle.IsEnabled = Not busy AndAlso hasTrainer
            XpadderToggle.IsEnabled = Not busy AndAlso hasXpadder
            SaveRestoreToggle.IsEnabled = Not busy AndAlso canRestoreSavegames
            ConfigRestoreToggle.IsEnabled = Not busy AndAlso canRestoreConfiguration
            TrainerRunButton.IsEnabled = Not busy AndAlso selection.TrainerEnabled
            XpadderRunButton.IsEnabled = Not busy AndAlso selection.XpadderEnabled
            TrainerFolderButton.IsEnabled = File.Exists(settings.TrainerExecutablePath)
            XpadderFolderButton.IsEnabled = File.Exists(settings.XpadderExecutablePath)
            ProfileButton.IsEnabled = File.Exists(settings.XpadderProfilePath)
            SaveOpenButton.IsEnabled = settings.GameSaveDirectory.Length > 0 OrElse settings.GameSaveBackupDirectory.Length > 0
            ConfigOpenButton.IsEnabled = settings.GameConfigDirectory.Length > 0 OrElse settings.GameConfigBackupDirectory.Length > 0
            SaveBackupButton.IsEnabled = settings.GameSaveBackupDirectory.Length > 0
            ConfigBackupButton.IsEnabled = settings.GameConfigBackupDirectory.Length > 0
            Dim plan As LaunchPlan = GetLaunchPlan()
            SaveStatus.Text = DataStatus(settings.GameSaveDirectory, plan.RestoreSavegames)
            ConfigStatus.Text = DataStatus(settings.GameConfigDirectory, plan.RestoreConfiguration)
            TrainerStatus.Text = ToolStatus(settings.TrainerExecutablePath, selection.TrainerEnabled)
            XpadderStatus.Text = ToolStatus(settings.XpadderExecutablePath, selection.XpadderEnabled)
            If settings.XpadderProfilePath.Length > 0 AndAlso Not File.Exists(settings.XpadderProfilePath) Then XpadderStatus.Text = "Profile file not found"
            LaunchHint.Text = plan.Summary
            SetActionToolTip(LaunchButton, plan.Description, settings.GameExecutablePath)
            If Not busy Then
                LaunchLabel.Text = "Launch game"
                GameState.Text = If(gameExists, "Ready to play", "Game executable not found")
                StateDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, If(gameExists, "SecondaryText", "Error"))
            End If
        End Sub

        ''' <summary>Describes a tool without treating an unset optional path as an error.</summary>
        ''' <param name="path">The tool executable.</param>
        ''' <param name="enabled">Whether this session includes the tool.</param>
        ''' <returns>The status label.</returns>
        Private Shared Function ToolStatus(path As String, enabled As Boolean) As String
            If path.Length = 0 Then Return "Not configured"
            If Not File.Exists(path) Then Return "File not found"
            Return If(enabled, "Enabled", "Disabled")
        End Function

        ''' <summary>Describes whether restoration is enabled for the configured data folder.</summary>
        ''' <param name="dataPath">The live data folder.</param>
        ''' <param name="enabled">Whether the launch plan restores this data from backup.</param>
        ''' <returns>Enabled, Disabled, or Not configured when the live data path is unset.</returns>
        Private Shared Function DataStatus(dataPath As String, enabled As Boolean) As String
            If dataPath.Length = 0 Then Return "Not configured"
            Return If(enabled, "Enabled", "Disabled")
        End Function

        ''' <summary>Captures all four current launch choices without writing configuration.</summary>
        ''' <returns>The options used by both the descriptions and the launch service.</returns>
        Private Function GetLaunchPlan() As LaunchPlan
            Return New LaunchPlan(selection.TrainerEnabled, selection.XpadderEnabled,
                canRestoreSavegames AndAlso SaveRestoreToggle.IsChecked.GetValueOrDefault(),
                canRestoreConfiguration AndAlso ConfigRestoreToggle.IsChecked.GetValueOrDefault())
        End Function

        ''' <summary>Refreshes descriptions when either restoration selection changes.</summary>
        ''' <param name="sender">The changed switch.</param>
        ''' <param name="e">The routed event.</param>
        Private Sub RestoreSelection_Changed(sender As Object, e As RoutedEventArgs)
            If initializing Then Return
            UpdateControls()
        End Sub

        ''' <summary>Updates tool choices in memory only.</summary>
        ''' <param name="sender">The changed toggle.</param>
        ''' <param name="e">The routed event.</param>
        Private Sub ToolSelection_Changed(sender As Object, e As RoutedEventArgs)
            If initializing Then Return
            If TrainerToggle Is Nothing OrElse XpadderToggle Is Nothing OrElse LaunchHint Is Nothing Then Return
            selection.TrainerEnabled = TrainerToggle.IsChecked.GetValueOrDefault()
            selection.XpadderEnabled = XpadderToggle.IsChecked.GetValueOrDefault()
            ' InitializeComponent may raise Checked before all named controls exist.
            If WikiButton IsNot Nothing Then UpdateControls()
        End Sub

        ''' <summary>Launches the game and currently selected tools.</summary>
        ''' <param name="sender">The launch button.</param>
        ''' <param name="e">The routed event.</param>
        Private Async Sub Launch_Click(sender As Object, e As RoutedEventArgs)
            Await LaunchAsync().ConfigureAwait(False)
        End Sub

        ''' <summary>Coordinates UI state with the asynchronous launch service.</summary>
        ''' <returns>The complete launch operation.</returns>
        Private Async Function LaunchAsync() As Task
            If busy Then Return
            busy = True
            UpdateControls()
            GameState.Text = "Preparing game…"
            LaunchLabel.Text = "Starting…"
            Try
                Await session.RunAsync(GetLaunchPlan(), lifetime.Token).ConfigureAwait(False)
            Catch ex As OperationCanceledException
                ' The launcher was closed while restoring data or waiting to start a tool.
            Catch ex As Exception
                Post(Sub() ShowError(ex))
            Finally
                Post(Sub()
                         busy = False
                         UpdateControls()
                     End Sub)
            End Try
        End Function

        ''' <summary>Shows a recoverable action error.</summary>
        ''' <param name="error">The exception to display.</param>
        Private Sub ShowError([error] As Exception)
            ThemedMessageBox.Show(Me, [error].Message, Title, MessageBoxButton.OK, MessageBoxImage.Error)
        End Sub

        ''' <summary>Executes a UI action with consistent error reporting.</summary>
        ''' <param name="action">The operation.</param>
        Private Sub Execute(action As Action)
            Try
                action()
            Catch ex As Exception
                ShowError(ex)
            End Try
        End Sub

        ''' <summary>Opens a configured directory using the Windows Shell.</summary>
        ''' <param name="path">The directory path.</param>
        Private Shared Sub OpenDirectory(path As String)
            If Not Directory.Exists(path) Then Throw New DirectoryNotFoundException($"Directory not found: {path}")
            Dim result As IntPtr = NativeMethods.ShellExecuteW(IntPtr.Zero, "open", path, Nothing, Nothing, 1)
            If result.ToInt64() <= 32L Then Throw New InvalidOperationException($"The Windows Shell could not open '{path}'. ShellExecute error: {result.ToInt64()}.")
        End Sub

        ''' <summary>Selects an executable or profile using the Windows Shell.</summary>
        ''' <param name="path">The file path.</param>
        Private Shared Sub SelectFile(path As String)
            If Not File.Exists(path) Then Throw New FileNotFoundException($"File not found: {path}", path)

            Dim itemIdList As IntPtr = IntPtr.Zero
            Dim attributes As UInteger = 0UI
            Try
                Dim result As Integer = NativeMethods.SHParseDisplayName(path, IntPtr.Zero, itemIdList, 0UI, attributes)
                If result < 0 Then Marshal.ThrowExceptionForHR(result)

                result = NativeMethods.SHOpenFolderAndSelectItems(itemIdList, 0UI, IntPtr.Zero, 0UI)
                If result < 0 Then Marshal.ThrowExceptionForHR(result)
            Finally
                If itemIdList <> IntPtr.Zero Then Marshal.FreeCoTaskMem(itemIdList)
            End Try
        End Sub

        ''' <summary>Opens a live data folder, preserving the original optional-folder explanations and creation prompt.</summary>
        ''' <param name="path">The live data folder.</param>
        ''' <param name="backup">The backup directory.</param>
        ''' <param name="description">The data type.</param>
        Private Sub OpenDataDirectory(path As String, backup As String, description As String)
            If path.Length = 0 Then
                Dim detail As String = If(backup.Length > 0,
                    "A backup path is configured. The game may store this data inside its installation directory.",
                    "No backup path is configured either. Some games store configuration in the Windows Registry.")
                ThemedMessageBox.Show(Me, $"The {description} directory is not specified in the INI file.{Environment.NewLine}{Environment.NewLine}{detail}", Title, MessageBoxButton.OK, MessageBoxImage.Information)
                Return
            End If
            If Not Directory.Exists(path) Then
                If ThemedMessageBox.Show(Me, $"Directory not found: {path}{Environment.NewLine}{Environment.NewLine}Create this folder?", Title, MessageBoxButton.YesNo, MessageBoxImage.Question) <> MessageBoxResult.Yes Then Return
                Directory.CreateDirectory(path)
            End If
            OpenDirectory(path)
        End Sub

        ''' <summary>Opens an HTTP or HTTPS link from the notes in the default browser.</summary>
        ''' <param name="sender">The notes control.</param>
        ''' <param name="e">The requested navigation.</param>
        Private Sub NotesLink_RequestNavigate(sender As Object, e As RequestNavigateEventArgs)
            e.Handled = True
            If Not NotesRichTextBox.IsWebAddress(e.Uri) Then Return
            Execute(Sub()
                        Using process As Process = Process.Start(New ProcessStartInfo(e.Uri.AbsoluteUri) With {.UseShellExecute = True})
                        End Using
                    End Sub)
        End Sub

        ''' <summary>Opens a configured web link.</summary>
        ''' <param name="sender">The link button.</param>
        ''' <param name="e">The routed event.</param>
        Private Sub Link_Click(sender As Object, e As RoutedEventArgs)
            Execute(Sub()
                        Dim url As String = CStr(DirectCast(sender, Button).Tag)
                        Using process As Process = Process.Start(New ProcessStartInfo(url) With {.UseShellExecute = True})
                        End Using
                    End Sub)
        End Sub

        ''' <summary>Displays the full-resolution cover using the original DevFloatingPicture control.</summary>
        ''' <param name="sender">The cover button.</param>
        ''' <param name="e">The routed event.</param>
        Private Sub Cover_Click(sender As Object, e As RoutedEventArgs)
            If CoverImage.Source Is Nothing Then Return
            Execute(Sub()
                        Dim encoder As New PngBitmapEncoder()
                        encoder.Frames.Add(BitmapFrame.Create(DirectCast(CoverImage.Source, BitmapSource)))
                        Using stream As New MemoryStream()
                            encoder.Save(stream)
                            stream.Position = 0
                            Using source As System.Drawing.Image = System.Drawing.Image.FromStream(stream)
                                Using bitmap As New System.Drawing.Bitmap(source)
                                    Using viewer As New DevFloatingPicture(bitmap)
                                        viewer.ImageBorder = True
                                        viewer.ImageBorderColor = System.Drawing.Color.Black
                                        viewer.ImageBorderSize = 2
                                        viewer.ImageLayout = System.Windows.Forms.ImageLayout.Zoom
                                        viewer.FitBoundsToWorkingArea = False
                                        viewer.CloseOnEscapeKey = True
                                        viewer.CloseOnLeftMouseClick = True
                                        viewer.ShowDialog(New NativeWindowOwner(New WindowInteropHelper(Me).Handle))
                                    End Using
                                End Using
                            End Using
                        End Using
                        Me.Activate()
                    End Sub)
        End Sub

        ''' <summary>Supplies the WPF owner handle to the original WinForms picture viewer.</summary>
        Private NotInheritable Class NativeWindowOwner
            Implements System.Windows.Forms.IWin32Window

            ''' <summary>Gets the owning native window handle.</summary>
            Public ReadOnly Property Handle As IntPtr Implements System.Windows.Forms.IWin32Window.Handle

            ''' <summary>Wraps an existing native window without taking ownership of it.</summary>
            ''' <param name="windowHandle">The WPF window handle.</param>
            Friend Sub New(windowHandle As IntPtr)
                Handle = windowHandle
            End Sub
        End Class

        ''' <summary>Selects the game executable.</summary>
        ''' <param name="sender">The action button.</param>
        ''' <param name="e">The routed event.</param>
        Private Sub GameFolder_Click(sender As Object, e As RoutedEventArgs)
            Execute(Sub() SelectFile(settings.GameExecutablePath))
        End Sub

        ''' <summary>Opens the live savegame folder.</summary>
        ''' <param name="sender">The action button.</param>
        ''' <param name="e">The routed event.</param>
        Private Sub SaveOpen_Click(sender As Object, e As RoutedEventArgs)
            Execute(Sub() OpenDataDirectory(settings.GameSaveDirectory, settings.GameSaveBackupDirectory, "savegame"))
        End Sub

        ''' <summary>Opens the live configuration folder.</summary>
        ''' <param name="sender">The action button.</param>
        ''' <param name="e">The routed event.</param>
        Private Sub ConfigOpen_Click(sender As Object, e As RoutedEventArgs)
            Execute(Sub() OpenDataDirectory(settings.GameConfigDirectory, settings.GameConfigBackupDirectory, "configuration"))
        End Sub

        ''' <summary>Opens the savegame backup folder without creating a backup.</summary>
        ''' <param name="sender">The action button.</param>
        ''' <param name="e">The routed event.</param>
        Private Sub SaveBackup_Click(sender As Object, e As RoutedEventArgs)
            Execute(Sub() OpenDirectory(settings.GameSaveBackupDirectory))
        End Sub

        ''' <summary>Opens the configuration backup folder without creating a backup.</summary>
        ''' <param name="sender">The action button.</param>
        ''' <param name="e">The routed event.</param>
        Private Sub ConfigBackup_Click(sender As Object, e As RoutedEventArgs)
            Execute(Sub() OpenDirectory(settings.GameConfigBackupDirectory))
        End Sub

        ''' <summary>Selects the trainer executable.</summary>
        ''' <param name="sender">The action button.</param>
        ''' <param name="e">The routed event.</param>
        Private Sub TrainerFolder_Click(sender As Object, e As RoutedEventArgs)
            Execute(Sub() SelectFile(settings.TrainerExecutablePath))
        End Sub

        ''' <summary>Selects the Xpadder executable.</summary>
        ''' <param name="sender">The action button.</param>
        ''' <param name="e">The routed event.</param>
        Private Sub XpadderFolder_Click(sender As Object, e As RoutedEventArgs)
            Execute(Sub() SelectFile(settings.XpadderExecutablePath))
        End Sub

        ''' <summary>Selects the Xpadder profile.</summary>
        ''' <param name="sender">The action button.</param>
        ''' <param name="e">The routed event.</param>
        Private Sub Profile_Click(sender As Object, e As RoutedEventArgs)
            Execute(Sub() SelectFile(settings.XpadderProfilePath))
        End Sub

        ''' <summary>Starts the enabled trainer immediately.</summary>
        ''' <param name="sender">The action button.</param>
        ''' <param name="e">The routed event.</param>
        Private Sub TrainerRun_Click(sender As Object, e As RoutedEventArgs)
            Execute(Sub() session.StartTrainer())
        End Sub

        ''' <summary>Starts the enabled Xpadder tool immediately.</summary>
        ''' <param name="sender">The action button.</param>
        ''' <param name="e">The routed event.</param>
        Private Sub XpadderRun_Click(sender As Object, e As RoutedEventArgs)
            Execute(Sub() session.StartXpadder())
        End Sub
    End Class
End Namespace

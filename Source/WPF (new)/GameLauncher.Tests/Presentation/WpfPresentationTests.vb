Option Strict On
Option Explicit On
Option Infer Off

Imports System.Runtime.ExceptionServices
Imports System.Threading
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Media
Imports GameLauncher.Tests.Infrastructure
Imports Launcher
Imports Presentation

Namespace PresentationTests
    ''' <summary>Exercises the actual compiled WPF window on an STA thread on Windows.</summary>
    Public NotInheritable Class WpfPresentationTests
        ''' <summary>Checks inherited text settings and independently hosted action descriptions.</summary>
        <Fact, Trait("Category", "General")>
        Public Sub Window_UsesDisplayMetricsAndClearTypeForTextAndToolTips()
            AssertEx.SkipUnlessWindows()
            RunOnSta(Sub()
                         Dim window As New MainWindow(New LauncherSettings() With {.Title = "Test game"})
                         Try
                             window.ResourceTabs.SelectedIndex = 2
                             ArrangeContent(window)
                             Dim description As TextBlock = Assert.IsType(Of TextBlock)(window.LaunchButton.ToolTip)
                             For Each element As FrameworkElement In New FrameworkElement() {
                                 window, window.GameTitle, window.LaunchLabel, window.NotesText, description}
                                 Assert.Equal(TextFormattingMode.Display, TextOptions.GetTextFormattingMode(element))
                                 Assert.Equal(TextRenderingMode.ClearType, TextOptions.GetTextRenderingMode(element))
                                 Assert.True(element.UseLayoutRounding)
                                 Assert.True(element.SnapsToDevicePixels)
                             Next
                         Finally
                             window.Close()
                         End Try
                     End Sub)
        End Sub

        ''' <summary>Verifies title identity, overflow behavior, version placement, and native window controls.</summary>
        <Fact>
        Public Sub Window_PreservesTitleAndNativeChrome()
            AssertEx.SkipUnlessWindows()
            RunOnSta(Sub()
                         Dim title As String = "A very long game title & subtitle " & New String("W"c, 180)
                         Dim settings As New LauncherSettings() With {.Title = title, .Version = "1.0.2"}
                         Dim window As New MainWindow(settings)
                         Try
                             Assert.Equal(title & " | Game Launcher", window.Title)
                             Assert.Equal(title, window.GameTitle.Text)
                             Assert.Equal(TextTrimming.CharacterEllipsis, window.GameTitle.TextTrimming)
                             Assert.NotNull(window.GameTitle.ToolTip)
                             Assert.Equal("Version 1.0.2", window.GameVersion.Text)
                             Assert.Equal(WindowStyle.SingleBorderWindow, window.WindowStyle)
                             Assert.Equal(ResizeMode.CanMinimize, window.ResizeMode)
                             ' An unshown Window is Collapsed and skips its layout pass.
                             ' Measure its visible content directly; no native window needs to be shown.
                             ArrangeContent(window)
                             Assert.True(window.GameTitle.ActualHeight > 0, "The title must be laid out before comparing positions.")
                             Assert.True(window.GameVersion.ActualHeight > 0, "The version must be laid out before comparing positions.")
                             Dim titlePosition As Point = window.GameTitle.TranslatePoint(New Point(), window.ContentGrid)
                             Dim versionPosition As Point = window.GameVersion.TranslatePoint(New Point(), window.ContentGrid)
                             Assert.True(versionPosition.Y >= titlePosition.Y + window.GameTitle.ActualHeight,
                                 $"Version Y={versionPosition.Y}; title Y={titlePosition.Y}; title height={window.GameTitle.ActualHeight}.")
                         Finally
                             window.Close()
                         End Try
                     End Sub)
        End Sub

        ''' <summary>Regression test for initialization events accidentally disabling the second tool.</summary>
        <Fact>
        Public Sub AvailableTools_BothStartEnabled_AndResetOnReopen()
            AssertEx.SkipUnlessWindows()
            RunOnSta(Sub()
                         Using temp As New TempDirectory()
                             Dim settings As New LauncherSettings() With {
                                 .Title = "Test game", .TrainerExecutablePath = temp.WriteFile("trainer.exe", "placeholder"),
                                 .XpadderExecutablePath = temp.WriteFile("xpadder.exe", "placeholder")}
                             Dim first As New MainWindow(settings)
                             Try
                                 Assert.True(first.TrainerToggle.IsChecked.GetValueOrDefault())
                                 Assert.True(first.XpadderToggle.IsChecked.GetValueOrDefault())
                                 first.TrainerToggle.IsChecked = False
                                 Assert.False(first.TrainerRunButton.IsEnabled)
                                 Assert.True(first.XpadderToggle.IsChecked.GetValueOrDefault())
                                 first.XpadderToggle.IsChecked = False
                                 Assert.False(first.XpadderRunButton.IsEnabled)
                             Finally
                                 first.Close()
                             End Try
                             Dim second As New MainWindow(settings)
                             Try
                                 Assert.True(second.TrainerToggle.IsChecked.GetValueOrDefault())
                                 Assert.True(second.XpadderToggle.IsChecked.GetValueOrDefault())
                             Finally
                                 second.Close()
                             End Try
                         End Using
                     End Sub)
        End Sub

        ''' <summary>Verifies a missing optional profile disables Xpadder and explains why.</summary>
        <Fact>
        Public Sub MissingProfile_DisablesXpadder()
            AssertEx.SkipUnlessWindows()
            RunOnSta(Sub()
                         Using temp As New TempDirectory()
                             Dim settings As New LauncherSettings() With {
                                 .Title = "Test game", .XpadderExecutablePath = temp.WriteFile("xpadder.exe", "placeholder"),
                                 .XpadderProfilePath = temp.Combine("missing.profile")}
                             Dim window As New MainWindow(settings)
                             Try
                                 Assert.False(window.XpadderToggle.IsEnabled)
                                 Assert.False(window.XpadderToggle.IsChecked.GetValueOrDefault())
                                 Assert.Equal("Profile file not found", window.XpadderStatus.Text)
                             Finally
                                 window.Close()
                             End Try
                         End Using
                     End Sub)
        End Sub

        ''' <summary>Verifies missing optional resources use neutral states and do not start processes.</summary>
        <Fact>
        Public Sub EmptyConfiguration_HasSafeDisabledActions()
            AssertEx.SkipUnlessWindows()
            RunOnSta(Sub()
                         Dim window As New MainWindow(New LauncherSettings() With {.Title = "Test game"})
                         Try
                             Assert.False(window.LaunchButton.IsEnabled)
                             Assert.False(window.TrainerToggle.IsEnabled)
                             Assert.False(window.XpadderToggle.IsEnabled)
                             Assert.Equal("Not configured", window.TrainerStatus.Text)
                             Assert.Equal("Not configured", window.SaveStatus.Text)
                             Assert.Equal("Not configured", window.ConfigStatus.Text)
                             Assert.Equal("Version not specified", window.GameVersion.Text)
                             Assert.Equal("No notes for this game.", window.NotesText.Text)
                             Assert.Equal("Browse the savegame backup directory", System.Windows.Automation.AutomationProperties.GetName(window.SaveBackupButton))
                             Assert.False(window.SaveBackupButton.IsEnabled)
                             Assert.False(window.SteamButton.IsEnabled)
                             Assert.Equal(Visibility.Visible, window.MissingCover.Visibility)
                         Finally
                             window.Close()
                         End Try
                     End Sub)
        End Sub

        ''' <summary>Verifies tab switches and long notes cannot move or resize launch controls.</summary>
        <Fact>
        Public Sub Tabs_KeepLayoutStable_AndNotesScrollLocally()
            AssertEx.SkipUnlessWindows()
            RunOnSta(Sub()
                         Dim window As New MainWindow(New LauncherSettings() With {.Title = "Test game"})
                         Try
                             Dim layout As Grid = window.ContentGrid
                             ArrangeContent(window)
                             Dim launchSize As Size = window.LaunchButton.RenderSize
                             Dim folderSize As Size = window.GameFolderButton.RenderSize
                             Dim position As Point = window.LaunchButton.TranslatePoint(New Point(), layout)
                             window.NotesText.Text = String.Join(Environment.NewLine, Enumerable.Repeat("Long notes content.", 1000))
                             For Each index As Integer In {1, 2, 0}
                                 window.ResourceTabs.SelectedIndex = index
                                 ArrangeContent(window)
                                 Assert.Equal(launchSize, window.LaunchButton.RenderSize)
                                 Assert.Equal(folderSize, window.GameFolderButton.RenderSize)
                                 Assert.Equal(position, window.LaunchButton.TranslatePoint(New Point(), layout))
                             Next
                             window.ResourceTabs.SelectedIndex = 2
                             ArrangeContent(window)
                             Dim host As ScrollViewer = DirectCast(window.NotesText.Template.FindName("PART_ContentHost", window.NotesText), ScrollViewer)
                             Assert.True(host.ScrollableHeight > 0)
                             Assert.True(host.ActualHeight <= window.ResourceTabs.ActualHeight)
                             Assert.Null(window.CoverButton.FocusVisualStyle)
                             Assert.Null(window.LaunchButton.FocusVisualStyle)
                             Assert.Null(window.GameFolderButton.FocusVisualStyle)
                             Assert.Null(window.TrainerToggle.FocusVisualStyle)
                             Assert.Null(window.XpadderToggle.FocusVisualStyle)
                         Finally
                             window.Close()
                         End Try
                     End Sub)
        End Sub

        ''' <summary>Checks descriptive tooltips for absent paths and readable, selectable notes.</summary>
        <Fact>
        Public Sub Actions_HaveDescriptions_AndNotesHaveACaret()
            AssertEx.SkipUnlessWindows()

            RunOnSta(Sub()
                         Dim window As New MainWindow(New LauncherSettings() With {.Title = "Test game"})

                         Try
                             For Each button As Button In {
                                 window.ConfigOpenButton, window.SaveOpenButton,
                                 window.ConfigBackupButton, window.SaveBackupButton,
                                 window.TrainerRunButton, window.XpadderRunButton,
                                 window.TrainerFolderButton, window.XpadderFolderButton,
                                 window.ProfileButton, window.GameFolderButton,
                                 window.LaunchButton, window.SteamButton,
                                 window.GameFaqsButton, window.WikiButton
                             }
                                 Dim text As TextBlock = Assert.IsType(Of TextBlock)(button.ToolTip)

                                 Assert.False(String.IsNullOrWhiteSpace(text.Text))
                                 Assert.Contains("Target not configured.", text.Text)
                                 Assert.True(text.Text.IndexOf(Environment.NewLine, StringComparison.Ordinal) > 20)
                             Next

                             Assert.Null(window.TrainerToggle.ToolTip)
                             Assert.Null(window.XpadderToggle.ToolTip)
                             Assert.True(window.NotesText.IsReadOnlyCaretVisible)
                             Assert.Equal(System.Windows.Input.Cursors.IBeam, window.NotesText.Cursor)
                             Assert.NotNull(window.NotesText.CaretBrush)

                         Finally
                             window.Close()
                         End Try
                     End Sub)
        End Sub

        ''' <summary>Checks restoration defaults, switch independence, descriptions, and unavailable tooltips.</summary>
        <Fact>
        Public Sub RestorationSwitches_RefreshDescriptionsWithoutPersisting()
            AssertEx.SkipUnlessWindows()
            RunOnSta(Sub()
                         Using temp As New TempDirectory()
                             Dim backup As String = temp.Combine("backup")
                             Directory.CreateDirectory(backup)
                             Dim settings As New LauncherSettings() With {.Title = "Test game",
                                 .GameSaveDirectory = temp.Combine("savegames"), .GameSaveBackupDirectory = backup,
                                 .GameConfigDirectory = temp.Combine("config"), .GameConfigBackupDirectory = backup}
                             Dim window As New MainWindow(settings)
                             Try
                                 Assert.True(window.SaveRestoreToggle.IsChecked.GetValueOrDefault())
                                 Assert.True(window.ConfigRestoreToggle.IsChecked.GetValueOrDefault())
                                 Assert.Equal("Enabled", window.SaveStatus.Text)
                                 Assert.Equal("Enabled", window.ConfigStatus.Text)
                                 Assert.Contains("Restores savegames and configuration files from backup.", window.LaunchHint.Text)
                                 window.SaveRestoreToggle.IsChecked = False
                                 Assert.Equal("Disabled", window.SaveStatus.Text)
                                 Assert.Equal("Enabled", window.ConfigStatus.Text)
                                 Assert.Contains("Restores configuration files from backup.", window.LaunchHint.Text)
                                 Assert.Contains("Savegames: do not restore.", DirectCast(window.LaunchButton.ToolTip, TextBlock).Text)
                                 window.ConfigRestoreToggle.IsChecked = False
                                 Assert.Equal("Disabled", window.SaveStatus.Text)
                                 Assert.Equal("Disabled", window.ConfigStatus.Text)
                                 Assert.Contains("Does not restore savegames or configuration files.", window.LaunchHint.Text)
                                 For Each label As TextBlock In {window.SaveStatus, window.ConfigStatus, window.TrainerStatus, window.XpadderStatus}
                                     Assert.Null(label.ToolTip)
                                 Next
                                 Assert.DoesNotContain("This does not create a backup", DirectCast(window.SaveBackupButton.ToolTip, TextBlock).Text)
                                 Assert.DoesNotContain("This does not create a backup", DirectCast(window.ConfigBackupButton.ToolTip, TextBlock).Text)
                             Finally
                                 window.Close()
                             End Try
                             Dim reopened As New MainWindow(settings)
                             Try
                                 Assert.True(reopened.SaveRestoreToggle.IsChecked.GetValueOrDefault())
                                 Assert.True(reopened.ConfigRestoreToggle.IsChecked.GetValueOrDefault())
                                 Assert.Equal("Enabled", reopened.SaveStatus.Text)
                                 Assert.Equal("Enabled", reopened.ConfigStatus.Text)
                             Finally
                                 reopened.Close()
                             End Try
                         End Using
                     End Sub)
        End Sub

        ''' <summary>Verifies only the Windows DWORD value zero selects dark mode.</summary>
        <Theory>
        <InlineData(0, True)>
        <InlineData(1, False)>
        <InlineData(2, False)>
        <InlineData(Nothing, False)>
        <InlineData("0", False)>
        Public Sub WindowsThemePreference_IsStrict(value As Object, expected As Boolean)
            Assert.Equal(expected, ThemeManager.IsDarkPreference(value))
        End Sub

        ''' <summary>Checks the shared row geometry and separators with the same one-line statuses.</summary>
        <Fact>
        Public Sub StorageAndTools_UseMatchingRows()
            AssertEx.SkipUnlessWindows()
            RunOnSta(Sub()
                         Dim window As New MainWindow(New LauncherSettings() With {.Title = "Test game"})
                         Try
                             window.ResourceTabs.SelectedIndex = 0
                             ArrangeContent(window)
                             Dim saveHeight As Double = window.SaveRow.ActualHeight
                             Dim configHeight As Double = window.ConfigRow.ActualHeight
                             Dim storageSecondY As Double = window.ConfigRow.TranslatePoint(New Point(), window.ResourceTabs).Y
                             Assert.True(saveHeight > 0)
                             window.ResourceTabs.SelectedIndex = 1
                             ArrangeContent(window)
                             Assert.Equal(saveHeight, window.TrainerRow.ActualHeight, 3)
                             Assert.Equal(configHeight, window.XpadderRow.ActualHeight, 3)
                             Assert.Equal(storageSecondY, window.XpadderRow.TranslatePoint(New Point(), window.ResourceTabs).Y, 3)
                             Assert.Equal(window.TrainerRow.Padding, window.SaveRow.Padding)
                             Assert.Equal(window.XpadderRow.BorderThickness, window.ConfigRow.BorderThickness)
                         Finally
                             window.Close()
                         End Try
                     End Sub)
        End Sub

        ''' <summary>Explicitly lays out the visible content of a Window that has not been shown.</summary>
        ''' <param name="window">The window whose content is under test.</param>
        Private Shared Sub ArrangeContent(window As MainWindow)
            Dim layout As Grid = window.ContentGrid
            Dim size As New Size(window.Width, layout.Height + layout.Margin.Top + layout.Margin.Bottom)
            layout.Measure(size)
            layout.Arrange(New Rect(New Point(), size))
            layout.UpdateLayout()
            Assert.True(layout.IsMeasureValid AndAlso layout.IsArrangeValid, "The content layout must be valid.")
        End Sub

        ''' <summary>Runs WPF assertions on an STA thread and propagates failures.</summary>
        ''' <param name="action">The test body.</param>
        Private Shared Sub RunOnSta(action As Action)
            Dim errorInfo As ExceptionDispatchInfo = Nothing
            Dim worker As New Thread(Sub()
                                         Try
                                             action()
                                         Catch ex As Exception
                                             errorInfo = ExceptionDispatchInfo.Capture(ex)
                                         End Try
                                     End Sub)
            worker.SetApartmentState(ApartmentState.STA)
            worker.Start()
            Assert.True(worker.Join(TimeSpan.FromSeconds(30)), "WPF test did not complete within 30 seconds.")
            If errorInfo IsNot Nothing Then errorInfo.Throw()
        End Sub
    End Class
End Namespace

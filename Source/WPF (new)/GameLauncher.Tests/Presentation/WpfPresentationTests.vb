Option Strict On
Option Explicit On
Option Infer Off

Imports System.Runtime.ExceptionServices
Imports System.Threading
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Documents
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
                         Dim window As New MainWindow(New LauncherSettings() With {.Title = "Test game", .GameExecutablePath = Path.Combine(Path.GetTempPath(), "test-game.exe")})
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
                             Assert.Equal(TextTrimming.None, window.GameTitle.TextTrimming)
                             Assert.True(window.TitleViewport.ClipToBounds)
                             Assert.NotNull(window.TitleViewport.ToolTip)
                             Assert.Equal("Version 1.0.2", window.GameVersion.Text)
                             Assert.Null(window.GameVersion.ToolTip)
                             Assert.Equal(WindowStyle.SingleBorderWindow, window.WindowStyle)
                             Assert.Equal(ResizeMode.CanMinimize, window.ResizeMode)
                             ' An unshown Window is Collapsed and skips its layout pass.
                             ' Measure its visible content directly; no native window needs to be shown.
                             ArrangeContent(window)
                             Assert.True(window.TitleViewport.ScrollLimit > 0)
                             Assert.True(ToolTipService.GetIsEnabled(window.TitleViewport))
                             Assert.Equal(0.0R, window.TitleViewport.ScrollOffset)
                             Assert.True(window.GameTitle.ActualWidth > window.TitleViewport.ActualWidth)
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

        ''' <summary>Checks that a short title stays stationary and overflow is recalculated on resize.</summary>
        <Fact, Trait("Category", "General")>
        Public Sub TitleViewport_ScrollsOnlyWhenTextOverflows()
            AssertEx.SkipUnlessWindows()
            RunOnSta(Sub()
                         Dim title As New TextBlock() With {.Text = "Test game", .FontSize = 30}
                         Dim viewport As New ScrollingTitle() With {.Child = title, .ToolTip = "Test game"}
                         Assert.False(ToolTipService.GetIsEnabled(viewport))
                         viewport.Measure(New Size(400, 60))
                         viewport.Arrange(New Rect(0, 0, 400, 60))
                         Assert.Equal(0.0R, viewport.ScrollLimit)
                         Assert.False(ToolTipService.GetIsEnabled(viewport))
                         viewport.Measure(New Size(40, 60))
                         viewport.Arrange(New Rect(0, 0, 40, 60))
                         Assert.True(viewport.ScrollLimit > 0)
                         Assert.True(ToolTipService.GetIsEnabled(viewport))
                         Assert.Equal(0.0R, viewport.ScrollOffset)
                         viewport.Measure(New Size(400, 60))
                         viewport.Arrange(New Rect(0, 0, 400, 60))
                         Assert.Equal(0.0R, viewport.ScrollLimit)
                         Assert.False(ToolTipService.GetIsEnabled(viewport))
                     End Sub)
        End Sub

        ''' <summary>Checks URL detection, safe schemes, and preservation of surrounding plain text.</summary>
        <Fact, Trait("Category", "General")>
        Public Sub Notes_RecognizeWebLinksWithoutChangingText()
            AssertEx.SkipUnlessWindows()
            RunOnSta(Sub()
                         Dim notes As String = "See (https://example.com/wiki/Test_(game)), HTTP://example.org/?a=1&b=2. ftp://example.com"
                         Dim window As New MainWindow(New LauncherSettings() With {.Title = "Test game", .Notes = notes})
                         Try
                             Dim paragraph As Paragraph = Assert.IsType(Of Paragraph)(window.NotesText.Document.Blocks.FirstBlock)
                             Assert.Equal(notes, New TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text)
                             Dim links As Hyperlink() = paragraph.Inlines.OfType(Of Hyperlink)().ToArray()
                             Assert.Equal(2, links.Length)
                             Assert.Equal("https://example.com/wiki/Test_(game)", links(0).NavigateUri.AbsoluteUri)
                             Assert.Equal("http://example.org/?a=1&b=2", links(1).NavigateUri.AbsoluteUri)
                             Assert.False(NotesRichTextBox.IsWebAddress(New Uri("file:///C:/test.txt")))
                             Assert.False(NotesRichTextBox.IsWebAddress(New Uri("javascript:alert(1)")))
                             Assert.False(NotesRichTextBox.IsWebAddress(New Uri("relative", UriKind.Relative)))
                             Assert.False(NotesRichTextBox.IsWebAddress(Nothing))
                         Finally
                             window.Close()
                         End Try
                     End Sub)
        End Sub

        ''' <summary>Checks that line selection includes the entire clicked line and not the next one.</summary>
        <Fact, Trait("Category", "General")>
        Public Sub Notes_SelectCompleteVisualLine()
            AssertEx.SkipUnlessWindows()
            RunOnSta(Sub()
                         Dim window As New MainWindow(New LauncherSettings() With {.Title = "Test game", .Notes = "First line" & Environment.NewLine & "Second line"})
                         Try
                             window.ResourceTabs.SelectedIndex = 2
                             ArrangeContent(window)
                             Dim paragraph As Paragraph = Assert.IsType(Of Paragraph)(window.NotesText.Document.Blocks.FirstBlock)
                             Dim firstRun As Run = Assert.IsType(Of Run)(paragraph.Inlines.FirstInline)
                             Dim secondRun As Run = Assert.IsType(Of Run)(paragraph.Inlines.LastInline)
                             Assert.True(window.NotesText.SelectLineAt(firstRun.ContentStart.GetPositionAtOffset(3)))
                             Assert.Equal("First line", window.NotesText.Selection.Text.TrimEnd(ControlChars.Cr, ControlChars.Lf))
                             Assert.True(window.NotesText.SelectLineAt(secondRun.ContentStart.GetPositionAtOffset(3)))
                             Assert.Equal("Second line", window.NotesText.Selection.Text.TrimEnd(ControlChars.Cr, ControlChars.Lf))
                         Finally
                             window.Close()
                         End Try
                     End Sub)
        End Sub

        ''' <summary>Checks consecutive clicks alternate between line and word without changing the native double-click selection.</summary>
        <Fact, Trait("Category", "General")>
        Public Sub Notes_ConsecutiveClicksAlternateLineAndWord()
            AssertEx.SkipUnlessWindows()
            RunOnSta(Sub()
                         Dim window As New MainWindow(New LauncherSettings() With {.Title = "Test game", .Notes = "First line" & Environment.NewLine & "Second line"})
                         Try
                             window.ResourceTabs.SelectedIndex = 2
                             ArrangeContent(window)
                             Dim paragraph As Paragraph = Assert.IsType(Of Paragraph)(window.NotesText.Document.Blocks.FirstBlock)
                             Dim firstRun As Run = Assert.IsType(Of Run)(paragraph.Inlines.FirstInline)
                             Dim position As TextPointer = firstRun.ContentStart.GetPositionAtOffset(2)
                             Dim notes As NotesRichTextBox = window.NotesText
                             ' Model the word range selected by WPF's native double-click handler.
                             notes.Selection.Select(firstRun.ContentStart, firstRun.ContentStart.GetPositionAtOffset(5))
                             Assert.False(notes.SelectConsecutiveClickAt(position, 2))
                             For clickCount As Integer = 3 To 8
                                 Assert.True(notes.SelectConsecutiveClickAt(position, clickCount))
                                 Dim expected As String = If(clickCount Mod 2 = 0, "First", "First line")
                                 Assert.Equal(expected, notes.Selection.Text.TrimEnd(ControlChars.Cr, ControlChars.Lf))
                             Next
                         Finally
                             window.Close()
                         End Try
                     End Sub)
        End Sub

        ''' <summary>Checks that triple-click selection extends and contracts by whole lines in both directions.</summary>
        <Fact, Trait("Category", "General")>
        Public Sub Notes_TripleClickDragSelectsWholeLinesFromAnchor()
            AssertEx.SkipUnlessWindows()
            RunOnSta(Sub()
                         Dim text As String = "First line" & Environment.NewLine & "Second line" & Environment.NewLine & "Third line"
                         Dim window As New MainWindow(New LauncherSettings() With {.Title = "Test game", .Notes = text})
                         Try
                             window.ResourceTabs.SelectedIndex = 2
                             ArrangeContent(window)
                             Dim notes As NotesRichTextBox = window.NotesText
                             Dim paragraph As Paragraph = Assert.IsType(Of Paragraph)(notes.Document.Blocks.FirstBlock)
                             Dim runs As Run() = paragraph.Inlines.OfType(Of Run)().ToArray()
                             Dim first As TextPointer = runs(0).ContentStart.GetPositionAtOffset(2)
                             Dim middle As TextPointer = runs(1).ContentStart.GetPositionAtOffset(2)
                             Dim last As TextPointer = runs(2).ContentStart.GetPositionAtOffset(2)
                             notes.Selection.Select(runs(1).ContentStart, runs(1).ContentStart.GetPositionAtOffset(6))
                             Assert.True(notes.SelectConsecutiveClickAt(middle, 3))
                             Assert.Equal("Second line", notes.Selection.Text.TrimEnd(ControlChars.Cr, ControlChars.Lf))

                             notes.ExtendSelectionTo(last)
                             Assert.Equal("Second line" & Environment.NewLine & "Third line", notes.Selection.Text.TrimEnd(ControlChars.Cr, ControlChars.Lf))
                             notes.ExtendSelectionTo(middle)
                             Assert.Equal("Second line", notes.Selection.Text.TrimEnd(ControlChars.Cr, ControlChars.Lf))
                             notes.ExtendSelectionTo(first)
                             Assert.Equal("First line" & Environment.NewLine & "Second line", notes.Selection.Text.TrimEnd(ControlChars.Cr, ControlChars.Lf))
                             notes.ExtendSelectionTo(last)
                             Assert.Equal("Second line" & Environment.NewLine & "Third line", notes.Selection.Text.TrimEnd(ControlChars.Cr, ControlChars.Lf))
                         Finally
                             window.Close()
                         End Try
                     End Sub)
        End Sub

        ''' <summary>Checks that dragging a wrapped line selects visual lines instead of the entire paragraph.</summary>
        <Fact, Trait("Category", "General")>
        Public Sub Notes_TripleClickDragIncludesWrappedVisualLines()
            AssertEx.SkipUnlessWindows()
            RunOnSta(Sub()
                         Dim text As String = String.Concat(Enumerable.Repeat("A long note with words to wrap. ", 12))
                         Dim window As New MainWindow(New LauncherSettings() With {.Title = "Test game", .Notes = text})
                         Try
                             window.ResourceTabs.SelectedIndex = 2
                             ArrangeContent(window)
                             Dim notes As NotesRichTextBox = window.NotesText
                             Dim paragraph As Paragraph = Assert.IsType(Of Paragraph)(notes.Document.Blocks.FirstBlock)
                             Dim run As Run = Assert.IsType(Of Run)(paragraph.Inlines.FirstInline)
                             Dim first As TextPointer = run.ContentStart.GetPositionAtOffset(2)
                             Dim start As TextPointer = first.GetLineStartPosition(0)
                             Dim second As TextPointer = start.GetLineStartPosition(1)
                             Assert.NotNull(second)
                             Dim third As TextPointer = second.GetLineStartPosition(1)
                             Assert.NotNull(third)
                             Assert.True(notes.SelectLineAt(first))
                             Assert.Equal(New TextRange(start, second).Text, notes.Selection.Text)
                             notes.ExtendSelectionTo(second.GetPositionAtOffset(2))
                             Assert.Equal(New TextRange(start, third).Text, notes.Selection.Text)
                             notes.ExtendSelectionTo(first)
                             Assert.Equal(New TextRange(start, second).Text, notes.Selection.Text)
                         Finally
                             window.Close()
                         End Try
                     End Sub)
        End Sub

        ''' <summary>Checks that the first visit to Notes does not enable its caret, regardless of tab order.</summary>
        <Theory, InlineData(False), InlineData(True)>
        Public Sub Notes_InitialTabVisitDoesNotEnableCaret(visitToolsFirst As Boolean)
            AssertEx.SkipUnlessWindows()
            RunOnSta(Sub()
                         Dim window As New MainWindow(New LauncherSettings() With {.Title = "Test game", .Notes = "First line"})
                         Try
                             ArrangeContent(window)
                             Assert.False(window.NotesText.IsReadOnlyCaretVisible)
                             If visitToolsFirst Then
                                 window.ResourceTabs.SelectedIndex = 1
                                 ArrangeContent(window)
                             End If
                             window.ResourceTabs.SelectedIndex = 2
                             ArrangeContent(window)
                             Assert.False(window.NotesText.IsReadOnlyCaretVisible)
                             Assert.True(window.NotesText.IsInactiveSelectionHighlightEnabled)
                         Finally
                             window.Close()
                         End Try
                     End Sub)
        End Sub

        ''' <summary>Checks that successive clicks remain in one sequence even after the initial double-click time has elapsed.</summary>
        <Fact, Trait("Category", "General")>
        Public Sub Notes_ClickSequenceUsesRollingTiming()
            AssertEx.SkipUnlessWindows()
            RunOnSta(Sub()
                         Dim notes As New NotesRichTextBox()
                         Dim interval As Integer = System.Windows.Forms.SystemInformation.DoubleClickTime
                         Dim stepTime As Integer = Math.Max(1, interval \ 2)
                         Dim location As New Point(100, 100)
                         For clickCount As Integer = 1 To 8
                             Assert.Equal(clickCount, notes.RegisterClick(location, clickCount * stepTime))
                         Next
                         Assert.Equal(1, notes.RegisterClick(location, 8 * stepTime + interval))
                         Assert.Equal(1, notes.RegisterClick(New Point(10000, 10000), 8 * stepTime + interval + 1))
                     End Sub)
        End Sub

        ''' <summary>Checks that Notes retains its selection when switching tabs and permits inactive highlighting.</summary>
        <Fact, Trait("Category", "General")>
        Public Sub Notes_SelectionSurvivesTabChanges()
            AssertEx.SkipUnlessWindows()
            RunOnSta(Sub()
                         Dim window As New MainWindow(New LauncherSettings() With {.Title = "Test game", .Notes = "First line"})
                         Try
                             window.ResourceTabs.SelectedIndex = 2
                             ArrangeContent(window)
                             Dim paragraph As Paragraph = Assert.IsType(Of Paragraph)(window.NotesText.Document.Blocks.FirstBlock)
                             Dim firstRun As Run = Assert.IsType(Of Run)(paragraph.Inlines.FirstInline)
                             window.NotesText.Selection.Select(firstRun.ContentStart, firstRun.ContentStart.GetPositionAtOffset(5))
                             Assert.True(window.NotesText.IsInactiveSelectionHighlightEnabled)
                             window.ResourceTabs.SelectedIndex = 0
                             ArrangeContent(window)
                             window.ResourceTabs.SelectedIndex = 1
                             ArrangeContent(window)
                             window.ResourceTabs.SelectedIndex = 2
                             ArrangeContent(window)
                             Assert.Equal("First", window.NotesText.Selection.Text)
                             Assert.False(window.NotesText.IsReadOnlyCaretVisible)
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
                             Dim paragraph As Paragraph = Assert.IsType(Of Paragraph)(window.NotesText.Document.Blocks.FirstBlock)
                             Assert.Equal("No notes for this game.", New TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text)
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
                             window.NotesText.SetNotes(String.Join(Environment.NewLine, Enumerable.Repeat("Long notes content.", 1000)))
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

        ''' <summary>Checks that unconfigured actions have no tooltips and notes hide the initial caret.</summary>
        <Fact>
        Public Sub UnconfiguredActions_HaveNoToolTips_AndNotesHideTheInitialCaret()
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
                                 Assert.Null(button.ToolTip)
                                 Assert.False(ToolTipService.GetShowOnDisabled(button))
                             Next

                             Assert.Equal("Click to enlarge the game cover", CStr(window.CoverButton.ToolTip))
                             Assert.Null(window.TrainerToggle.ToolTip)
                             Assert.Null(window.XpadderToggle.ToolTip)
                             Assert.True(window.NotesText.IsReadOnly)
                             Assert.True(window.NotesText.IsDocumentEnabled)
                             Assert.False(window.NotesText.IsReadOnlyCaretVisible)
                             Assert.Equal(System.Windows.Input.Cursors.IBeam, window.NotesText.Cursor)
                             Assert.NotNull(window.NotesText.CaretBrush)

                         Finally
                             window.Close()
                         End Try
                     End Sub)
        End Sub

        ''' <summary>Checks that configured paths and URLs keep their descriptive tooltips even when disabled.</summary>
        <Fact, Trait("Category", "General")>
        Public Sub ConfiguredActions_KeepTargetToolTips()
            AssertEx.SkipUnlessWindows()
            RunOnSta(Sub()
                         Using temp As New TempDirectory()
                             Dim settings As New LauncherSettings() With {
                                 .Title = "Test game", .GameExecutablePath = temp.Combine("game.exe"),
                                 .SteamUrl = "https://store.steampowered.com/", .GamefaqsUrl = "https://gamefaqs.gamespot.com/",
                                 .PCGamingWikiUrl = "https://www.pcgamingwiki.com/", .GameSaveDirectory = temp.Combine("saves"),
                                 .GameSaveBackupDirectory = temp.Combine("save-backup"), .GameConfigDirectory = temp.Combine("config"),
                                 .GameConfigBackupDirectory = temp.Combine("config-backup"), .TrainerExecutablePath = temp.Combine("trainer.exe"),
                                 .XpadderExecutablePath = temp.Combine("xpadder.exe"), .XpadderProfilePath = temp.Combine("game.xpadderprofile")}
                             Dim window As New MainWindow(settings)
                             Try
                                 Dim buttons As Button() = {window.LaunchButton, window.GameFolderButton, window.SteamButton,
                                     window.GameFaqsButton, window.WikiButton, window.SaveOpenButton, window.SaveBackupButton,
                                     window.ConfigOpenButton, window.ConfigBackupButton, window.TrainerRunButton, window.TrainerFolderButton,
                                     window.XpadderRunButton, window.XpadderFolderButton, window.ProfileButton}
                                 Dim targets As String() = {settings.GameExecutablePath, settings.GameExecutablePath, settings.SteamUrl,
                                     settings.GamefaqsUrl, settings.PCGamingWikiUrl, settings.GameSaveDirectory, settings.GameSaveBackupDirectory,
                                     settings.GameConfigDirectory, settings.GameConfigBackupDirectory, settings.TrainerExecutablePath, settings.TrainerExecutablePath,
                                     settings.XpadderExecutablePath, settings.XpadderExecutablePath, settings.XpadderProfilePath}
                                 For i As Integer = 0 To buttons.Length - 1
                                     Dim description As TextBlock = Assert.IsType(Of TextBlock)(buttons(i).ToolTip)
                                     Assert.EndsWith(Environment.NewLine & Environment.NewLine & targets(i), description.Text, StringComparison.Ordinal)
                                     Assert.True(ToolTipService.GetShowOnDisabled(buttons(i)))
                                 Next
                                 Assert.False(window.LaunchButton.IsEnabled)
                             Finally
                                 window.Close()
                             End Try
                         End Using
                     End Sub)
        End Sub

        ''' <summary>Checks that Browse remains actionable with only a backup path, but has no unconfigured target tooltip.</summary>
        <Fact, Trait("Category", "General")>
        Public Sub BackupOnly_BrowseHasNoTargetToolTip()
            AssertEx.SkipUnlessWindows()
            RunOnSta(Sub()
                         Using temp As New TempDirectory()
                             Dim window As New MainWindow(New LauncherSettings() With {.Title = "Test game",
                                 .GameSaveBackupDirectory = temp.Combine("save-backup"), .GameConfigBackupDirectory = temp.Combine("config-backup")})
                             Try
                                 Assert.True(window.SaveOpenButton.IsEnabled)
                                 Assert.True(window.ConfigOpenButton.IsEnabled)
                                 Assert.Null(window.SaveOpenButton.ToolTip)
                                 Assert.Null(window.ConfigOpenButton.ToolTip)
                                 Assert.NotNull(window.SaveBackupButton.ToolTip)
                                 Assert.NotNull(window.ConfigBackupButton.ToolTip)
                             Finally
                                 window.Close()
                             End Try
                         End Using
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
                             Dim settings As New LauncherSettings() With {.Title = "Test game", .GameExecutablePath = temp.Combine("game.exe"),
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

        ''' <summary>Verifies the themed OK dialog has the correct default action and system icon.</summary>
        <Fact, Trait("Category", "General")>
        Public Sub MessageDialog_UsesStandardOkButton()
            AssertEx.SkipUnlessWindows()
            RunOnSta(Sub()
                         Dim dialog As New ThemedMessageBoxWindow("Test message", "Test title", MessageBoxButton.OK, MessageBoxImage.Information)
                         Try
                             Assert.Equal("Test title", dialog.Title)
                             Assert.Equal("Test message", dialog.TextBlockMessage.Text)
                             Assert.Equal(Visibility.Visible, dialog.ButtonOk.Visibility)
                             Assert.Equal("OK", CStr(dialog.ButtonOk.Content))
                             Assert.True(dialog.ButtonOk.IsDefault)
                             Assert.True(dialog.ButtonOk.IsCancel)
                             Assert.Equal(Visibility.Collapsed, dialog.ButtonYes.Visibility)
                             Assert.Equal(Visibility.Collapsed, dialog.ButtonNo.Visibility)
                             Assert.NotNull(dialog.ImageIcon.Source)
                             Assert.Equal(MessageBoxResult.OK, dialog.Result)
                             Assert.NotNull(dialog.Resources("MainBackground"))
                             Assert.False(dialog.ShowInTaskbar)
                         Finally
                             dialog.Close()
                         End Try
                     End Sub)
        End Sub

        ''' <summary>Verifies Yes/No prompts cannot select Yes through implicit dismissal.</summary>
        <Fact, Trait("Category", "General")>
        Public Sub MessageDialog_UsesStandardYesNoButtons()
            AssertEx.SkipUnlessWindows()
            RunOnSta(Sub()
                         Dim dialog As New ThemedMessageBoxWindow("Create folder?", "Test title", MessageBoxButton.YesNo, MessageBoxImage.Question)
                         Try
                             Assert.Equal(Visibility.Collapsed, dialog.ButtonOk.Visibility)
                             Assert.Equal(Visibility.Visible, dialog.ButtonYes.Visibility)
                             Assert.Equal(Visibility.Visible, dialog.ButtonNo.Visibility)
                             Assert.Equal("_Yes", CStr(dialog.ButtonYes.Content))
                             Assert.Equal("_No", CStr(dialog.ButtonNo.Content))
                             Assert.True(dialog.ButtonYes.IsDefault)
                             Assert.False(dialog.ButtonNo.IsCancel)
                             Assert.Equal(MessageBoxResult.No, dialog.Result)
                         Finally
                             dialog.Close()
                         End Try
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

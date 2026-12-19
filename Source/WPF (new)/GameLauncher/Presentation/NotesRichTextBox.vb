#Region " Option Statements "

Option Strict On
Option Explicit On
Option Infer Off

#End Region

#Region " Imports "

Imports System.Text.RegularExpressions
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Controls.Primitives
Imports System.Windows.Documents
Imports System.Windows.Input
Imports System.Windows.Media
Imports System.Windows.Threading

#End Region

#Region " NotesRichTextBox "

Namespace Presentation
    ''' <summary>Displays selectable, read-only notes with web links and visual-line selection.</summary>
    Public NotInheritable Class NotesRichTextBox
        Inherits RichTextBox

        ''' <summary>Finds candidate HTTP and HTTPS addresses in plain text.</summary>
        Private Shared ReadOnly webAddress As New Regex("(?<!\w)https?://[^\s<>""']+", RegexOptions.IgnoreCase Or RegexOptions.CultureInvariant, TimeSpan.FromSeconds(30))
        ''' <summary>The unit of text selected by a custom mouse gesture.</summary>
        Private Enum SelectionUnit
            ''' <summary>A text insertion position.</summary>
            Character
            ''' <summary>A word or punctuation group.</summary>
            Word
            ''' <summary>A displayed text line.</summary>
            VisualLine
        End Enum

        ''' <summary>Indicates that the custom selection owns the current mouse press.</summary>
        Private multipleClickPress As Boolean
        ''' <summary>The start of the unit originally clicked.</summary>
        Private dragAnchorStart As TextPointer
        ''' <summary>The end of the unit originally clicked.</summary>
        Private dragAnchorEnd As TextPointer
        ''' <summary>The unit to extend or contract during dragging.</summary>
        Private dragUnit As SelectionUnit
        ''' <summary>Distinguishes a drag from a stationary click.</summary>
        Private dragMoved As Boolean
        ''' <summary>The starting mouse location in screen coordinates.</summary>
        Private dragOrigin As Point
        ''' <summary>Continues scrolling while the pointer is held outside the viewport.</summary>
        Private ReadOnly dragScrollTimer As DispatcherTimer
        ''' <summary>Tracks the click sequence relative to the preceding click, rather than its first timestamp.</summary>
        Private consecutiveClickCount As Integer
        Private lastClickTimestamp As Integer
        Private clickOrigin As Point
        ''' <summary>Remembers the native double-click word range for subsequent even clicks.</summary>
        Private wordStart As TextPointer
        Private wordEnd As TextPointer
        ''' <summary>Identifies word, punctuation and whitespace groups when a native word range is unavailable.</summary>
        Private Shared ReadOnly wordGroups As New Regex("[\p{L}\p{M}\p{N}\p{Pc}]+|[^\s\p{L}\p{M}\p{N}\p{Pc}]+|\s+", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(30))

        ''' <summary>Initializes a new instance of the <see cref="NotesRichTextBox"/> class.</summary>
        Public Sub New()
            IsReadOnly = True
            IsDocumentEnabled = True
            IsInactiveSelectionHighlightEnabled = True
            IsReadOnlyCaretVisible = False
            dragScrollTimer = New DispatcherTimer(DispatcherPriority.Input, Dispatcher) With {.Interval = TimeSpan.FromMilliseconds(50)}
            AddHandler dragScrollTimer.Tick, AddressOf DragScrollTimer_Tick
            AddHandler IsKeyboardFocusWithinChanged, AddressOf SelectionFocusChanged
            AddHandler IsVisibleChanged, AddressOf SelectionVisibilityChanged
        End Sub

        ''' <summary>Replaces the document with the original plain text and recognized web links.</summary>
        ''' <param name="text">The notes to display.</param>
        ''' <exception cref="ArgumentNullException">Thrown when the text is Nothing.</exception>
        Friend Sub SetNotes(text As String)
            If text Is Nothing Then Throw New ArgumentNullException(NameOf(text))
            EndCustomSelection()
            wordStart = Nothing
            wordEnd = Nothing
            consecutiveClickCount = 0
            IsReadOnlyCaretVisible = False
            Dim paragraph As New Paragraph() With {.Margin = New Thickness(0)}
            Dim lines As String() = text.Replace(vbCrLf, vbLf).Replace(vbCr, vbLf).Split(ControlChars.Lf)
            For index As Integer = 0 To lines.Length - 1
                If index > 0 Then paragraph.Inlines.Add(New LineBreak())
                AppendLine(paragraph, lines(index))
            Next
            Document = New FlowDocument(paragraph) With {.PagePadding = New Thickness(0)}
            Selection.Select(Document.ContentStart, Document.ContentStart)
            ScrollToHome()
        End Sub

        ''' <summary>Adds text and validated links without interpreting markup or altering punctuation.</summary>
        ''' <param name="paragraph">The destination paragraph.</param>
        ''' <param name="line">A single source line.</param>
        Private Sub AppendLine(paragraph As Paragraph, line As String)
            Dim cursorIndex As Integer = 0
            For Each candidate As Match In webAddress.Matches(line)
                Dim address As String = TrimAddress(candidate.Value)
                Dim destination As Uri = Nothing
                If Not Uri.TryCreate(address, UriKind.Absolute, destination) OrElse Not IsWebAddress(destination) Then Continue For
                If candidate.Index > cursorIndex Then paragraph.Inlines.Add(New Run(line.Substring(cursorIndex, candidate.Index - cursorIndex)))
                Dim link As New Hyperlink(New Run(address)) With {.NavigateUri = destination, .Cursor = Cursors.Hand}
                link.SetResourceReference(TextElement.ForegroundProperty, "NotesLink")
                Dim hint As New TextBlock() With {.Text = address, .TextWrapping = TextWrapping.Wrap, .MaxWidth = 420}
                hint.SetResourceReference(FrameworkElement.StyleProperty, "PopupRendering")
                link.ToolTip = hint
                paragraph.Inlines.Add(link)
                cursorIndex = candidate.Index + address.Length
            Next
            If cursorIndex < line.Length Then paragraph.Inlines.Add(New Run(line.Substring(cursorIndex)))
        End Sub

        ''' <summary>Excludes sentence punctuation and unmatched closing delimiters from a link.</summary>
        ''' <param name="value">The candidate address.</param>
        ''' <returns>The address without surrounding prose punctuation.</returns>
        Private Shared Function TrimAddress(value As String) As String
            Dim result As String = value
            Do While result.Length > 0
                Dim last As Char = result(result.Length - 1)
                If ".,;:!?".IndexOf(last) >= 0 OrElse
                    (last = ")"c AndAlso CountCharacter(result, ")"c) > CountCharacter(result, "("c)) OrElse
                    (last = "]"c AndAlso CountCharacter(result, "]"c) > CountCharacter(result, "["c)) OrElse
                    (last = "}"c AndAlso CountCharacter(result, "}"c) > CountCharacter(result, "{"c)) Then
                    result = result.Substring(0, result.Length - 1)
                Else
                    Exit Do
                End If
            Loop
            Return result
        End Function

        ''' <summary>Counts occurrences of a delimiter in a candidate address.</summary>
        ''' <param name="value">The address.</param>
        ''' <param name="character">The delimiter.</param>
        ''' <returns>The number of occurrences.</returns>
        Private Shared Function CountCharacter(value As String, character As Char) As Integer
            Dim count As Integer = 0
            For Each current As Char In value
                If current = character Then count += 1
            Next
            Return count
        End Function

        ''' <summary>Determines whether an absolute URI can be opened as a web address.</summary>
        ''' <param name="destination">The URI, if successfully parsed.</param>
        ''' <returns>True only for HTTP or HTTPS URIs with a host.</returns>
        Friend Shared Function IsWebAddress(destination As Uri) As Boolean
            Return destination IsNot Nothing AndAlso destination.IsAbsoluteUri AndAlso destination.Host.Length > 0 AndAlso
                (String.Equals(destination.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) OrElse
                 String.Equals(destination.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        End Function

        ''' <inheritdoc/>
        Protected Overrides Sub OnPreviewMouseLeftButtonDown(e As MouseButtonEventArgs)
            EndCustomSelection()
            If IsScrollBarSource(e.OriginalSource) Then
                consecutiveClickCount = 0
                MyBase.OnPreviewMouseLeftButtonDown(e)
                Return
            End If

            ' A tab can receive keyboard focus automatically. Only text input by the mouse
            ' enables the read-only caret; gaining focus alone must never show it.
            Dim position As TextPointer = GetPositionFromPoint(e.GetPosition(Me), True)
            If position IsNot Nothing Then IsReadOnlyCaretVisible = True

            If Keyboard.Modifiers <> ModifierKeys.None Then
                consecutiveClickCount = 0
                MyBase.OnPreviewMouseLeftButtonDown(e)
                Return
            End If

            Dim clickCount As Integer = RegisterClick(PointToScreen(e.GetPosition(Me)), e.Timestamp)
            If clickCount <= 2 Then
                wordStart = Nothing
                wordEnd = Nothing
            End If

            ' Keep native character and double-click word dragging whenever the counters agree.
            ' After that, custom selection must own the complete down/move/up gesture.
            If position IsNot Nothing AndAlso (clickCount >= 3 OrElse clickCount <> e.ClickCount) Then
                Focus()
                Dim handled As Boolean
                If clickCount = 1 Then
                    BeginRangeSelection(position, position, SelectionUnit.Character)
                    handled = True
                ElseIf clickCount = 2 Then
                    RememberWordAt(position)
                    handled = wordStart IsNot Nothing AndAlso wordEnd IsNot Nothing
                    If handled Then BeginRangeSelection(wordStart, wordEnd, SelectionUnit.Word)
                Else
                    handled = SelectConsecutiveClickAt(position, clickCount)
                End If
                If handled Then
                    dragOrigin = PointToScreen(e.GetPosition(Me))
                    dragMoved = False
                    multipleClickPress = True
                    If CaptureMouse() Then
                        dragScrollTimer.Start()
                    Else
                        ' Still consume this press/release, but do not attempt a drag without capture.
                        dragAnchorStart = Nothing
                        dragAnchorEnd = Nothing
                    End If
                    e.Handled = True
                    Return
                End If
            End If
            MyBase.OnPreviewMouseLeftButtonDown(e)
        End Sub

        ''' <inheritdoc/>
        Protected Overrides Sub OnPreviewMouseMove(e As MouseEventArgs)
            If multipleClickPress Then
                If e.LeftButton <> MouseButtonState.Pressed Then
                    EndCustomSelection()
                ElseIf IsMouseCaptured Then
                    UpdateDragSelection(e.GetPosition(Me), False)
                    e.Handled = True
                    Return
                End If
            End If
            MyBase.OnPreviewMouseMove(e)
        End Sub

        ''' <inheritdoc/>
        Protected Overrides Sub OnPreviewMouseLeftButtonUp(e As MouseButtonEventArgs)
            If multipleClickPress Then
                If IsMouseCaptured Then UpdateDragSelection(e.GetPosition(Me), False)
                EndCustomSelection()
                e.Handled = True
                Return
            End If
            MyBase.OnPreviewMouseLeftButtonUp(e)
        End Sub

        ''' <inheritdoc/>
        Protected Overrides Sub OnLostMouseCapture(e As MouseEventArgs)
            If multipleClickPress AndAlso Not IsMouseCaptured Then EndCustomSelection()
            MyBase.OnLostMouseCapture(e)
        End Sub

        Private Sub SelectionFocusChanged(sender As Object, e As DependencyPropertyChangedEventArgs)
            If Not IsKeyboardFocusWithin Then ResetSelectionInteraction()
        End Sub

        Private Sub SelectionVisibilityChanged(sender As Object, e As DependencyPropertyChangedEventArgs)
            If Not IsVisible Then ResetSelectionInteraction()
        End Sub

        Private Sub ResetSelectionInteraction()
            IsReadOnlyCaretVisible = False
            consecutiveClickCount = 0
            EndCustomSelection()
            ' Do not clear Selection: inactive highlighting must survive a tab change.
        End Sub

        Private Sub EndCustomSelection()
            dragScrollTimer.Stop()
            If dragMoved Then consecutiveClickCount = 0
            Dim releaseCapture As Boolean = multipleClickPress AndAlso IsMouseCaptured
            multipleClickPress = False
            dragMoved = False
            dragAnchorStart = Nothing
            dragAnchorEnd = Nothing
            If releaseCapture Then ReleaseMouseCapture()
        End Sub

        Private Sub DragScrollTimer_Tick(sender As Object, e As EventArgs)
            If Not multipleClickPress OrElse Not IsMouseCaptured OrElse Mouse.LeftButton <> MouseButtonState.Pressed Then
                EndCustomSelection()
                Return
            End If
            UpdateDragSelection(Mouse.GetPosition(Me), True)
        End Sub

        ''' <summary>Updates the selection at the mouse position and scrolls when dragging beyond the viewport.</summary>
        Private Sub UpdateDragSelection(location As Point, scrollOutside As Boolean)
            If dragAnchorStart Is Nothing OrElse dragAnchorEnd Is Nothing Then Return
            Dim screenLocation As Point = PointToScreen(location)
            Dim tolerance As System.Drawing.Size = System.Windows.Forms.SystemInformation.DoubleClickSize
            If Math.Abs(screenLocation.X - dragOrigin.X) >= tolerance.Width OrElse
                Math.Abs(screenLocation.Y - dragOrigin.Y) >= tolerance.Height Then dragMoved = True
            If Not dragMoved AndAlso screenLocation = dragOrigin Then Return
            If scrollOutside AndAlso Not dragMoved Then Return

            Dim host As ScrollViewer = TryCast(GetTemplateChild("PART_ContentHost"), ScrollViewer)
            Dim viewport As ScrollContentPresenter = Nothing
            If host IsNot Nothing AndAlso host.Template IsNot Nothing Then
                viewport = TryCast(host.Template.FindName("PART_ScrollContentPresenter", host), ScrollContentPresenter)
            End If
            If viewport IsNot Nothing AndAlso viewport.ActualWidth > 0 AndAlso viewport.ActualHeight > 0 Then
                Dim local As Point = TranslatePoint(location, viewport)
                Dim outside As Boolean = local.Y < 0 OrElse local.Y >= viewport.ActualHeight
                If scrollOutside AndAlso outside Then
                    If local.Y < 0 Then
                        host.LineUp()
                    Else
                        host.LineDown()
                    End If
                    host.UpdateLayout()
                    dragMoved = True
                ElseIf scrollOutside Then
                    ' Mouse moves, not the timer, update selections inside the viewport.
                    Return
                End If
                local.X = Math.Max(0, Math.Min(local.X, viewport.ActualWidth - 0.1R))
                local.Y = Math.Max(0, Math.Min(local.Y, viewport.ActualHeight - 0.1R))
                location = viewport.TranslatePoint(local, Me)
            ElseIf scrollOutside Then
                Return
            End If

            Dim position As TextPointer = GetPositionFromPoint(location, True)
            If position IsNot Nothing Then ExtendSelectionTo(position)
        End Sub

        ''' <summary>Counts consecutive clicks using the system double-click time and distance.</summary>
        ''' <param name="screenPosition">The physical screen coordinates of the click.</param>
        ''' <param name="timestamp">The input event timestamp in milliseconds.</param>
        ''' <returns>The current count in the click sequence.</returns>
        Friend Function RegisterClick(screenPosition As Point, timestamp As Integer) As Integer
            Dim elapsed As Long = CLng(timestamp) - CLng(lastClickTimestamp)
            Dim tolerance As System.Drawing.Size = System.Windows.Forms.SystemInformation.DoubleClickSize
            If consecutiveClickCount = 0 OrElse elapsed < 0 OrElse
                elapsed >= System.Windows.Forms.SystemInformation.DoubleClickTime OrElse
                Math.Abs(screenPosition.X - clickOrigin.X) >= tolerance.Width OrElse
                Math.Abs(screenPosition.Y - clickOrigin.Y) >= tolerance.Height Then
                consecutiveClickCount = 1
                clickOrigin = screenPosition
            Else
                consecutiveClickCount += 1
            End If
            lastClickTimestamp = timestamp
            Return consecutiveClickCount
        End Function

        ''' <summary>Identifies scrollbar input so it is never interpreted as a text selection gesture.</summary>
        Private Shared Function IsScrollBarSource(source As Object) As Boolean
            Dim current As Visual = TryCast(source, Visual)
            While current IsNot Nothing
                If TypeOf current Is ScrollBar Then Return True
                current = TryCast(VisualTreeHelper.GetParent(current), Visual)
            End While
            Return False
        End Function

        ''' <summary>Alternates between visual-line selection and native word selection after a double click.</summary>
        ''' <param name="position">The clicked text position.</param>
        ''' <param name="clickCount">The consecutive click count tracked by this control.</param>
        ''' <returns>True when the click was handled.</returns>
        Friend Function SelectConsecutiveClickAt(position As TextPointer, clickCount As Integer) As Boolean
            If position Is Nothing OrElse clickCount < 3 Then Return False

            If clickCount = 3 Then
                ' The second click was handled by WPF itself, including its word boundaries.
                If Not Selection.IsEmpty AndAlso position.CompareTo(Selection.Start) >= 0 AndAlso
                    position.CompareTo(Selection.End) <= 0 Then
                    wordStart = Selection.Start
                    wordEnd = Selection.End
                Else
                    RememberWordAt(position)
                End If
            End If

            If clickCount Mod 2 <> 0 Then Return SelectLineAt(position)

            If wordStart Is Nothing OrElse wordEnd Is Nothing OrElse position.CompareTo(wordStart) < 0 OrElse
                position.CompareTo(wordEnd) > 0 Then
                RememberWordAt(position)
            End If
            If wordStart Is Nothing OrElse wordEnd Is Nothing Then Return False
            BeginRangeSelection(wordStart, wordEnd, SelectionUnit.Word)
            Return True
        End Function

        ''' <summary>Finds a word at the clicked position if no native double-click selection is available.</summary>
        Private Sub RememberWordAt(position As TextPointer)
            GetWordRange(position, wordStart, wordEnd)
        End Sub

        Private Shared Function GetWordRange(position As TextPointer, ByRef first As TextPointer, ByRef last As TextPointer) As Boolean
            first = Nothing
            last = Nothing
            Dim before As String = position.GetTextInRun(LogicalDirection.Backward)
            Dim after As String = position.GetTextInRun(LogicalDirection.Forward)
            Dim runText As String = before & after
            If runText.Length = 0 Then Return False
            Dim index As Integer = before.Length
            If index = runText.Length OrElse (index > 0 AndAlso position.LogicalDirection = LogicalDirection.Backward) Then index -= 1
            For Each group As Match In wordGroups.Matches(runText)
                If index < group.Index OrElse index >= group.Index + group.Length Then Continue For
                first = position.GetPositionAtOffset(group.Index - before.Length, LogicalDirection.Forward)
                last = position.GetPositionAtOffset(group.Index + group.Length - before.Length, LogicalDirection.Backward)
                Return first IsNot Nothing AndAlso last IsNot Nothing
            Next
            Return False
        End Function

        ''' <summary>Selects the displayed line containing the supplied position, including wrapped lines.</summary>
        ''' <param name="position">The position within the laid-out document.</param>
        ''' <returns>True when a line could be selected.</returns>
        Friend Function SelectLineAt(position As TextPointer) As Boolean
            Dim first As TextPointer = Nothing
            Dim last As TextPointer = Nothing
            If Not GetLineRange(position, first, last) Then Return False
            BeginRangeSelection(first, last, SelectionUnit.VisualLine)
            Return True
        End Function

        Private Function GetLineRange(position As TextPointer, ByRef first As TextPointer, ByRef last As TextPointer) As Boolean
            first = Nothing
            last = Nothing
            If position Is Nothing Then Return False
            first = position.GetLineStartPosition(0)
            If first Is Nothing Then Return False
            last = first.GetLineStartPosition(1)
            If last Is Nothing Then last = Document.ContentEnd.GetInsertionPosition(LogicalDirection.Backward)
            Return last IsNot Nothing AndAlso last.CompareTo(first) >= 0
        End Function

        Private Sub BeginRangeSelection(first As TextPointer, last As TextPointer, unit As SelectionUnit)
            dragAnchorStart = first
            dragAnchorEnd = last
            dragUnit = unit
            Selection.Select(first, last)
        End Sub

        ''' <summary>Extends or contracts the selection by whole units relative to its original anchor.</summary>
        ''' <param name="position">The text position under the pointer.</param>
        Friend Sub ExtendSelectionTo(position As TextPointer)
            If position Is Nothing OrElse dragAnchorStart Is Nothing OrElse dragAnchorEnd Is Nothing Then Return
            Dim first As TextPointer = position
            Dim last As TextPointer = position
            Select Case dragUnit
                Case SelectionUnit.VisualLine
                    If Not GetLineRange(position, first, last) Then Return
                Case SelectionUnit.Word
                    ' Reuse the original WPF word range while the pointer is over it.
                    If position.CompareTo(dragAnchorStart) >= 0 AndAlso position.CompareTo(dragAnchorEnd) <= 0 Then
                        first = dragAnchorStart
                        last = dragAnchorEnd
                    ElseIf Not GetWordRange(position, first, last) Then
                        first = position
                        last = position
                    End If
            End Select

            If first.CompareTo(dragAnchorStart) < 0 Then
                Selection.Select(dragAnchorEnd, first)
                dragMoved = True
            ElseIf last.CompareTo(dragAnchorEnd) > 0 Then
                Selection.Select(dragAnchorStart, last)
                dragMoved = True
            Else
                Selection.Select(dragAnchorStart, dragAnchorEnd)
            End If
        End Sub
    End Class
End Namespace

#End Region

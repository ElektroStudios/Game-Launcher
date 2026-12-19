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

#End Region

#Region " NotesRichTextBox "

Namespace Presentation
    ''' <summary>Displays selectable, read-only notes with web links and visual-line selection.</summary>
    Public NotInheritable Class NotesRichTextBox
        Inherits RichTextBox

        ''' <summary>Finds candidate HTTP and HTTPS addresses in plain text.</summary>
        Private Shared ReadOnly webAddress As New Regex("(?<!\w)https?://[^\s<>""']+", RegexOptions.IgnoreCase Or RegexOptions.CultureInvariant)
        ''' <summary>Suppresses the release corresponding to a handled multiple click.</summary>
        Private multipleClickPress As Boolean
        ''' <summary>Tracks the click sequence relative to the preceding click, rather than its first timestamp.</summary>
        Private consecutiveClickCount As Integer
        Private lastClickTimestamp As Integer
        Private clickOrigin As Point
        ''' <summary>Remembers the native double-click word range for subsequent even clicks.</summary>
        Private wordStart As TextPointer
        Private wordEnd As TextPointer
        ''' <summary>Identifies word, punctuation and whitespace groups when a native word range is unavailable.</summary>
        Private Shared ReadOnly wordGroups As New Regex("[\p{L}\p{M}\p{N}\p{Pc}]+|[^\s\p{L}\p{M}\p{N}\p{Pc}]+|\s+", RegexOptions.CultureInvariant)

        ''' <summary>Initializes a new instance of the <see cref="NotesRichTextBox"/> class.</summary>
        Public Sub New()
            IsReadOnly = True
            IsDocumentEnabled = True
            IsInactiveSelectionHighlightEnabled = True
        End Sub

        ''' <summary>Replaces the document with the original plain text and recognized web links.</summary>
        ''' <param name="text">The notes to display.</param>
        ''' <exception cref="ArgumentNullException">Thrown when the text is Nothing.</exception>
        Friend Sub SetNotes(text As String)
            If text Is Nothing Then Throw New ArgumentNullException(NameOf(text))
            wordStart = Nothing
            wordEnd = Nothing
            multipleClickPress = False
            consecutiveClickCount = 0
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
            multipleClickPress = False
            If Keyboard.Modifiers <> ModifierKeys.None OrElse IsScrollBarSource(e.OriginalSource) Then
                consecutiveClickCount = 0
                MyBase.OnPreviewMouseLeftButtonDown(e)
                Return
            End If

            Dim clickCount As Integer = RegisterClick(PointToScreen(e.GetPosition(Me)), e.Timestamp)
            If clickCount <= 2 Then
                wordStart = Nothing
                wordEnd = Nothing
            End If

            ' Preserve WPF's native first and second clicks (including double-click dragging).
            ' Its own click count can reset mid-sequence because it times from the first click.
            If clickCount >= 3 OrElse clickCount <> e.ClickCount Then
                Dim position As TextPointer = GetPositionFromPoint(e.GetPosition(Me), True)
                If position IsNot Nothing Then
                    Focus()
                    Dim handled As Boolean
                    If clickCount = 1 Then
                        Selection.Select(position, position)
                        handled = True
                    ElseIf clickCount = 2 Then
                        RememberWordAt(position)
                        handled = wordStart IsNot Nothing AndAlso wordEnd IsNot Nothing
                        If handled Then Selection.Select(wordStart, wordEnd)
                    Else
                        handled = SelectConsecutiveClickAt(position, clickCount)
                    End If
                    If handled Then
                        multipleClickPress = True
                        e.Handled = True
                        Return
                    End If
                End If
            End If
            MyBase.OnPreviewMouseLeftButtonDown(e)
        End Sub

        ''' <inheritdoc/>
        Protected Overrides Sub OnPreviewMouseLeftButtonUp(e As MouseButtonEventArgs)
            If multipleClickPress Then
                multipleClickPress = False
                e.Handled = True
                Return
            End If
            MyBase.OnPreviewMouseLeftButtonUp(e)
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
            Selection.Select(wordStart, wordEnd)
            Return True
        End Function

        ''' <summary>Finds a word at the clicked position if no native double-click selection is available.</summary>
        Private Sub RememberWordAt(position As TextPointer)
            wordStart = Nothing
            wordEnd = Nothing
            Dim before As String = position.GetTextInRun(LogicalDirection.Backward)
            Dim after As String = position.GetTextInRun(LogicalDirection.Forward)
            Dim runText As String = before & after
            If runText.Length = 0 Then Return
            Dim index As Integer = before.Length
            If index = runText.Length OrElse (index > 0 AndAlso position.LogicalDirection = LogicalDirection.Backward) Then index -= 1
            For Each group As Match In wordGroups.Matches(runText)
                If index < group.Index OrElse index >= group.Index + group.Length Then Continue For
                wordStart = position.GetPositionAtOffset(group.Index - before.Length, LogicalDirection.Forward)
                wordEnd = position.GetPositionAtOffset(group.Index + group.Length - before.Length, LogicalDirection.Backward)
                Exit For
            Next
        End Sub

        ''' <summary>Selects the displayed line containing the supplied position, including wrapped lines.</summary>
        ''' <param name="position">The position within the laid-out document.</param>
        ''' <returns>True when a line could be selected.</returns>
        Friend Function SelectLineAt(position As TextPointer) As Boolean
            If position Is Nothing Then Return False
            Dim first As TextPointer = position.GetLineStartPosition(0)
            If first Is Nothing Then Return False
            Dim last As TextPointer = first.GetLineStartPosition(1)
            If last Is Nothing Then last = Document.ContentEnd.GetInsertionPosition(LogicalDirection.Backward)
            If last.CompareTo(first) < 0 Then Return False
            Selection.Select(first, last)
            Return True
        End Function
    End Class
End Namespace

#End Region

' ***********************************************************************
' Modified : 12-November-2026
' ***********************************************************************

#Region " Public Members Summary "

#Region " Functions "

' Parse(String) As IniSectionCollection
' Serialize(IniSectionCollection) As String

#End Region

#End Region

#Region " Option Statements "

Option Strict On
Option Explicit On
Option Infer Off

#End Region

#Region " Imports "

Imports System.Text
Imports System.Text.RegularExpressions

#End Region

#Region " IniParser "

Namespace IniFiles

    ''' <summary>
    ''' Converts initialization file (INI) text to an <see cref="IniSectionCollection"/>, and vice versa.
    ''' </summary>
    ''' <remarks>
    ''' Supported syntax:
    ''' <list type="bullet">
    ''' <item><description><c>[Section]</c> headers (an optional trailing <c>;comment</c> is allowed).</description></item>
    ''' <item><description><c>Name=Value</c> keys. Spaces around the name and the value are ignored, so
    ''' <c>Version =</c> is the key <c>Version</c> with an empty value.</description></item>
    ''' <item><description>A line without <c>=</c> is a key with an empty value.</description></item>
    ''' <item><description><c>;comment</c> lines, attached to the next key.</description></item>
    ''' <item><description>Blank or whitespace-only lines, CRLF/LF/CR line breaks and a leading BOM character.</description></item>
    ''' </list>
    ''' Malformed content (keys outside a section, empty names, duplicates...) throws an <see cref="IniFormatException"/>.
    ''' </remarks>
    Public NotInheritable Class IniParser

#Region " Private Fields "

        ''' <summary>
        ''' Matches any line break: CRLF, LF or CR.
        ''' </summary>
        Private Shared ReadOnly LineBreakRegex As New Regex("\r\n|\n|\r", RegexOptions.Compiled, TimeSpan.FromSeconds(30))

        ''' <summary>
        ''' The character that starts a comment line.
        ''' </summary>
        Private Const CommentChar As Char = ";"c

        ''' <summary>
        ''' The Unicode byte order mark character, as it appears when a file is decoded without BOM detection.
        ''' </summary>
        Private Const ByteOrderMark As Char = ChrW(&HFEFF)

#End Region

#Region " Constructors "

        ''' <summary>
        ''' Prevents a default instance of the <see cref="IniParser"/> class from being created.
        ''' </summary>
        Private Sub New()
        End Sub

#End Region

#Region " Public Methods "

        ''' <summary>
        ''' Parses the specified initialization file (INI) content.
        ''' </summary>
        ''' <param name="content">The INI content.</param>
        ''' <returns>The parsed sections, in file order.</returns>
        ''' <exception cref="ArgumentNullException">Thrown when <paramref name="content"/> is <see langword="Nothing"/>.</exception>
        ''' <exception cref="IniFormatException">Thrown when the content is malformed.</exception>
        Public Shared Function Parse(ByVal content As String) As IniSectionCollection

            If (content Is Nothing) Then
                Throw New ArgumentNullException(paramName:=NameOf(content))
            End If

            Dim sections As New IniSectionCollection()
            Dim currentSection As IniSection = Nothing
            Dim pendingComment As New StringBuilder()

            Dim lines As String() = LineBreakRegex.Split(content.TrimStart(ByteOrderMark))

            For index As Integer = 0 To lines.Length - 1

                Dim lineNumber As Integer = index + 1
                Dim line As String = lines(index).Trim()

                If (line.Length = 0) Then
                    Continue For

                ElseIf line.StartsWith(CommentChar, StringComparison.Ordinal) Then
                    pendingComment.AppendLine(line.TrimStart(CommentChar))

                ElseIf line.StartsWith("[", StringComparison.Ordinal) Then
                    currentSection = ParseSectionHeader(line, lineNumber, sections)
                    sections.Add(currentSection)

                Else
                    If (currentSection Is Nothing) Then
                        Throw New IniFormatException($"The key ""{line}"" is not inside any [section].", lineNumber)
                    End If

                    Dim key As IniKey = ParseKey(line, lineNumber, currentSection, pendingComment.ToString().TrimEnd())
                    currentSection.Keys.Add(key)
                    pendingComment.Clear()

                End If

            Next index

            Return sections

        End Function

        ''' <summary>
        ''' Converts the specified sections to initialization file (INI) content.
        ''' </summary>
        ''' <param name="sections">The sections.</param>
        ''' <returns>The INI content.</returns>
        ''' <exception cref="ArgumentNullException">Thrown when <paramref name="sections"/> is <see langword="Nothing"/>.</exception>
        Public Shared Function Serialize(ByVal sections As IniSectionCollection) As String

            If (sections Is Nothing) Then
                Throw New ArgumentNullException(paramName:=NameOf(sections))
            End If

            Dim sb As New StringBuilder

            For Each section As IniSection In sections

                ' Write section name.
                sb.AppendLine($"[{section.Name}]")

                If (section.Keys.Count <> 0) Then

                    For Each key As IniKey In section.Keys

                        If Not String.IsNullOrEmpty(key.CommentLine) Then

                            ' Write commentline(s).
                            For Each commentLine As String In LineBreakRegex.Split(key.CommentLine)
                                If (commentLine.Length <> 0) Then
                                    sb.AppendLine(If(commentLine.StartsWith(CommentChar, StringComparison.Ordinal), commentLine, CommentChar & commentLine))
                                End If
                            Next commentLine

                        End If

                        ' Write key.
                        sb.AppendLine($"{key.Name}={key.Value}")

                    Next key

                Else
                    sb.AppendLine()

                End If

                sb.AppendLine()

            Next section

            Return sb.ToString().TrimEnd()

        End Function

#End Region

#Region " Private Methods "

        ''' <summary>
        ''' Parses a <c>[Section]</c> header line.
        ''' </summary>
        ''' <param name="line">The trimmed line, starting with "[".</param>
        ''' <param name="lineNumber">The one-based line number.</param>
        ''' <param name="sections">The sections parsed so far (to detect duplicates).</param>
        ''' <returns>The new (empty) section.</returns>
        ''' <exception cref="IniFormatException">Thrown when the header is malformed or duplicated.</exception>
        Private Shared Function ParseSectionHeader(ByVal line As String, ByVal lineNumber As Integer, ByVal sections As IniSectionCollection) As IniSection

            Dim closingIndex As Integer = line.IndexOf("]"c)
            If (closingIndex = -1) Then
                Throw New IniFormatException($"The section header ""{line}"" has no closing bracket.", lineNumber)
            End If

            Dim remainder As String = line.Substring(closingIndex + 1).Trim()
            If (remainder.Length <> 0) AndAlso Not remainder.StartsWith(CommentChar, StringComparison.Ordinal) Then
                Throw New IniFormatException($"Unexpected text after the section header ""{line}"".", lineNumber)
            End If

            Dim name As String = line.Substring(1, closingIndex - 1).Trim()
            If (name.Length = 0) Then
                Throw New IniFormatException("The section name is empty.", lineNumber)
            End If

            If (name.Contains("["c)) Then
                Throw New IniFormatException($"The section name ""{name}"" contains a '[' character.", lineNumber)
            End If

            If sections.Contains(name) Then
                Throw New IniFormatException($"The section [{name}] is duplicated.", lineNumber)
            End If

            Return New IniSection(name)

        End Function

        ''' <summary>
        ''' Parses a <c>Name=Value</c> key line.
        ''' </summary>
        ''' <param name="line">The trimmed line.</param>
        ''' <param name="lineNumber">The one-based line number.</param>
        ''' <param name="section">The section that will contain the key (to detect duplicates).</param>
        ''' <param name="comment">The comment lines that precede the key.</param>
        ''' <returns>The key.</returns>
        ''' <exception cref="IniFormatException">Thrown when the key is malformed or duplicated.</exception>
        Private Shared Function ParseKey(ByVal line As String, ByVal lineNumber As Integer, ByVal section As IniSection, ByVal comment As String) As IniKey

            Dim name As String
            Dim value As String

            Dim separatorIndex As Integer = line.IndexOf("="c)
            If (separatorIndex = -1) Then
                name = line
                value = String.Empty
            Else
                name = line.Substring(0, separatorIndex).Trim()
                value = line.Substring(separatorIndex + 1).Trim()
            End If

            If (name.Length = 0) Then
                Throw New IniFormatException($"The key name is empty in ""{line}"".", lineNumber)
            End If

            If section.Keys.Contains(name) Then
                Throw New IniFormatException($"The key ""{name}"" is duplicated in section [{section.Name}].", lineNumber)
            End If

            Try
                Return New IniKey(name, value, comment)

            Catch ex As ArgumentException
                Throw New IniFormatException($"Invalid key name ""{name}"": {ex.Message}", lineNumber, ex)

            End Try

        End Function

#End Region

    End Class

End Namespace

#End Region

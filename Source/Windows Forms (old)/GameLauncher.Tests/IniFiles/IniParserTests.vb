' ***********************************************************************
' Modified : 12-November-2026
' ***********************************************************************

Option Strict On
Option Explicit On
Option Infer Off

#Region " Imports "

Imports GameLauncher.Tests.Infrastructure
Imports IniFiles

#End Region

Namespace IniFilesTests

    ''' <summary>
    ''' Tests for <see cref="IniParser"/>.
    ''' </summary>
    Public NotInheritable Class IniParserTests

#Region " Helpers "

        ''' <summary>
        ''' Joins lines with the specified line break.
        ''' </summary>
        Private Shared Function Lines(lineBreak As String, ParamArray values As String()) As String
            Return String.Join(lineBreak, values)
        End Function

        ''' <summary>
        ''' Gets a key value, asserting that the section and the key exist.
        ''' </summary>
        Private Shared Function ValueOf(sections As IniSectionCollection, sectionName As String, keyName As String) As String

            Dim section As IniSection = sections.Find(sectionName)
            Assert.True(section IsNot Nothing, $"Section [{sectionName}] not found.")

            Dim key As IniKey = section.Keys.Find(keyName)
            Assert.True(key IsNot Nothing, $"Key ""{keyName}"" not found in section [{sectionName}].")

            Return key.Value

        End Function

#End Region

#Region " Regression: Empty Values (NullReferenceException on every build) "

        <Theory>
        <InlineData("Version =")>
        <InlineData("Version=")>
        <InlineData("Version   =   ")>
        <InlineData("   Version =")>
        <InlineData(vbTab & "Version" & vbTab & "=")>
        <InlineData("Version")>
        Public Sub Parse_KeyWithEmptyValue_IsFoundByItsNameWithoutSpaces(line As String)

            ' The original parser required at least one character after "=", so "Version =" fell into
            ' the "no value" branch that only did TrimEnd("="c): the key was stored as "Version " (trailing space),
            ' Keys("Version") returned Nothing and the launcher threw a NullReferenceException for every empty value.
            Dim sections As IniSectionCollection = IniParser.Parse(Lines(vbCrLf, "[GAME]", line, "Other=1"))

            Assert.Equal(String.Empty, ValueOf(sections, "GAME", "Version"))
            Assert.Equal("1", ValueOf(sections, "GAME", "Other"))

        End Sub

        <Fact>
        Public Sub Parse_ShippedTemplateLayout_AllAlignedEmptyKeysAreFound()

            Dim content As String = Lines(vbCrLf,
                "[GAME]",
                "Title   =Title Example",
                "Version =",
                "Notes   =",
                "",
                "[CHEATS]",
                "TrainerExec     =",
                "TrainerExecDelay=")

            Dim sections As IniSectionCollection = IniParser.Parse(content)

            Assert.Equal("Title Example", ValueOf(sections, "GAME", "Title"))
            Assert.Equal(String.Empty, ValueOf(sections, "GAME", "Version"))
            Assert.Equal(String.Empty, ValueOf(sections, "GAME", "Notes"))
            Assert.Equal(String.Empty, ValueOf(sections, "CHEATS", "TrainerExec"))
            Assert.Equal(String.Empty, ValueOf(sections, "CHEATS", "TrainerExecDelay"))

        End Sub

#End Region

#Region " Keys and Values "

        <Theory>
        <InlineData("Name=Value", "Name", "Value")>
        <InlineData("Name = Value", "Name", "Value")>
        <InlineData("  Name  =  Value  ", "Name", "Value")>
        <InlineData("Name=a=b=c", "Name", "a=b=c")>
        <InlineData("Name==", "Name", "=")>
        <InlineData("Name=""Quoted value""", "Name", """Quoted value""")>
        <InlineData("Name=C:\Games\My Game\game.exe", "Name", "C:\Games\My Game\game.exe")>
        <InlineData("Name=value ;not a comment", "Name", "value ;not a comment")>
        <InlineData("Long Key Name=x", "Long Key Name", "x")>
        Public Sub Parse_KeyLine_SplitsNameAndValueAtTheFirstEqualSign(line As String, expectedName As String, expectedValue As String)

            Dim sections As IniSectionCollection = IniParser.Parse("[S]" & vbCrLf & line)

            Dim key As IniKey = Assert.Single(sections("S").Keys)
            Assert.Equal(expectedName, key.Name)
            Assert.Equal(expectedValue, key.Value)

        End Sub

        <Fact>
        Public Sub Parse_KeysAndSections_AreLookedUpCaseInsensitively()

            Dim sections As IniSectionCollection = IniParser.Parse(Lines(vbCrLf, "[Game]", "GameExec=a.exe"))

            Assert.Equal("a.exe", ValueOf(sections, "GAME", "gameexec"))

        End Sub

        <Fact>
        Public Sub Parse_PreservesSectionAndKeyOrder()

            Dim sections As IniSectionCollection = IniParser.Parse(Lines(vbCrLf, "[B]", "z=1", "a=2", "[A]", "m=3"))

            AssertEx.SequenceEqual({"B", "A"}, sections.Select(Function(s As IniSection) s.Name))
            AssertEx.SequenceEqual({"z", "a"}, sections("B").Keys.Select(Function(k As IniKey) k.Name))

        End Sub

        <Fact>
        Public Sub Parse_EmptySection_IsKept()

            Dim sections As IniSectionCollection = IniParser.Parse(Lines(vbCrLf, "[Empty]", "[Full]", "a=1"))

            Assert.Equal(2, sections.Count)
            Assert.Empty(sections("Empty").Keys)

        End Sub

        <Theory>
        <InlineData("")>
        <InlineData("   ")>
        <InlineData(vbCrLf & vbCrLf)>
        <InlineData("; only a comment")>
        Public Sub Parse_NoSections_ReturnsEmptyCollection(content As String)

            Assert.Empty(IniParser.Parse(content))

        End Sub

#End Region

#Region " Line Breaks / Whitespace / BOM "

        <Theory>
        <InlineData(vbCrLf)>
        <InlineData(vbLf)>
        <InlineData(vbCr)>
        Public Sub Parse_AnyLineBreakStyle_IsSupported(lineBreak As String)

            ' Regression: the original parser only split on Environment.NewLine (CRLF), so a file saved with
            ' Unix line breaks was read as a single line.
            Dim sections As IniSectionCollection = IniParser.Parse(Lines(lineBreak, "[GAME]", "Title=T", "GameExec=g.exe", "[URLS]", "SteamUrl=u"))

            Assert.Equal("T", ValueOf(sections, "GAME", "Title"))
            Assert.Equal("g.exe", ValueOf(sections, "GAME", "GameExec"))
            Assert.Equal("u", ValueOf(sections, "URLS", "SteamUrl"))

        End Sub

        <Fact>
        Public Sub Parse_MixedLineBreaks_AreSupported()

            Dim sections As IniSectionCollection = IniParser.Parse("[S]" & vbLf & "a=1" & vbCrLf & "b=2" & vbCr & "c=3")

            Assert.Equal(3, sections("S").Keys.Count)

        End Sub

        <Fact>
        Public Sub Parse_WhitespaceOnlyLines_AreIgnored()

            ' Regression: a line with only spaces/tabs was treated as a key with an empty name (ArgumentNullException).
            Dim sections As IniSectionCollection = IniParser.Parse(Lines(vbCrLf, "[S]", "   ", vbTab, "a=1", "  " & vbTab & "  "))

            Assert.Single(sections("S").Keys)

        End Sub

        <Fact>
        Public Sub Parse_LeadingByteOrderMarkCharacter_IsIgnored()

            Dim sections As IniSectionCollection = IniParser.Parse(ChrW(&HFEFF) & "[GAME]" & vbCrLf & "Title=T")

            Assert.Equal("T", ValueOf(sections, "GAME", "Title"))

        End Sub

#End Region

#Region " Sections "

        <Theory>
        <InlineData("[GAME]")>
        <InlineData("[ GAME ]")>
        <InlineData("  [GAME]  ")>
        <InlineData("[GAME] ; trailing comment")>
        <InlineData("[GAME];comment")>
        Public Sub Parse_SectionHeaderVariants_AreRecognized(header As String)

            Dim sections As IniSectionCollection = IniParser.Parse(header & vbCrLf & "Title=T")

            Assert.Equal("GAME", Assert.Single(sections).Name)
            Assert.Equal("T", ValueOf(sections, "GAME", "Title"))

        End Sub

        <Fact>
        Public Sub Parse_SectionNameWithSpaces_IsKept()

            Dim sections As IniSectionCollection = IniParser.Parse("[My Section]" & vbCrLf & "a=1")

            Assert.Equal("My Section", Assert.Single(sections).Name)

        End Sub

#End Region

#Region " Comments "

        <Fact>
        Public Sub Parse_CommentLines_AreAttachedToTheNextKey()

            Dim sections As IniSectionCollection = IniParser.Parse(Lines(vbCrLf, "[S]", "; first", ";second", "a=1", "b=2"))

            Assert.Equal(" first" & Environment.NewLine & "second", sections("S").Keys("a").CommentLine)
            Assert.Equal(String.Empty, sections("S").Keys("b").CommentLine)

        End Sub

        <Fact>
        Public Sub Parse_CommentLines_AreNotKeys()

            Dim sections As IniSectionCollection = IniParser.Parse(Lines(vbCrLf, "[S]", ";a=1", "   ;b=2", "c=3"))

            Assert.Equal("c", Assert.Single(sections("S").Keys).Name)

        End Sub

#End Region

#Region " Malformed Content "

        <Theory>
        <InlineData("Title=T" & vbCrLf & "[GAME]", 1)>
        <InlineData("[GAME" & vbCrLf & "a=1", 1)>
        <InlineData("[]" & vbCrLf & "a=1", 1)>
        <InlineData("[   ]", 1)>
        <InlineData("[GAME] extra", 1)>
        <InlineData("[A[B]", 1)>
        <InlineData("[S]" & vbCrLf & "=value", 2)>
        <InlineData("[S]" & vbCrLf & "   = value", 2)>
        <InlineData("[S]" & vbCrLf & "a;b=1", 2)>
        <InlineData("[S]" & vbCrLf & "a=1" & vbCrLf & "A=2", 3)>
        <InlineData("[S]" & vbCrLf & "a=1" & vbCrLf & "[s]" & vbCrLf & "b=2", 3)>
        Public Sub Parse_MalformedContent_ThrowsIniFormatExceptionWithTheLineNumber(content As String, expectedLine As Integer)

            ' The original parser either crashed with ArgumentException/ArgumentNullException,
            ' or silently produced wrong keys (e.g. a key named "=value").
            Dim ex As IniFormatException = Assert.Throws(Of IniFormatException)(Function() IniParser.Parse(content))

            Assert.Equal(expectedLine, ex.LineNumber)
            Assert.StartsWith($"Line {expectedLine}: ", ex.Message, StringComparison.Ordinal)

        End Sub

        <Fact>
        Public Sub Parse_Nothing_ThrowsArgumentNullException()

            Assert.Throws(Of ArgumentNullException)(Function() IniParser.Parse(Nothing))

        End Sub

#End Region

#Region " Serialize "

        <Fact>
        Public Sub Serialize_ThenParse_RoundTrips()

            Dim original As IniSectionCollection = IniParser.Parse(Lines(vbCrLf,
                "[GAME]",
                "; The title",
                "Title=My ""Game"" & Co",
                "Version=",
                "Path=C:\a\b=c",
                "[Empty]",
                "[URLS]",
                "SteamUrl=https://store.steampowered.com/app/1/?a=1&b=2"))

            Dim reparsed As IniSectionCollection = IniParser.Parse(IniParser.Serialize(original))

            Assert.Equal(original.Count, reparsed.Count)
            For i As Integer = 0 To original.Count - 1
                Assert.Equal(original(i).Name, reparsed(i).Name)
                Assert.Equal(original(i).Keys.Count, reparsed(i).Keys.Count)
                For j As Integer = 0 To original(i).Keys.Count - 1
                    Assert.Equal(original(i).Keys(j).Name, reparsed(i).Keys(j).Name)
                    Assert.Equal(original(i).Keys(j).Value, reparsed(i).Keys(j).Value)
                    Assert.Equal(original(i).Keys(j).CommentLine, reparsed(i).Keys(j).CommentLine)
                Next j
            Next i

        End Sub

        <Fact>
        Public Sub Serialize_WritesExpectedText()

            Dim sections As New IniSectionCollection()
            sections.Add("A")
            sections("A").Keys.Add("k", "v", "comment")
            sections.Add("B")

            Dim expected As String = Lines(Environment.NewLine, "[A]", ";comment", "k=v", "", "[B]")

            Assert.Equal(expected, IniParser.Serialize(sections))

        End Sub

        <Fact>
        Public Sub Serialize_MultiLineComment_WritesOneCommentLinePerLine()

            Dim sections As New IniSectionCollection()
            sections.Add("A")
            sections("A").Keys.Add("k", "v", "line1" & vbLf & ";line2")

            Dim text As String = IniParser.Serialize(sections)

            Assert.Contains(";line1" & Environment.NewLine & ";line2" & Environment.NewLine & "k=v", text)

        End Sub

        <Fact>
        Public Sub Serialize_Nothing_ThrowsArgumentNullException()

            Assert.Throws(Of ArgumentNullException)(Function() IniParser.Serialize(Nothing))

        End Sub

#End Region

    End Class

End Namespace

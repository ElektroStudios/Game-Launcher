' ***********************************************************************
' Modified : 12-November-2026
' ***********************************************************************

Option Strict On
Option Explicit On
Option Infer Off

#Region " Imports "

Imports IniFiles

#End Region

Namespace IniFilesTests

    ''' <summary>
    ''' Tests for <see cref="IniSectionCollection"/>, <see cref="IniKeyCollection"/>, <see cref="IniSection"/> and <see cref="IniKey"/>.
    ''' </summary>
    Public NotInheritable Class IniCollectionsTests

#Region " IniKeyCollection "

        <Fact>
        Public Sub Keys_Find_IsCaseInsensitive_AndReturnsNothingWhenMissing()

            Dim keys As New IniKeyCollection()
            keys.Add("GameExec", "a.exe")

            Assert.Equal("a.exe", keys.Find("GAMEEXEC").Value)
            Assert.Equal("a.exe", keys("gameexec").Value)
            Assert.Null(keys.Find("Missing"))
            Assert.Null(keys("Missing"))
            Assert.True(keys.Contains("gameEXEC"))
            Assert.Equal(0, keys.IndexOf("GameExec"))
            Assert.Equal(-1, keys.IndexOf("Missing"))

        End Sub

        <Fact>
        Public Sub Keys_Add_Duplicate_ThrowsArgumentException()

            Dim keys As New IniKeyCollection()
            keys.Add("a", "1")

            Assert.Throws(Of ArgumentException)(Sub() keys.Add("A", "2"))

        End Sub

        <Fact>
        Public Sub Keys_Add_Nothing_ThrowsArgumentNullException()

            Dim keys As New IniKeyCollection()

            Assert.Throws(Of ArgumentNullException)(Sub() keys.Add(DirectCast(Nothing, IniKey)))

        End Sub

        <Fact>
        Public Sub Keys_ItemSetter_ExistingName_ReplacesTheKey()

            Dim keys As New IniKeyCollection()
            keys.Add("a", "1")

            keys("A") = New IniKey("a", "2")

            Assert.Equal("2", keys("a").Value)
            Assert.Single(keys)

        End Sub

        <Fact>
        Public Sub Keys_ItemSetter_MissingName_ThrowsArgumentException()

            ' Regression: the setter did Me(Me.IndexOf(keyName)) = value, which is Me(-1) for a missing key
            ' (ArgumentOutOfRangeException with a misleading "index" message).
            Dim keys As New IniKeyCollection()

            Dim ex As ArgumentException = Assert.Throws(Of ArgumentException)(Sub() keys("missing") = New IniKey("missing", "1"))
            Assert.IsNotType(Of ArgumentOutOfRangeException)(ex)

        End Sub

        <Fact>
        Public Sub Keys_Remove_MissingName_ThrowsArgumentException()

            Dim keys As New IniKeyCollection()

            Assert.Throws(Of ArgumentException)(Sub() keys.Remove("missing"))

        End Sub

        <Fact>
        Public Sub Keys_AddRange_AddsAllNamesWithEmptyValues()

            Dim keys As New IniKeyCollection()

            keys.AddRange({"a", "b"})

            Assert.Equal(2, keys.Count)
            Assert.Equal(String.Empty, keys("b").Value)

        End Sub

#End Region

#Region " IniSectionCollection "

        <Fact>
        Public Sub Sections_ItemSetter_MissingName_ThrowsArgumentException()

            Dim sections As New IniSectionCollection()

            Dim ex As ArgumentException = Assert.Throws(Of ArgumentException)(Sub() sections("missing") = New IniSection("missing"))
            Assert.IsNotType(Of ArgumentOutOfRangeException)(ex)

        End Sub

        <Fact>
        Public Sub Sections_AddDuplicateOrNothing_Throws()

            Dim sections As New IniSectionCollection()
            sections.Add("GAME")

            Assert.Throws(Of ArgumentException)(Sub() sections.Add("game"))
            Assert.Throws(Of ArgumentNullException)(Sub() sections.Add(DirectCast(Nothing, IniSection)))

        End Sub

        <Fact>
        Public Sub Sections_RemoveByName_RemovesTheSection()

            Dim sections As New IniSectionCollection()
            sections.Add("A")
            sections.Add("B")

            sections.Remove("a")

            Assert.Equal("B", Assert.Single(sections).Name)

        End Sub

#End Region

#Region " IniKey / IniSection Validation "

        <Theory>
        <InlineData("a;b")>
        <InlineData("a=b")>
        Public Sub IniKey_InvalidName_ThrowsArgumentException(name As String)

            Assert.Throws(Of ArgumentException)(Function() New IniKey(name, "v"))

        End Sub

        <Theory>
        <InlineData(Nothing)>
        <InlineData("")>
        Public Sub IniKey_EmptyName_ThrowsArgumentNullException(name As String)

            Assert.Throws(Of ArgumentNullException)(Function() New IniKey(name, "v"))

        End Sub

        <Theory>
        <InlineData("a[b")>
        <InlineData("a]b")>
        Public Sub IniSection_InvalidName_ThrowsArgumentException(name As String)

            Assert.Throws(Of ArgumentException)(Function() New IniSection(name))

        End Sub

#End Region

    End Class

End Namespace

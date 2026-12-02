' ***********************************************************************
' Modified : 12-November-2026
' ***********************************************************************

Option Strict On
Option Explicit On
Option Infer Off

#Region " Imports "

Imports Launcher

#End Region

Namespace LauncherTests

    ''' <summary>
    ''' Tests for <see cref="LauncherText"/>.
    ''' </summary>
    Public NotInheritable Class LauncherTextTests

#Region " NormalizeValue "

        <Theory>
        <InlineData(Nothing, "")>
        <InlineData("", "")>
        <InlineData("   ", "")>
        <InlineData("abc", "abc")>
        <InlineData("  abc  ", "abc")>
        <InlineData("""abc""", "abc")>
        <InlineData("  ""C:\My Games\x.exe""  ", "C:\My Games\x.exe")>
        <InlineData("""""", "")>
        <InlineData("a""b", "a""b")>
        Public Sub NormalizeValue_ReturnsExpectedValue(value As String, expected As String)

            Assert.Equal(expected, LauncherText.NormalizeValue(value))

        End Sub

#End Region

#Region " EscapeMnemonics "

        <Theory>
        <InlineData("Tom & Jerry", "Tom && Jerry")>
        <InlineData("A&&B", "A&&&&B")>
        <InlineData("No ampersand", "No ampersand")>
        <InlineData("", "")>
        Public Sub EscapeMnemonics_DoublesAmpersands(text As String, expected As String)

            Assert.Equal(expected, LauncherText.EscapeMnemonics(text))

        End Sub

        <Fact>
        Public Sub EscapeMnemonics_Nothing_ThrowsArgumentNullException()

            Assert.Throws(Of ArgumentNullException)(Function() LauncherText.EscapeMnemonics(Nothing))

        End Sub

#End Region

#Region " GetMutexName "

        <Fact>
        Public Sub GetMutexName_HasPrefixAndNoBackslashes()

            Dim name As String = LauncherText.GetMutexName("AC\DC: The Game")

            Assert.StartsWith(LauncherText.MutexNamePrefix, name, StringComparison.Ordinal)
            Assert.DoesNotContain("\", name)
            Assert.Contains("The Game", name)

        End Sub

        <Fact>
        Public Sub GetMutexName_SameTitle_SameName_DifferentTitles_DifferentNames()

            Assert.Equal(LauncherText.GetMutexName("Doom"), LauncherText.GetMutexName("Doom"))
            Assert.NotEqual(LauncherText.GetMutexName("Doom"), LauncherText.GetMutexName("Doom II"))

        End Sub

        <Fact>
        Public Sub GetMutexName_AmpersandInTitle_IsNotEscaped()

            ' The mutex name has nothing to do with mnemonics: "A & B" and "A && B" are different games.
            Assert.NotEqual(LauncherText.GetMutexName("A & B"), LauncherText.GetMutexName("A && B"))

        End Sub

        <Fact>
        Public Sub GetMutexName_VeryLongTitle_IsHashedToAValidLength()

            Dim longTitle As String = New String("x"c, 1000)

            Dim name As String = LauncherText.GetMutexName(longTitle)

            Assert.InRange(name.Length, 1, LauncherText.MaxMutexNameLength)
            Assert.StartsWith(LauncherText.MutexNamePrefix, name, StringComparison.Ordinal)
            Assert.Equal(name, LauncherText.GetMutexName(longTitle))
            Assert.NotEqual(name, LauncherText.GetMutexName(longTitle & "y"))

        End Sub

        <Theory>
        <InlineData(Nothing)>
        <InlineData("")>
        <InlineData("   ")>
        Public Sub GetMutexName_EmptyTitle_ThrowsArgumentException(title As String)

            Assert.Throws(Of ArgumentException)(Function() LauncherText.GetMutexName(title))

        End Sub

        <Fact>
        Public Sub GetMutexName_CanCreateARealMutex()

            Dim name As String = LauncherText.GetMutexName("AC\DC & Friends " & Guid.NewGuid().ToString("N"))
            Dim createdNew As Boolean

            Using m As New Threading.Mutex(initiallyOwned:=False, name:=name, createdNew:=createdNew)
                Assert.True(createdNew)
            End Using

        End Sub

#End Region

#Region " FormatNotes "

        <Theory>
        <InlineData("a\nb", "a{0}b")>
        <InlineData("avbNewLineb", "a{0}b")>
        <InlineData("avbnewlineb", "a{0}b")>
        <InlineData("aVBNEWLINEb", "a{0}b")>
        <InlineData("a\n\nb", "a{0}{0}b")>
        <InlineData("plain", "plain")>
        <InlineData("", "")>
        Public Sub FormatNotes_ConvertsLineBreakPlaceholders(notes As String, expectedFormat As String)

            Assert.Equal(String.Format(expectedFormat, Environment.NewLine), LauncherText.FormatNotes(notes))

        End Sub

        <Fact>
        Public Sub FormatNotes_Nothing_ThrowsArgumentNullException()

            Assert.Throws(Of ArgumentNullException)(Function() LauncherText.FormatNotes(Nothing))

        End Sub

#End Region

    End Class

End Namespace

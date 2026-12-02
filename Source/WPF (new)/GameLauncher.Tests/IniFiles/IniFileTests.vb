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
    ''' Tests for <see cref="IniFile"/> (file access, encodings and saving).
    ''' </summary>
    Public NotInheritable Class IniFileTests

#Region " Encodings "

        <Fact>
        Public Sub New_Utf8FileWithBom_ReadsTheFirstSection()

            ' Regression: the file was decoded with Encoding.Default (ANSI) without BOM detection, so the BOM bytes
            ' became "ï»¿" in front of the first "[GAME]" header, the header was not recognized and the whole
            ' [GAME] section (Title, GameExec...) was lost.
            Using temp As New TempDirectory()
                Dim iniPath As String = temp.WriteFile("a.ini", "[GAME]" & vbCrLf & "Title=Pokémon" & vbCrLf, New UTF8Encoding(encoderShouldEmitUTF8Identifier:=True))

                Using ini As New IniFile(iniPath, Encoding.Default, FileAccess.Read)
                    Assert.Equal("Pokémon", ini.Sections("GAME").Keys("Title").Value)
                    Assert.Equal(Encoding.UTF8.WebName, ini.Encoding.WebName)
                End Using
            End Using

        End Sub

        <Fact>
        Public Sub New_Utf16FileWithBom_IsDecodedCorrectly()

            Using temp As New TempDirectory()
                Dim iniPath As String = temp.WriteFile("a.ini", "[GAME]" & vbCrLf & "Title=日本語" & vbCrLf, Encoding.Unicode)

                Using ini As New IniFile(iniPath, Encoding.Default, FileAccess.Read)
                    Assert.Equal("日本語", ini.Sections("GAME").Keys("Title").Value)
                End Using
            End Using

        End Sub

        <Fact>
        Public Sub New_FileWithoutBom_UsesTheSpecifiedEncoding()

            Dim latin1 As Encoding = Encoding.GetEncoding("iso-8859-1")

            Using temp As New TempDirectory()
                Dim iniPath As String = temp.WriteFile("a.ini", "[GAME]" & vbCrLf & "Title=Señor" & vbCrLf, latin1)

                Using ini As New IniFile(iniPath, latin1, FileAccess.Read)
                    Assert.Equal("Señor", ini.Sections("GAME").Keys("Title").Value)
                End Using
            End Using

        End Sub

#End Region

#Region " Read-only Access "

        <Fact>
        Public Sub New_ReadOnlyAccess_DoesNotLockTheFile()

            Using temp As New TempDirectory()
                Dim iniPath As String = temp.WriteFile("a.ini", "[S]" & vbCrLf & "a=1")

                Using ini As New IniFile(iniPath, Encoding.UTF8, FileAccess.Read)
                    Assert.True(ini.IsReadOnly)

                    ' Another program (e.g. a text editor) can still save the file while the launcher is open.
                    File.WriteAllText(iniPath, "[S]" & vbCrLf & "a=2")
                End Using

                Assert.Equal("[S]" & vbCrLf & "a=2", File.ReadAllText(iniPath))
            End Using

        End Sub

        <Fact>
        Public Sub New_ReadOnlyAccess_WorksWithReadOnlyFiles()

            ' Regression: the file was always opened with FileAccess.ReadWrite, so a read-only INI
            ' (e.g. on a DVD, or with the read-only attribute) could not be loaded at all.
            Using temp As New TempDirectory()
                Dim iniPath As String = temp.WriteFile("a.ini", "[S]" & vbCrLf & "a=1")
                File.SetAttributes(iniPath, FileAttributes.ReadOnly)

                Using ini As New IniFile(iniPath, Encoding.UTF8, FileAccess.Read)
                    Assert.Equal("1", ini.Sections("S").Keys("a").Value)
                End Using
            End Using

        End Sub

        <Fact>
        Public Sub New_ReadOnlyAccess_MissingFile_ThrowsFileNotFoundException_AndDoesNotCreateIt()

            Using temp As New TempDirectory()
                Dim iniPath As String = temp.Combine("missing.ini")

                Assert.Throws(Of FileNotFoundException)(Function() New IniFile(iniPath, Encoding.UTF8, FileAccess.Read))
                Assert.False(File.Exists(iniPath))
            End Using

        End Sub

        <Fact>
        Public Sub SaveAndClear_ReadOnlyAccess_ThrowInvalidOperationException_AndDoNotModifyTheFile()

            Using temp As New TempDirectory()
                Dim iniPath As String = temp.WriteFile("a.ini", "[S]" & vbCrLf & "a=1")

                Using ini As New IniFile(iniPath, Encoding.UTF8, FileAccess.Read)
                    Assert.Throws(Of InvalidOperationException)(Sub() ini.Save())
                    Assert.Throws(Of InvalidOperationException)(Sub() ini.Clear())
                End Using

                Assert.Equal("[S]" & vbCrLf & "a=1", File.ReadAllText(iniPath))
            End Using

        End Sub

        <Fact>
        Public Sub New_WriteOnlyAccess_ThrowsArgumentException()

            Using temp As New TempDirectory()
                Dim iniPath As String = temp.WriteFile("a.ini", "[S]")

                Assert.Throws(Of ArgumentException)(Function() New IniFile(iniPath, Encoding.UTF8, FileAccess.Write))
            End Using

        End Sub

#End Region

#Region " Read/Write Access "

        <Fact>
        Public Sub New_ReadWriteAccess_MissingFile_IsCreatedEmpty()

            Using temp As New TempDirectory()
                Dim iniPath As String = temp.Combine("new.ini")

                Using ini As New IniFile(iniPath, Encoding.UTF8)
                    Assert.False(ini.IsReadOnly)
                    Assert.Empty(ini.Sections)
                End Using

                Assert.True(File.Exists(iniPath))
            End Using

        End Sub

        <Fact>
        Public Sub Save_WritesTheChanges_AndTheFileCanBeReadBack()

            Using temp As New TempDirectory()
                Dim iniPath As String = temp.WriteFile("a.ini", "[S]" & vbCrLf & "a=1" & vbCrLf & "b=2")

                Using ini As New IniFile(iniPath, Encoding.UTF8)
                    ini.Sections("S").Keys("a").Value = "changed"
                    ini.Sections.Add("New")
                    ini.Sections("New").Keys.Add("k", "v")
                    ini.Save()
                End Using

                Using ini As New IniFile(iniPath, Encoding.UTF8, FileAccess.Read)
                    Assert.Equal("changed", ini.Sections("S").Keys("a").Value)
                    Assert.Equal("2", ini.Sections("S").Keys("b").Value)
                    Assert.Equal("v", ini.Sections("New").Keys("k").Value)
                End Using
            End Using

        End Sub

        <Fact>
        Public Sub Save_ShorterContent_TruncatesTheOldContent()

            Using temp As New TempDirectory()
                Dim iniPath As String = temp.WriteFile("a.ini", "[S]" & vbCrLf & "a=" & New String("x"c, 500))

                Using ini As New IniFile(iniPath, Encoding.UTF8)
                    ini.Sections("S").Keys("a").Value = "short"
                    ini.Save()
                End Using

                Dim text As String = File.ReadAllText(iniPath)
                Assert.DoesNotContain("x", text)
                Assert.EndsWith("a=short", text, StringComparison.Ordinal)
            End Using

        End Sub

        <Fact>
        Public Sub Save_CalledTwice_DoesNotDuplicateTheContent()

            Using temp As New TempDirectory()
                Dim iniPath As String = temp.WriteFile("a.ini", "[S]" & vbCrLf & "a=1")

                Using ini As New IniFile(iniPath, Encoding.UTF8)
                    ini.Save()
                    ini.Save()
                End Using

                Using ini As New IniFile(iniPath, Encoding.UTF8, FileAccess.Read)
                    Assert.Single(ini.Sections)
                End Using
            End Using

        End Sub

        <Fact>
        Public Sub Save_AfterDispose_ThrowsObjectDisposedException()

            Using temp As New TempDirectory()
                Dim iniPath As String = temp.WriteFile("a.ini", "[S]" & vbCrLf & "a=1")

                Dim ini As New IniFile(iniPath, Encoding.UTF8)
                ini.Dispose()

                Assert.Throws(Of ObjectDisposedException)(Sub() ini.Save())
                Assert.Throws(Of ObjectDisposedException)(Sub() ini.Clear())
                ini.Dispose() ' A second Dispose must not throw.
            End Using

        End Sub

        <Fact>
        Public Sub ToString_ReturnsTheSerializedContent()

            Using temp As New TempDirectory()
                Dim iniPath As String = temp.WriteFile("a.ini", "[S]" & vbCrLf & "a = 1")

                Using ini As New IniFile(iniPath, Encoding.UTF8, FileAccess.Read)
                    Assert.Equal("[S]" & Environment.NewLine & "a=1", ini.ToString())
                    AssertEx.SequenceEqual({"S"}, ini.SectionNames)
                End Using
            End Using

        End Sub

#End Region

#Region " Malformed Files "

        <Fact>
        Public Sub New_MalformedFile_ThrowsIniFormatException_AndReleasesTheFile()

            Using temp As New TempDirectory()
                Dim iniPath As String = temp.WriteFile("a.ini", "[S]" & vbCrLf & "=oops")

                Assert.Throws(Of IniFormatException)(Function() New IniFile(iniPath, Encoding.UTF8))

                ' The FileStream opened by the constructor must have been closed.
                File.Delete(iniPath)
                Assert.False(File.Exists(iniPath))
            End Using

        End Sub

        <Fact>
        Public Sub New_NothingFileInfo_ThrowsArgumentNullException()

            Assert.Throws(Of ArgumentNullException)(Function() New IniFile(DirectCast(Nothing, FileInfo)))

        End Sub

#End Region

    End Class

End Namespace

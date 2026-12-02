' ***********************************************************************
' Modified : 12-November-2026
' ***********************************************************************

Option Strict On
Option Explicit On
Option Infer Off

#Region " Imports "

Imports GameLauncher.Tests.Infrastructure

Imports Launcher

#End Region

Namespace LauncherTests

    ''' <summary>
    ''' Tests for <see cref="DirectoryMirror"/> (config/savegame backup restoration).
    ''' </summary>
    Public NotInheritable Class DirectoryMirrorTests

        <Fact>
        Public Sub CopyMissingFiles_EmptyTarget_CopiesEverythingRecursively()

            Using temp As New TempDirectory()
                temp.WriteFile("backup/a.cfg", "A")
                temp.WriteFile("backup/sub/b.sav", "B")
                temp.WriteFile("backup/sub/deep/c.sav", "C")
                Directory.CreateDirectory(temp.Combine("backup/emptydir"))

                Dim copied As Integer = DirectoryMirror.CopyMissingFiles(temp.Combine("backup"), temp.Combine("target"))

                Assert.Equal(3, copied)
                Assert.Equal("A", File.ReadAllText(temp.Combine("target/a.cfg")))
                Assert.Equal("B", File.ReadAllText(temp.Combine("target/sub/b.sav")))
                Assert.Equal("C", File.ReadAllText(temp.Combine("target/sub/deep/c.sav")))
                Assert.True(Directory.Exists(temp.Combine("target/emptydir")))
            End Using

        End Sub

        <Fact>
        Public Sub CopyMissingFiles_ExistingTargetFiles_AreNeverOverwritten()

            ' The current savegame must never be replaced by the (older) backup.
            Using temp As New TempDirectory()
                temp.WriteFile("backup/slot1.sav", "OLD")
                temp.WriteFile("backup/slot2.sav", "OLD")
                temp.WriteFile("target/slot1.sav", "CURRENT")

                Dim copied As Integer = DirectoryMirror.CopyMissingFiles(temp.Combine("backup"), temp.Combine("target"))

                Assert.Equal(1, copied)
                Assert.Equal("CURRENT", File.ReadAllText(temp.Combine("target/slot1.sav")))
                Assert.Equal("OLD", File.ReadAllText(temp.Combine("target/slot2.sav")))
            End Using

        End Sub

        <Fact>
        Public Sub CopyMissingFiles_SecondRun_CopiesNothing()

            Using temp As New TempDirectory()
                temp.WriteFile("backup/a.cfg", "A")
                temp.WriteFile("backup/sub/b.cfg", "B")

                DirectoryMirror.CopyMissingFiles(temp.Combine("backup"), temp.Combine("target"))
                Dim copied As Integer = DirectoryMirror.CopyMissingFiles(temp.Combine("backup"), temp.Combine("target"))

                Assert.Equal(0, copied)
            End Using

        End Sub

        <Fact>
        Public Sub CopyMissingFiles_DoesNotModifyTheSource()

            Using temp As New TempDirectory()
                temp.WriteFile("backup/a.cfg", "A")
                temp.WriteFile("target/extra.cfg", "X")

                DirectoryMirror.CopyMissingFiles(temp.Combine("backup"), temp.Combine("target"))

                Assert.Single(Directory.GetFiles(temp.Combine("backup"), "*", SearchOption.AllDirectories))
            End Using

        End Sub

        <Fact>
        Public Sub CopyMissingFiles_MissingSource_ThrowsDirectoryNotFoundException()

            Using temp As New TempDirectory()
                Assert.Throws(Of DirectoryNotFoundException)(Function() DirectoryMirror.CopyMissingFiles(temp.Combine("missing"), temp.Combine("target")))
                Assert.False(Directory.Exists(temp.Combine("target")))
            End Using

        End Sub

        <Fact>
        Public Sub CopyMissingFiles_TargetInsideSource_ThrowsArgumentException()

            ' Copying a directory into one of its own subdirectories would recurse forever.
            Using temp As New TempDirectory()
                temp.WriteFile("backup/a.cfg", "A")

                Assert.Throws(Of ArgumentException)(Function() DirectoryMirror.CopyMissingFiles(temp.Combine("backup"), temp.Combine("backup/inner")))
                Assert.Throws(Of ArgumentException)(Function() DirectoryMirror.CopyMissingFiles(temp.Combine("backup"), temp.Combine("backup")))
            End Using

        End Sub

        <Fact>
        Public Sub CopyMissingFiles_TargetWithSourceNamePrefix_IsAllowed()

            ' "backup2" is not inside "backup", even if its path starts with the same text.
            Using temp As New TempDirectory()
                temp.WriteFile("backup/a.cfg", "A")

                Assert.Equal(1, DirectoryMirror.CopyMissingFiles(temp.Combine("backup"), temp.Combine("backup2")))
            End Using

        End Sub

        <Theory>
        <InlineData(Nothing, "x")>
        <InlineData("", "x")>
        <InlineData("x", Nothing)>
        <InlineData("x", " ")>
        Public Sub CopyMissingFiles_EmptyPaths_ThrowArgumentException(source As String, target As String)

            Assert.Throws(Of ArgumentException)(Function() DirectoryMirror.CopyMissingFiles(source, target))

        End Sub

    End Class

End Namespace

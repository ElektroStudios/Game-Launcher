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
    ''' Tests for <see cref="LauncherPaths"/>.
    ''' </summary>
    Public NotInheritable Class LauncherPathsTests

#Region " Windows Path Semantics "

        ''' <summary>
        ''' The base directory used by the Windows tests.
        ''' </summary>
        Private Const WindowsBase As String = "C:\Games\My Game"

        <Theory>
        <InlineData(".\Game\game.exe", "C:\Games\My Game\Game\game.exe")>
        <InlineData("Game\game.exe", "C:\Games\My Game\Game\game.exe")>
        <InlineData("game.exe", "C:\Games\My Game\game.exe")>
        <InlineData(".\game.exe", "C:\Games\My Game\game.exe")>
        <InlineData("\Game\game.exe", "C:\Games\My Game\Game\game.exe")>
        <InlineData("D:\Other\game.exe", "D:\Other\game.exe")>
        <InlineData("D:\Other\..\game.exe", "D:\game.exe")>
        <InlineData("\\server\share\game.exe", "\\server\share\game.exe")>
        <InlineData("  .\Game\game.exe  ", "C:\Games\My Game\Game\game.exe")>
        Public Sub Resolve_WindowsPaths_ReturnsExpectedFullPath(value As String, expected As String)

            AssertEx.SkipUnlessWindows()

            Assert.Equal(expected, LauncherPaths.Resolve(value, WindowsBase, "Key"))

        End Sub

        <Theory>
        <InlineData("..\Shared\xpadder.exe", "C:\Games\Shared\xpadder.exe")>
        <InlineData("..\..\Tools\trainer.exe", "C:\Tools\trainer.exe")>
        <InlineData(".\..\Shared\xpadder.exe", "C:\Games\Shared\xpadder.exe")>
        Public Sub Resolve_ParentDirectoryPaths_AreResolvedCorrectly(value As String, expected As String)

            ' Regression: the original code did TrimStart({"."c, "\"c}), which turned "..\Shared\xpadder.exe"
            ' into "Shared\xpadder.exe" (the parent directory was silently ignored).
            AssertEx.SkipUnlessWindows()

            Assert.Equal(expected, LauncherPaths.Resolve(value, WindowsBase, "Key"))

        End Sub

        <Fact>
        Public Sub Resolve_RelativeNameStartingWithDot_KeepsTheDot()

            ' Regression: TrimStart({"."c, "\"c}) also removed the dot of names like ".hidden\game.exe".
            AssertEx.SkipUnlessWindows()

            Assert.Equal("C:\Games\My Game\.hidden\game.exe", LauncherPaths.Resolve(".hidden\game.exe", WindowsBase, "Key"))

        End Sub

        <Theory>
        <InlineData("C:\a|b\game.exe")>
        <InlineData("C:\a<b>\game.exe")>
        <InlineData("C:\a\b:c\game.exe")>
        Public Sub Resolve_InvalidPath_ThrowsLauncherSettingsExceptionWithTheKeyName(value As String)

            AssertEx.SkipUnlessWindows()

            Dim ex As LauncherSettingsException = Assert.Throws(Of LauncherSettingsException)(Function() LauncherPaths.Resolve(value, WindowsBase, "GameExec"))

            Assert.StartsWith("'GameExec' value is not a valid path", ex.Message, StringComparison.Ordinal)

        End Sub

#End Region

#Region " Platform-Independent "

        <Theory>
        <InlineData(Nothing)>
        <InlineData("")>
        <InlineData("   ")>
        Public Sub Resolve_EmptyValue_ReturnsEmpty(value As String)

            Assert.Equal(String.Empty, LauncherPaths.Resolve(value, Path.GetTempPath(), "Key"))

        End Sub

        <Fact>
        Public Sub Resolve_RelativePath_IsCombinedWithTheBaseDirectory()

            Dim baseDirectory As String = Path.Combine(Path.GetTempPath(), "base")

            Assert.Equal(Path.Combine(baseDirectory, "sub", "file.txt"),
                         LauncherPaths.Resolve(Path.Combine("sub", "file.txt"), baseDirectory, "Key"))

        End Sub

        <Fact>
        Public Sub Resolve_AbsolutePath_IsKept()

            ' On Unix, absolute paths start with "/", which the launcher treats like "\" (relative to the game folder).
            AssertEx.SkipUnlessWindows()

            Dim absolute As String = Path.Combine(Path.GetTempPath(), "abs", "file.txt")

            Assert.Equal(absolute, LauncherPaths.Resolve(absolute, Path.Combine(Path.GetTempPath(), "base"), "Key"))

        End Sub

        <Fact>
        Public Sub Resolve_EnvironmentVariables_AreExpanded()

            ' On Unix, absolute paths start with "/", which the launcher treats like "\" (relative to the game folder).
            AssertEx.SkipUnlessWindows()

            Dim variableName As String = $"GAMELAUNCHER_TEST_{Guid.NewGuid():N}"
            Dim target As String = Path.Combine(Path.GetTempPath(), "env")
            Environment.SetEnvironmentVariable(variableName, target)
            Try
                Assert.Equal(Path.Combine(target, "file.txt"),
                             LauncherPaths.Resolve($"%{variableName}%{Path.DirectorySeparatorChar}file.txt", Path.GetTempPath(), "Key"))
            Finally
                Environment.SetEnvironmentVariable(variableName, Nothing)
            End Try

        End Sub

        <Theory>
        <InlineData(Nothing)>
        <InlineData("")>
        <InlineData("relative\base")>
        Public Sub Resolve_NonAbsoluteBaseDirectory_ThrowsArgumentException(baseDirectory As String)

            Assert.Throws(Of ArgumentException)(Function() LauncherPaths.Resolve("game.exe", baseDirectory, "Key"))

        End Sub

#End Region

    End Class

End Namespace

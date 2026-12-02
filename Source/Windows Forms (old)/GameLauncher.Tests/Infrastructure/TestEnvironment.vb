' ***********************************************************************
' Modified : 12-November-2026
' ***********************************************************************

Option Strict On
Option Explicit On
Option Infer Off

#Region " Imports "

Imports System.Collections.Generic
Imports System.Runtime.InteropServices

#End Region

Namespace Infrastructure

    ''' <summary>
    ''' Locates the source files of the solution, so tests can verify the project files.
    ''' </summary>
    Friend NotInheritable Class SolutionFiles

        ''' <summary>
        ''' The solution file name used as the root marker.
        ''' </summary>
        Private Const SolutionFileName As String = "GameLauncher.sln"

        ''' <summary>
        ''' Prevents a default instance of the <see cref="SolutionFiles"/> class from being created.
        ''' </summary>
        Private Sub New()
        End Sub

        ''' <summary>
        ''' Gets the solution root directory, searching upwards from the test assembly directory.
        ''' </summary>
        ''' <returns>The solution root directory.</returns>
        ''' <exception cref="DirectoryNotFoundException">Thrown when the solution root cannot be found.</exception>
        Friend Shared Function GetSolutionDirectory() As DirectoryInfo

            Dim dir As DirectoryInfo = New DirectoryInfo(AppContext.BaseDirectory)
            Do While dir IsNot Nothing
                If File.Exists(Path.Combine(dir.FullName, SolutionFileName)) Then
                    Return dir
                End If
                dir = dir.Parent
            Loop

            Throw New DirectoryNotFoundException($"Cannot find ""{SolutionFileName}"" in any parent directory of ""{AppContext.BaseDirectory}"".")

        End Function

        ''' <summary>
        ''' Gets the main project ("GameLauncher") directory.
        ''' </summary>
        ''' <returns>The main project directory.</returns>
        Friend Shared Function GetProjectDirectory() As DirectoryInfo

            Return New DirectoryInfo(Path.Combine(GetSolutionDirectory().FullName, "GameLauncher"))

        End Function

        ''' <summary>
        ''' Gets the full path of a file inside the main project directory, and verifies that it exists.
        ''' </summary>
        ''' <param name="relativePath">The path relative to the project directory, using "/" as separator.</param>
        ''' <returns>The full file path.</returns>
        ''' <exception cref="FileNotFoundException">Thrown when the file does not exist.</exception>
        Friend Shared Function GetProjectFile(relativePath As String) As String

            Dim fullPath As String = Path.Combine(GetProjectDirectory().FullName, relativePath.Replace("/"c, Path.DirectorySeparatorChar))
            If Not File.Exists(fullPath) Then
                Throw New FileNotFoundException($"Project file not found: ""{fullPath}"".", fullPath)
            End If
            Return fullPath

        End Function

    End Class

    ''' <summary>
    ''' A uniquely named temporary directory that is deleted (recursively) when disposed.
    ''' </summary>
    Friend NotInheritable Class TempDirectory : Implements IDisposable

        ''' <summary>
        ''' Gets the full path of the temporary directory.
        ''' </summary>
        Friend ReadOnly Property FullPath As String

        ''' <summary>
        ''' Initializes a new instance of the <see cref="TempDirectory"/> class, creating the directory.
        ''' </summary>
        Friend Sub New()

            Me.FullPath = Path.Combine(Path.GetTempPath(), $"GameLauncher.Tests_{Guid.NewGuid():N}")
            Directory.CreateDirectory(Me.FullPath)

        End Sub

        ''' <summary>
        ''' Gets the full path of an item inside the temporary directory.
        ''' </summary>
        ''' <param name="relativePath">The relative path, using "/" as separator.</param>
        ''' <returns>The full path.</returns>
        Friend Function Combine(relativePath As String) As String

            Return Path.Combine(Me.FullPath, relativePath.Replace("/"c, Path.DirectorySeparatorChar))

        End Function

        ''' <summary>
        ''' Writes a text file inside the temporary directory, creating the parent directories.
        ''' </summary>
        ''' <param name="relativePath">The relative path, using "/" as separator.</param>
        ''' <param name="content">The file content.</param>
        ''' <param name="encoding">The encoding. Default: UTF-8 without BOM.</param>
        ''' <returns>The full file path.</returns>
        Friend Function WriteFile(relativePath As String, content As String, Optional encoding As Encoding = Nothing) As String

            Dim fullPath As String = Me.Combine(relativePath)
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath))
            File.WriteAllText(fullPath, content, If(encoding, New UTF8Encoding(encoderShouldEmitUTF8Identifier:=False)))
            Return fullPath

        End Function

        ''' <summary>
        ''' Deletes the temporary directory.
        ''' </summary>
        Public Sub Dispose() Implements IDisposable.Dispose

            Try
                If Directory.Exists(Me.FullPath) Then
                    For Each filePath As String In Directory.GetFiles(Me.FullPath, "*", SearchOption.AllDirectories)
                        File.SetAttributes(filePath, FileAttributes.Normal)
                    Next filePath
                    Directory.Delete(Me.FullPath, recursive:=True)
                End If
            Catch ex As IOException
                ' Best effort: a leftover temp directory must not fail the test.
            Catch ex As UnauthorizedAccessException
                ' Best effort.
            End Try

        End Sub

    End Class

    ''' <summary>
    ''' Assertion and environment helpers for Visual Basic.
    ''' </summary>
    ''' <remarks>
    ''' The xUnit v3 <c>Assert.Equal</c> overload set includes <c>Span</c>/<c>Memory</c> overloads that Visual Basic
    ''' cannot consume (error BC30649 when passing arrays), so sequences are compared through this helper.
    ''' </remarks>
    Friend NotInheritable Class AssertEx

        ''' <summary>
        ''' Prevents a default instance of the <see cref="AssertEx"/> class from being created.
        ''' </summary>
        Private Sub New()
        End Sub

        ''' <summary>
        ''' Gets a value indicating whether the tests run on Windows (Windows path semantics).
        ''' </summary>
        Friend Shared ReadOnly Property IsWindows As Boolean
            Get
                Return RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            End Get
        End Property

        ''' <summary>
        ''' Skips the current test when not running on Windows.
        ''' </summary>
        Friend Shared Sub SkipUnlessWindows()

            Assert.SkipUnless(IsWindows, "This test uses Windows path semantics (drive letters and backslashes).")

        End Sub

        ''' <summary>
        ''' Verifies that two sequences are equal, element by element and in the same order.
        ''' </summary>
        ''' <typeparam name="T">The element type.</typeparam>
        ''' <param name="expected">The expected sequence.</param>
        ''' <param name="actual">The actual sequence.</param>
        Friend Shared Sub SequenceEqual(Of T)(expected As IEnumerable(Of T), actual As IEnumerable(Of T))

            Dim expectedList As New List(Of T)(expected)
            Dim actualList As New List(Of T)(actual)

            Assert.True(expectedList.Count = actualList.Count,
                        $"Sequence length mismatch. Expected: {expectedList.Count} [{String.Join(", ", expectedList)}]; Actual: {actualList.Count} [{String.Join(", ", actualList)}].")

            For i As Integer = 0 To expectedList.Count - 1
                Assert.True(EqualityComparer(Of T).Default.Equals(expectedList(i), actualList(i)),
                            $"Sequences differ at index {i}. Expected: [{String.Join(", ", expectedList)}]; Actual: [{String.Join(", ", actualList)}].")
            Next i

        End Sub

    End Class

End Namespace

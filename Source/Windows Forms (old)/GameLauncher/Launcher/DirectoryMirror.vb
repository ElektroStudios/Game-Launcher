' ***********************************************************************
' Modified : 12-November-2026
' ***********************************************************************

#Region " Option Statements "

Option Strict On
Option Explicit On
Option Infer Off

#End Region

#Region " DirectoryMirror "

Namespace Launcher

    ''' <summary>
    ''' Restores config/savegame backups by copying the files that are missing in the target directory.
    ''' </summary>
    Friend NotInheritable Class DirectoryMirror

#Region " Constructors "

        ''' <summary>
        ''' Prevents a default instance of the <see cref="DirectoryMirror"/> class from being created.
        ''' </summary>
        Private Sub New()
        End Sub

#End Region

#Region " Public Methods "

        ''' <summary>
        ''' Copies every file (recursively) from <paramref name="sourceDirectory"/> to <paramref name="targetDirectory"/>
        ''' that does not exist yet in the target. Existing target files are never overwritten.
        ''' Missing target directories are created.
        ''' </summary>
        ''' <param name="sourceDirectory">The source (backup) directory. It must exist.</param>
        ''' <param name="targetDirectory">The target directory.</param>
        ''' <returns>The number of copied files.</returns>
        ''' <exception cref="ArgumentException">Thrown when a path is empty, or when the target is inside the source.</exception>
        ''' <exception cref="DirectoryNotFoundException">Thrown when <paramref name="sourceDirectory"/> does not exist.</exception>
        Friend Shared Function CopyMissingFiles(ByVal sourceDirectory As String, ByVal targetDirectory As String) As Integer

            If String.IsNullOrWhiteSpace(sourceDirectory) Then
                Throw New ArgumentException("The source directory cannot be empty.", NameOf(sourceDirectory))
            End If

            If String.IsNullOrWhiteSpace(targetDirectory) Then
                Throw New ArgumentException("The target directory cannot be empty.", NameOf(targetDirectory))
            End If

            If Not Directory.Exists(sourceDirectory) Then
                Throw New DirectoryNotFoundException($"The source directory does not exist: {sourceDirectory}")
            End If

            Dim fullSource As String = Path.GetFullPath(sourceDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            Dim fullTarget As String = Path.GetFullPath(targetDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)

            If String.Equals(fullSource, fullTarget, StringComparison.OrdinalIgnoreCase) OrElse
               fullTarget.StartsWith(fullSource & Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) Then
                ' Copying a directory into itself would never end (the copied folders are copied again).
                Throw New ArgumentException($"The target directory cannot be the source directory or be inside it: {targetDirectory}", NameOf(targetDirectory))
            End If

            Dim copiedCount As Integer = 0
            Dim pending As New Stack(Of KeyValuePair(Of String, String))
            pending.Push(New KeyValuePair(Of String, String)(fullSource, fullTarget))

            Do While (pending.Count <> 0)

                Dim current As KeyValuePair(Of String, String) = pending.Pop()
                Directory.CreateDirectory(current.Value)

                For Each sourceFile As String In Directory.EnumerateFiles(current.Key)
                    Thread.CurrentThread.Join(0)

                    Dim targetFile As String = Path.Combine(current.Value, Path.GetFileName(sourceFile))
                    If Not File.Exists(targetFile) Then
                        File.Copy(sourceFile, targetFile, overwrite:=False)
                        copiedCount += 1
                    End If
                Next sourceFile

                For Each sourceSubDirectory As String In Directory.EnumerateDirectories(current.Key)
                    Thread.CurrentThread.Join(0)

                    Dim targetSubDirectory As String = Path.Combine(current.Value, Path.GetFileName(sourceSubDirectory))
                    pending.Push(New KeyValuePair(Of String, String)(sourceSubDirectory, targetSubDirectory))
                Next sourceSubDirectory

            Loop

            Return copiedCount

        End Function

#End Region

    End Class

End Namespace

#End Region

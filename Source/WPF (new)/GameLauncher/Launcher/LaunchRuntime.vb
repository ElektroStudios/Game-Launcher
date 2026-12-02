Option Strict On
Option Explicit On
Option Infer Off

Namespace Launcher
    ''' <summary>Represents a process owned by the launcher.</summary>
    Friend Interface ILaunchProcess
        Inherits IDisposable
        ''' <summary>Gets whether the process has exited.</summary>
        ReadOnly Property HasExited As Boolean
        ''' <summary>Waits for the process to exit.</summary>
        Sub WaitForExit()
        ''' <summary>Stops this specific process.</summary>
        Sub Kill()
    End Interface

    ''' <summary>Provides operating-system operations used by a launch session.</summary>
    Friend Interface ILaunchRuntime
        ''' <summary>Tests whether a file exists.</summary>
        ''' <param name="path">The file path.</param>
        Function FileExists(path As String) As Boolean
        ''' <summary>Tests whether a directory exists.</summary>
        ''' <param name="path">The directory path.</param>
        Function DirectoryExists(path As String) As Boolean
        ''' <summary>Copies missing files without overwriting existing files.</summary>
        ''' <param name="source">The backup directory.</param>
        ''' <param name="target">The live data directory.</param>
        Sub CopyMissingFiles(source As String, target As String)
        ''' <summary>Starts an executable in its own directory.</summary>
        ''' <param name="path">The executable path.</param>
        ''' <param name="arguments">The command-line arguments.</param>
        Function StartProcess(path As String, arguments As String) As ILaunchProcess
    End Interface

    ''' <summary>Uses the Windows filesystem and process APIs.</summary>
    Friend NotInheritable Class LaunchRuntime
        Implements ILaunchRuntime

        ''' <inheritdoc/>
        Public Function FileExists(path As String) As Boolean Implements ILaunchRuntime.FileExists
            Return File.Exists(path)
        End Function
        ''' <inheritdoc/>
        Public Function DirectoryExists(path As String) As Boolean Implements ILaunchRuntime.DirectoryExists
            Return Directory.Exists(path)
        End Function
        ''' <inheritdoc/>
        Public Sub CopyMissingFiles(source As String, target As String) Implements ILaunchRuntime.CopyMissingFiles
            DirectoryMirror.CopyMissingFiles(source, target)
        End Sub
        ''' <inheritdoc/>
        Public Function StartProcess(path As String, arguments As String) As ILaunchProcess Implements ILaunchRuntime.StartProcess
            Dim process As New Process() With {
                .StartInfo = New ProcessStartInfo(path, arguments) With {
                    .WorkingDirectory = System.IO.Path.GetDirectoryName(path), .UseShellExecute = True}}
            Try
                If Not process.Start() Then Throw New InvalidOperationException($"Cannot start: {path}")
                Return New OwnedProcess(process)
            Catch
                process.Dispose()
                Throw
            End Try
        End Function

        ''' <summary>Owns one process handle without terminating the process on disposal.</summary>
        Private NotInheritable Class OwnedProcess
            Implements ILaunchProcess
            ''' <summary>The operating-system process.</summary>
            Private ReadOnly process As Process
            ''' <summary>Wraps a successfully started process.</summary>
            ''' <param name="value">The process to own.</param>
            Friend Sub New(value As Process)
                process = value
            End Sub
            ''' <inheritdoc/>
            Public ReadOnly Property HasExited As Boolean Implements ILaunchProcess.HasExited
                Get
                    Return process.HasExited
                End Get
            End Property
            ''' <inheritdoc/>
            Public Sub WaitForExit() Implements ILaunchProcess.WaitForExit
                process.WaitForExit()
            End Sub
            ''' <inheritdoc/>
            Public Sub Kill() Implements ILaunchProcess.Kill
                If Not process.HasExited Then
                    Try
                        process.Kill()
                    Catch ex As InvalidOperationException
                        ' The process may exit between HasExited and Kill.
                    End Try
                End If
            End Sub
            ''' <inheritdoc/>
            Public Sub Dispose() Implements IDisposable.Dispose
                process.Dispose()
            End Sub
        End Class
    End Class
End Namespace

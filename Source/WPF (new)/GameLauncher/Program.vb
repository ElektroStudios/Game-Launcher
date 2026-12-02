Option Strict On
Option Explicit On
Option Infer Off

Imports System.Windows
Imports IniFiles
Imports Launcher
Imports Presentation

''' <summary>Starts the WPF launcher without the Visual Basic WinForms application framework.</summary>
Friend Module Program
    ''' <summary>Reads the existing INI and runs one launcher instance per game title.</summary>
    <STAThread>
    Public Sub Main()
        Try
            Dim baseDirectory As String = Environment.CurrentDirectory
            Dim iniPath As String = Path.Combine(baseDirectory, LauncherSettingsReader.IniFileName)
            Dim settings As LauncherSettings
            Using ini As New IniFile(iniPath, Encoding.Default, FileAccess.Read)
                settings = LauncherSettingsReader.Read(ini.Sections, baseDirectory)
            End Using
            Dim created As Boolean = False
            Using instanceMutex As New Mutex(True, LauncherText.GetMutexName(settings.Title), created)
                If Not created Then Return
                Try
                    Dim app As New Application() With {.ShutdownMode = ShutdownMode.OnMainWindowClose}
                    app.Run(New MainWindow(settings))
                Finally
                    instanceMutex.ReleaseMutex()
                End Try
            End Using
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Game Launcher", MessageBoxButton.OK, MessageBoxImage.Error)
            Environment.ExitCode = 1
        End Try
    End Sub
End Module

' ***********************************************************************
' Modified : 12-November-2026
' ***********************************************************************

#Region " Option Statements "

Option Strict On
Option Explicit On
Option Infer Off

#End Region

#Region " LauncherPaths "

Namespace Launcher

    ''' <summary>
    ''' Resolves the paths written in "GameLauncher.ini".
    ''' </summary>
    Friend NotInheritable Class LauncherPaths

#Region " Constructors "

        ''' <summary>
        ''' Prevents a default instance of the <see cref="LauncherPaths"/> class from being created.
        ''' </summary>
        Private Sub New()
        End Sub

#End Region

#Region " Public Methods "

        ''' <summary>
        ''' Resolves a path from the INI file to a full path.
        ''' </summary>
        ''' <remarks>
        ''' <list type="bullet">
        ''' <item><description>Environment variables (<c>%VAR%</c>) are expanded.</description></item>
        ''' <item><description>Relative paths (<c>Game\x.exe</c>, <c>.\Game\x.exe</c>, <c>..\Other\x.exe</c>) are relative to <paramref name="baseDirectory"/>.</description></item>
        ''' <item><description>A path that starts with a single backslash (<c>\Game\x.exe</c>) is also relative to <paramref name="baseDirectory"/> (legacy launcher behavior).</description></item>
        ''' <item><description>Absolute paths (<c>C:\...</c>) and UNC paths (<c>\\server\share\...</c>) are kept, only normalized.</description></item>
        ''' </list>
        ''' </remarks>
        ''' <param name="value">The (already normalized) INI value. An empty value means "not specified".</param>
        ''' <param name="baseDirectory">The directory that relative paths are relative to.</param>
        ''' <param name="keyName">The INI key name, used in the error message.</param>
        ''' <returns>The full path, or <see cref="String.Empty"/> if <paramref name="value"/> is empty.</returns>
        ''' <exception cref="ArgumentException">Thrown when <paramref name="baseDirectory"/> is not an absolute path.</exception>
        ''' <exception cref="LauncherSettingsException">Thrown when the value is not a valid path.</exception>
        Friend Shared Function Resolve(ByVal value As String, ByVal baseDirectory As String, ByVal keyName As String) As String

            If String.IsNullOrEmpty(baseDirectory) OrElse Not Path.IsPathRooted(baseDirectory) Then
                Throw New ArgumentException($"The base directory must be an absolute path. Actual: ""{baseDirectory}"".", NameOf(baseDirectory))
            End If

            If String.IsNullOrWhiteSpace(value) Then
                Return String.Empty
            End If

            Dim expanded As String = Environment.ExpandEnvironmentVariables(value.Trim())

            Try
                Dim combined As String
                If expanded.StartsWith("\\", StringComparison.Ordinal) OrElse expanded.StartsWith("//", StringComparison.Ordinal) Then
                    combined = expanded ' UNC path.

                ElseIf expanded.StartsWith("\", StringComparison.Ordinal) OrElse expanded.StartsWith("/", StringComparison.Ordinal) Then
                    combined = Path.Combine(baseDirectory, expanded.TrimStart("\"c, "/"c))

                ElseIf Path.IsPathRooted(expanded) Then
                    combined = expanded

                Else
                    combined = Path.Combine(baseDirectory, expanded)

                End If

                Return Path.GetFullPath(combined)

            Catch ex As Exception When TypeOf ex Is ArgumentException OrElse
                                       TypeOf ex Is NotSupportedException OrElse
                                       TypeOf ex Is PathTooLongException
                Throw New LauncherSettingsException($"'{keyName}' value is not a valid path: {value}", ex)

            End Try

        End Function

#End Region

    End Class

End Namespace

#End Region

Option Strict On
Option Explicit On
Option Infer Off

Namespace Launcher
    ''' <summary>An immutable snapshot of the four launch choices and their user-facing descriptions.</summary>
    Friend NotInheritable Class LaunchPlan
        ''' <summary>Gets whether to start the cheats tool.</summary>
        Friend ReadOnly Property UseCheats As Boolean
        ''' <summary>Gets whether to start Xpadder.</summary>
        Friend ReadOnly Property UseXpadder As Boolean
        ''' <summary>Gets whether to restore absent savegame files from backup.</summary>
        Friend ReadOnly Property RestoreSavegames As Boolean
        ''' <summary>Gets whether to restore absent configuration files from backup.</summary>
        Friend ReadOnly Property RestoreConfiguration As Boolean

        ''' <summary>Captures choices without persisting them.</summary>
        ''' <param name="cheats">Whether to start cheats.</param>
        ''' <param name="xpadder">Whether to start Xpadder.</param>
        ''' <param name="savegames">Whether to restore savegames.</param>
        ''' <param name="configuration">Whether to restore configuration files.</param>
        Friend Sub New(cheats As Boolean, xpadder As Boolean, savegames As Boolean, configuration As Boolean)
            UseCheats = cheats
            UseXpadder = xpadder
            RestoreSavegames = savegames
            RestoreConfiguration = configuration
        End Sub

        ''' <summary>Gets a compact two-line description of the selected launch behavior.</summary>
        Friend ReadOnly Property Summary As String
            Get
                Dim tools As New List(Of String)()
                If UseCheats Then tools.Add("cheats")
                If UseXpadder Then tools.Add("Xpadder")
                Dim launch As String = If(tools.Count = 0, "Launches the game without cheats or Xpadder.",
                    "Launches the game with " & String.Join(" and ", tools) & ".")
                Dim data As New List(Of String)()
                If RestoreSavegames Then data.Add("savegames")
                If RestoreConfiguration Then data.Add("configuration files")
                Dim restore As String = If(data.Count = 0, "Does not restore savegames or configuration files.",
                    "Restores " & String.Join(" and ", data) & " from backup.")
                Return launch & Environment.NewLine & restore
            End Get
        End Property

        ''' <summary>Gets an explicit description of each enabled or disabled action.</summary>
        Friend ReadOnly Property Description As String
            Get
                Return String.Join(Environment.NewLine, {
                    "Launch the game with these options:",
                    "Savegames: " & If(RestoreSavegames, "restore from backup; keep existing files.", "do not restore."),
                    "Configuration: " & If(RestoreConfiguration, "restore from backup; keep existing files.", "do not restore."),
                    "Cheats: " & If(UseCheats, "start with the game.", "do not start."),
                    "Xpadder: " & If(UseXpadder, "start with the game.", "do not start.")})
            End Get
        End Property
    End Class
End Namespace

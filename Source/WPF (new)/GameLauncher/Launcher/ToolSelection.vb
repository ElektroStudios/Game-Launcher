Option Strict On
Option Explicit On
Option Infer Off

Namespace Launcher
    ''' <summary>Stores session-only tool choices. This type never reads or writes configuration.</summary>
    Friend NotInheritable Class ToolSelection
        ''' <summary>Indicates whether the trainer was available when this session started.</summary>
        Private ReadOnly trainerAvailable As Boolean
        ''' <summary>Indicates whether Xpadder and its optional profile were available.</summary>
        Private ReadOnly xpadderAvailable As Boolean
        ''' <summary>Stores the current trainer selection.</summary>
        Private trainerSelected As Boolean
        ''' <summary>Stores the current Xpadder selection.</summary>
        Private xpadderSelected As Boolean

        ''' <summary>Creates fresh selections, enabled only for available tools.</summary>
        ''' <param name="hasTrainer">Whether the trainer is available.</param>
        ''' <param name="hasXpadder">Whether Xpadder is available.</param>
        Friend Sub New(hasTrainer As Boolean, hasXpadder As Boolean)
            trainerAvailable = hasTrainer
            xpadderAvailable = hasXpadder
            trainerSelected = hasTrainer
            xpadderSelected = hasXpadder
        End Sub

        ''' <summary>Gets or sets whether to include the trainer in this session.</summary>
        Friend Property TrainerEnabled As Boolean
            Get
                Return trainerSelected
            End Get
            Set(value As Boolean)
                trainerSelected = value AndAlso trainerAvailable
            End Set
        End Property

        ''' <summary>Gets or sets whether to include Xpadder in this session.</summary>
        Friend Property XpadderEnabled As Boolean
            Get
                Return xpadderSelected
            End Get
            Set(value As Boolean)
                xpadderSelected = value AndAlso xpadderAvailable
            End Set
        End Property
    End Class
End Namespace

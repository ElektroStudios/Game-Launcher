' ***********************************************************************
' Modified : 12-November-2026
' ***********************************************************************

#Region " Option Statements "

Option Strict On
Option Explicit On
Option Infer Off

#End Region

#Region " Imports "

Imports System.Runtime.Serialization

#End Region

#Region " LauncherSettingsException "

Namespace Launcher

    ''' <summary>
    ''' The exception that is thrown when "GameLauncher.ini" has a missing required value or an invalid value.
    ''' The message is meant to be shown to the user.
    ''' </summary>
    <Serializable>
    Public NotInheritable Class LauncherSettingsException : Inherits Exception

        ''' <summary>
        ''' Initializes a new instance of the <see cref="LauncherSettingsException"/> class.
        ''' </summary>
        ''' <param name="message">The user-facing error message.</param>
        ''' <param name="innerException">The exception that caused this exception, if any.</param>
        Public Sub New(ByVal message As String, Optional ByVal innerException As Exception = Nothing)
            MyBase.New(message, innerException)
        End Sub

        ''' <summary>
        ''' Initializes a new instance of the <see cref="LauncherSettingsException"/> class with serialized data.
        ''' </summary>
        ''' <param name="info">The serialization info.</param>
        ''' <param name="context">The streaming context.</param>
        Private Sub New(ByVal info As SerializationInfo, ByVal context As StreamingContext)
            MyBase.New(info, context)
        End Sub

    End Class

End Namespace

#End Region

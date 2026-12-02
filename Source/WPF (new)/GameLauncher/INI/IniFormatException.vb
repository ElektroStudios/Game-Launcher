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

#Region " IniFormatException "

Namespace IniFiles

    ''' <summary>
    ''' The exception that is thrown when the content of an initialization file (INI) is malformed.
    ''' </summary>
    <Serializable>
    Public NotInheritable Class IniFormatException : Inherits FormatException

#Region " Properties "

        ''' <summary>
        ''' Gets the one-based number of the line that caused the error.
        ''' </summary>
        Public ReadOnly Property LineNumber As Integer

#End Region

#Region " Constructors "

        ''' <summary>
        ''' Initializes a new instance of the <see cref="IniFormatException"/> class.
        ''' </summary>
        ''' <param name="message">The error description (without the line number).</param>
        ''' <param name="lineNumber">The one-based number of the line that caused the error.</param>
        ''' <param name="innerException">The exception that caused this exception, if any.</param>
        Public Sub New(ByVal message As String, ByVal lineNumber As Integer, Optional ByVal innerException As Exception = Nothing)

            MyBase.New($"Line {lineNumber}: {message}", innerException)
            Me.LineNumber = lineNumber

        End Sub

        ''' <summary>
        ''' Initializes a new instance of the <see cref="IniFormatException"/> class with serialized data.
        ''' </summary>
        ''' <param name="info">The serialization info.</param>
        ''' <param name="context">The streaming context.</param>
        Private Sub New(ByVal info As SerializationInfo, ByVal context As StreamingContext)

            MyBase.New(info, context)
            Me.LineNumber = info.GetInt32(NameOf(Me.LineNumber))

        End Sub

#End Region

#Region " Public Methods "

        ''' <summary>
        ''' Sets the <see cref="SerializationInfo"/> with information about the exception.
        ''' </summary>
        ''' <param name="info">The serialization info.</param>
        ''' <param name="context">The streaming context.</param>
        Public Overrides Sub GetObjectData(ByVal info As SerializationInfo, ByVal context As StreamingContext)

            MyBase.GetObjectData(info, context)
            info.AddValue(NameOf(Me.LineNumber), Me.LineNumber)

        End Sub

#End Region

    End Class

End Namespace

#End Region

' ***********************************************************************
' Modified : 12-November-2026
' ***********************************************************************

#Region " Option Statements "

Option Strict On
Option Explicit On
Option Infer Off

#End Region

#Region " Imports "

Imports System.Security.Cryptography
Imports System.Text
Imports System.Text.RegularExpressions

#End Region

#Region " LauncherText "

Namespace Launcher

    ''' <summary>
    ''' Text transformations used by the launcher.
    ''' </summary>
    Friend NotInheritable Class LauncherText

#Region " Constants "

        ''' <summary>
        ''' The maximum length of a mutex name accepted by <c>CreateMutex</c> (MAX_PATH).
        ''' </summary>
        Friend Const MaxMutexNameLength As Integer = 260

        ''' <summary>
        ''' The prefix of the single-instance mutex name.
        ''' </summary>
        Friend Const MutexNamePrefix As String = "GameLauncher_"

#End Region

#Region " Private Fields "

        ''' <summary>
        ''' Matches the "vbNewLine" placeholder (case-insensitive) used in the notes.
        ''' </summary>
        Private Shared ReadOnly VbNewLineRegex As New Regex("vbnewline", RegexOptions.IgnoreCase Or RegexOptions.CultureInvariant, TimeSpan.FromSeconds(30))

#End Region

#Region " Constructors "

        ''' <summary>
        ''' Prevents a default instance of the <see cref="LauncherText"/> class from being created.
        ''' </summary>
        Private Sub New()
        End Sub

#End Region

#Region " Public Methods "

        ''' <summary>
        ''' Normalizes a raw INI value: <see langword="Nothing"/> becomes <see cref="String.Empty"/>,
        ''' and surrounding white spaces and double quotes are removed.
        ''' </summary>
        ''' <param name="value">The raw value.</param>
        ''' <returns>The normalized value.</returns>
        Friend Shared Function NormalizeValue(ByVal value As String) As String

            If (value Is Nothing) Then
                Return String.Empty
            End If

            Return value.Trim().Trim(ControlChars.Quote)

        End Function

        ''' <summary>
        ''' Escapes the "&amp;" characters so a label displays them literally instead of as mnemonic prefixes.
        ''' <para></para>
        ''' Only for controls that process mnemonics (e.g. <see cref="System.Windows.Forms.Label"/>); never for a window title.
        ''' </summary>
        ''' <param name="text">The text.</param>
        ''' <returns>The escaped text.</returns>
        ''' <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is <see langword="Nothing"/>.</exception>
        Friend Shared Function EscapeMnemonics(ByVal text As String) As String

            If (text Is Nothing) Then
                Throw New ArgumentNullException(NameOf(text))
            End If

            Return text.Replace("&", "&&")

        End Function

        ''' <summary>
        ''' Gets the name of the mutex used to allow a single launcher instance per game title.
        ''' <para></para>
        ''' Backslashes are replaced (they are reserved in kernel object names), and titles that would exceed
        ''' <see cref="MaxMutexNameLength"/> are replaced by their SHA-256 hash.
        ''' </summary>
        ''' <param name="title">The game title.</param>
        ''' <returns>The mutex name.</returns>
        ''' <exception cref="ArgumentException">Thrown when <paramref name="title"/> is empty.</exception>
        Friend Shared Function GetMutexName(ByVal title As String) As String

            If String.IsNullOrWhiteSpace(title) Then
                Throw New ArgumentException("The title cannot be empty.", NameOf(title))
            End If

            Dim name As String = MutexNamePrefix & title.Replace("\"c, "_"c)
            If (name.Length <= MaxMutexNameLength) Then
                Return name
            End If

            Using sha As SHA256 = SHA256.Create()
                Dim hash As Byte() = sha.ComputeHash(Encoding.UTF8.GetBytes(title))
                Return MutexNamePrefix & BitConverter.ToString(hash).Replace("-", String.Empty)
            End Using

        End Function

        ''' <summary>
        ''' Converts the line break placeholders of the notes ("vbNewLine", case-insensitive, and "\n") to real line breaks.
        ''' </summary>
        ''' <param name="notes">The raw notes.</param>
        ''' <returns>The notes with real line breaks.</returns>
        ''' <exception cref="ArgumentNullException">Thrown when <paramref name="notes"/> is <see langword="Nothing"/>.</exception>
        Friend Shared Function FormatNotes(ByVal notes As String) As String

            If (notes Is Nothing) Then
                Throw New ArgumentNullException(NameOf(notes))
            End If

            Return VbNewLineRegex.Replace(notes, Environment.NewLine).Replace("\n", Environment.NewLine)

        End Function

#End Region

    End Class

End Namespace

#End Region

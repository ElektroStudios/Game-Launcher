' ***********************************************************************
' Modified : 12-November-2026
' ***********************************************************************

#Region " Public Members Summary "

#Region " Constructors "

' New(String, Opt: Encoding, Opt: FileAccess)
' New(FileInfo, Opt: Encoding, Opt: FileAccess)

#End Region

#Region " Properties "

' FilePath As String
' Encoding As Encoding
' IsReadOnly As Boolean
' SectionNames As String()
' Sections As IniSectionCollection

#End Region

#Region " Functions "

' ToString() As String

#End Region

#Region " Methods "

'  Clear()
'  Save()
'  Dispose()

#End Region

#End Region

#Region " Usage Examples "

' Dim ini As New IniFile("C:\File.ini", Encoding.Default)
' 
' With ini
' 
'     .Clear()
' 
'     .Sections.Add("SectionName")
'     .Sections("SectionName").Keys.Add("KeyName", value:="", comment:="Commentary")
'     .Sections("SectionName").Keys("KeyName").Value = "True"
' 
'     .Save()
' 
' End With
' 
' Console.WriteLine(ini.ToString())
' 
' Dim setting As Boolean = CBool(ini.Sections("SectionName").Keys("KeyName").Value)

#End Region

#Region " Option Statements "

Option Strict On
Option Explicit On
Option Infer Off

#End Region

#Region " Imports "

Imports System.ComponentModel
Imports System.Diagnostics.CodeAnalysis
Imports System.IO
Imports System.Text

#End Region

#Region " INI Manager "

Namespace IniFiles

    ''' <summary>
    ''' Represents a INI file on which read or build sections and keys, to save or load application settings.
    ''' </summary>
    ''' <example> This is a code example.
    ''' <code>
    ''' Dim ini As New IniFile("C:\File.ini", Encoding.Default)
    ''' 
    ''' With ini
    ''' 
    '''     .Clear()
    ''' 
    '''     .Sections.Add("SectionName")
    '''     .Sections("SectionName").Keys.Add("KeyName", value:="", comment:="Commentary")
    '''     .Sections("SectionName").Keys("KeyName").Value = "True"
    ''' 
    '''     .Save()
    ''' 
    ''' End With
    ''' 
    ''' Console.WriteLine(ini.ToString())
    ''' 
    ''' Dim setting As Boolean = CBool(ini.Sections("SectionName").Keys("KeyName").Value)
    ''' </code>
    ''' </example>
    <ImmutableObject(True)>
    Public NotInheritable Class IniFile : Implements IDisposable

#Region " Private Fields "

        ''' <summary>
        ''' The INI <see cref="FileStream"/>.
        ''' </summary>
        Private fs As FileStream

#End Region

#Region " Properties "

        ''' <summary>
        ''' Gets the initialization file (INI) path.
        ''' </summary>
        ''' <value>
        ''' The initialization file (INI) path.
        ''' </value>
        Public ReadOnly Property FilePath As String

        ''' <summary>
        ''' Gets the initialization file (INI) encoding.
        ''' </summary>
        ''' <value>
        ''' The initialization file (INI) encoding.
        ''' </value>
        Public ReadOnly Property Encoding As Encoding

        ''' <summary>
        ''' Gets a value indicating whether the file was opened in read-only mode
        ''' (see the <c>access</c> parameter of the constructor).
        ''' </summary>
        ''' <value>
        ''' <see langword="True"/> if <see cref="Save"/> and <see cref="Clear"/> are not allowed; otherwise, <see langword="False"/>.
        ''' </value>
        Public ReadOnly Property IsReadOnly As Boolean

        ''' <summary>
        ''' Gets or sets the initialization file (INI) sections.
        ''' </summary>
        ''' <value>
        ''' The initialization file (INI) sections.
        ''' </value>
        Public Property Sections As IniSectionCollection

        ''' <summary>
        ''' Gets the initialization file (INI) section names.
        ''' </summary>
        ''' <value>
        ''' The initialization file (INI) section names.
        ''' </value>
        Public ReadOnly Property SectionNames As String()
            <DebuggerStepThrough>
            Get
                Return Me.GetIniSectionNames()
            End Get
        End Property

#End Region

#Region " Constructors "

        ''' <summary>
        ''' Prevents a default instance of the <see cref="IniFile"/> class from being created.
        ''' </summary>
        <DebuggerNonUserCode>
        Private Sub New()
        End Sub

        ''' <summary>
        ''' Initializes a new instance of the <see cref="IniFile"/> class.
        ''' </summary>
        ''' <param name="filepath">
        ''' The initialization file (INI) path.
        ''' </param>
        ''' 
        ''' <param name="enc">
        ''' The encoding to read/write the INI file. 
        ''' If the file starts with a byte order mark (BOM), the encoding of the BOM is used instead.
        ''' </param>
        ''' 
        ''' <param name="access">
        ''' <see cref="FileAccess.ReadWrite"/> (default) opens or creates the file to read and save it, locking it for writing.
        ''' <see cref="FileAccess.Read"/> opens an existing file only to read it, without locking it.
        ''' </param>
        <DebuggerStepThrough>
        Public Sub New(ByVal filepath As String,
                       Optional ByVal enc As Encoding = Nothing,
                       Optional ByVal access As FileAccess = FileAccess.ReadWrite)

            Me.New(New FileInfo(filepath), enc, access)

        End Sub

        ''' <summary>
        ''' Initializes a new instance of the <see cref="IniFile"/> class.
        ''' </summary>
        ''' <param name="fileinfo">
        ''' The initialization file (INI).
        ''' </param>
        ''' 
        ''' <param name="enc">
        ''' The encoding to read/write the INI file.
        ''' If the file starts with a byte order mark (BOM), the encoding of the BOM is used instead.
        ''' </param>
        ''' 
        ''' <param name="access">
        ''' <see cref="FileAccess.ReadWrite"/> (default) opens or creates the file to read and save it, locking it for writing.
        ''' <see cref="FileAccess.Read"/> opens an existing file only to read it, without locking it.
        ''' </param>
        ''' <exception cref="ArgumentNullException">Thrown when <paramref name="fileinfo"/> is <see langword="Nothing"/> or has no file name.</exception>
        ''' <exception cref="ArgumentException">Thrown when <paramref name="access"/> is <see cref="FileAccess.Write"/>.</exception>
        ''' <exception cref="IniFormatException">Thrown when the file content is malformed.</exception>
        <DebuggerStepThrough>
        Public Sub New(ByVal fileinfo As FileInfo,
                       Optional ByVal enc As Encoding = Nothing,
                       Optional ByVal access As FileAccess = FileAccess.ReadWrite)

            If (fileinfo Is Nothing) OrElse String.IsNullOrEmpty(fileinfo.Name) Then
                Throw New ArgumentNullException(paramName:="fileinfo")
            End If

            If (access <> FileAccess.Read) AndAlso (access <> FileAccess.ReadWrite) Then
                Throw New ArgumentException("Only FileAccess.Read and FileAccess.ReadWrite are supported.", NameOf(access))
            End If

            If (enc Is Nothing) Then
                enc = Global.System.Text.Encoding.Default
            End If

            Me.FilePath = fileinfo.FullName
            Me.IsReadOnly = (access = FileAccess.Read)

            If Me.IsReadOnly Then
                Me.fs = New FileStream(fileinfo.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite Or FileShare.Delete, bufferSize:=4096I)
            Else
                Me.fs = New FileStream(fileinfo.FullName, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read, bufferSize:=4096I)
            End If

            Try
                Dim detectedEncoding As Encoding = Nothing
                Dim content As String = Me.GetIniContent(enc, detectedEncoding)

                Me.Encoding = detectedEncoding
                Me.Sections = IniParser.Parse(content)

            Catch
                Me.fs.Dispose()
                Throw

            End Try

        End Sub

#End Region

#Region " Operator Overloads "

        ''' <summary>
        ''' Returns a <see cref="String"/> that represents this instance.
        ''' </summary>
        ''' <returns>
        ''' A <see cref="String"/> that represents this instance.
        ''' </returns>
        <DebuggerStepThrough>
        Public Overrides Function ToString() As String

            Return Me.BuildIniContent()

        End Function

#End Region

#Region " Public Methods "

        ''' <summary>
        ''' Clears the INI content.
        ''' </summary>
        <DebuggerStepThrough>
        Public Sub Clear()

            Me.EnsureWritable()

            Me.fs.Seek(0, SeekOrigin.Begin)
            Me.fs.SetLength(0)

            Me.Sections.Clear()

        End Sub

        ''' <summary>
        ''' Saves the INI changes to file.
        ''' </summary>
        <DebuggerStepThrough>
        Public Sub Save()

            Me.EnsureWritable()

            Using ms As New MemoryStream

                Using sw As New StreamWriter(ms, Me.Encoding, bufferSize:=4096I)

                    sw.Write(Me.BuildIniContent)
                    sw.Flush()

                    ms.Seek(0, SeekOrigin.Begin)
                    Me.fs.Seek(0, SeekOrigin.Begin)
                    Me.fs.SetLength(0)
                    ms.CopyTo(Me.fs)
                    Me.fs.Flush()

                    Me.fs.Seek(0, SeekOrigin.Begin)

                End Using

            End Using

        End Sub

#End Region

#Region " Private Methods "

        ''' <summary>
        ''' Throws if the instance was disposed, or if the file was opened in read-only mode.
        ''' </summary>
        ''' <exception cref="ObjectDisposedException">Thrown when the instance was disposed.</exception>
        ''' <exception cref="InvalidOperationException">Thrown when the file was opened in read-only mode.</exception>
        Private Sub EnsureWritable()

            If Me.isDisposed Then
                Throw New ObjectDisposedException(NameOf(IniFile))
            End If

            If Me.IsReadOnly Then
                Throw New InvalidOperationException("The INI file was opened in read-only mode (FileAccess.Read).")
            End If

        End Sub

        ''' <summary>
        ''' Gets the INI section names.
        ''' </summary>
        ''' <returns>
        ''' The INI section names.
        ''' </returns>
        <DebuggerStepThrough>
        Private Function GetIniSectionNames() As String()

            Return (From section As IniSection In Me.Sections
                    Select section.Name).ToArray

        End Function

        ''' <summary>
        ''' Builds the new INI content
        ''' </summary>
        <DebuggerStepThrough>
        Private Function BuildIniContent() As String

            Return IniParser.Serialize(Me.Sections)

        End Function

        ''' <summary>
        ''' Gets the INI content as string.
        ''' </summary>
        ''' <param name="fallbackEncoding">The encoding to use when the file has no byte order mark (BOM).</param>
        ''' <param name="detectedEncoding">When this method returns, the encoding actually used to decode the file.</param>
        <DebuggerStepThrough>
        Private Function GetIniContent(ByVal fallbackEncoding As Encoding, ByRef detectedEncoding As Encoding) As String

            Using ms As New MemoryStream()

                Me.fs.Seek(0, SeekOrigin.Begin)
                Me.fs.CopyTo(ms, bufferSize:=4096I)
                Me.fs.Seek(0, SeekOrigin.Begin)
                ms.Seek(0, SeekOrigin.Begin)

                ' Note: BOM detection is required. Without it, a UTF-8 file with BOM read as ANSI starts with "ï»¿",
                ' so the first [section] header was not recognized and the whole section was lost.
                Using sr As New StreamReader(ms, fallbackEncoding, detectEncodingFromByteOrderMarks:=True, bufferSize:=4096I)
                    Dim content As String = sr.ReadToEnd()
                    detectedEncoding = sr.CurrentEncoding
                    Return content
                End Using

            End Using

        End Function

#End Region

#Region " IDisposable Implementation "

        ''' <summary>
        ''' Flag to detect redundant calls when disposing.
        ''' </summary>
        Private isDisposed As Boolean

        ''' <summary>
        ''' Releases all the resources used by this instance.
        ''' </summary>
        <DebuggerStepThrough>
        Public Sub Dispose() Implements IDisposable.Dispose

            Me.Dispose(isDisposing:=True)
            GC.SuppressFinalize(obj:=Me)

        End Sub

        ''' <summary>
        ''' Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
        ''' Releases unmanaged and, optionally, managed resources.
        ''' </summary>
        ''' <param name="isDisposing">
        ''' <see langword="True"/>  to release both managed and unmanaged resources; 
        ''' <see langword="False"/> to release only unmanaged resources.
        ''' </param>
        <DebuggerStepThrough>
        Private Sub Dispose(ByVal isDisposing As Boolean)

            If (Not Me.isDisposed) AndAlso (isDisposing) Then

                Me.fs.Dispose()
                Me.fs = Nothing

                Me.Sections.Clear()
                Me.Sections = Nothing

            End If

            Me.isDisposed = True

        End Sub

#End Region

    End Class

End Namespace

#End Region
